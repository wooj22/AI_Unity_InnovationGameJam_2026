#if NT_CAPTURE
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace NightmareTeddy.Capture
{
    /// <summary>
    /// 실시간 녹화: 30fps로 화면을 JPG로, 최종 믹스를 float32 원시 오디오로 저장한다.
    /// frames.txt(번호 시각), events.txt(시각 이벤트), audio.txt(샘플레이트 채널 시작시각)를 남기고
    /// 에디터의 CaptureTools.Encode가 MP4로 묶는다.
    /// </summary>
    public sealed class CaptureRecorder : MonoBehaviour
    {
        private const float Fps = 30f;
        private static readonly Stopwatch Clock = new Stopwatch();
        private static readonly object AudioLock = new object();
        private static BinaryWriter audioOut;
        private static long audioWritten;
        private static int audioChannels;
        private static double audioStart = -1;
        internal static int SampleRate;

        private static string Dir;
        private string dir;
        private StreamWriter frames, events;
        private int frameIndex, pending;
        private bool recording;

        public static double Now => Clock.Elapsed.TotalSeconds;

        public void Begin(string directory)
        {
            dir = Dir = directory;
            Directory.CreateDirectory(Path.Combine(dir, "frames"));
            frames = new StreamWriter(Path.Combine(dir, "frames.txt")) { AutoFlush = true };
            events = new StreamWriter(Path.Combine(dir, "events.txt")) { AutoFlush = true };
            SampleRate = AudioSettings.outputSampleRate;
            audioOut = new BinaryWriter(File.Create(Path.Combine(dir, "audio.raw")));
            Clock.Start();
            recording = true;
            StartCoroutine(Loop());
        }

        public void Mark(string what) => events?.WriteLine($"{Now:F3} {what}");

        public void End()
        {
            recording = false; // 남은 리드백 콜백은 메인 스레드에서 오므로 여기서 기다리면 멈춘다. 종료 전 Autopilot이 잠시 기다린다.
            frames.Dispose();
            lock (AudioLock)
            {
                audioOut.Dispose();
                audioOut = null;
            }
            Mark("end");
            events.Dispose();
        }

        private IEnumerator Loop()
        {
            var endOfFrame = new WaitForEndOfFrame();
            double next = 0;
            while (recording)
            {
                yield return endOfFrame;
                double t = Now;
                if (t < next || Volatile.Read(ref pending) > 90) continue;
                next = System.Math.Max(next + 1.0 / Fps, t - 0.5);

                int w = Screen.width, h = Screen.height, index = frameIndex++;
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);
                frames.WriteLine($"{index} {t:F4}");
                Interlocked.Increment(ref pending);
                string path = Path.Combine(dir, "frames", $"{index:D6}.jpg");
                AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, req =>
                {
                    RenderTexture.ReleaseTemporary(rt);
                    if (req.hasError) { Interlocked.Decrement(ref pending); return; }
                    byte[] data = req.GetData<byte>().ToArray();
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try { File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(data, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h, 0, 92)); }
                        catch (System.Exception e) { UnityEngine.Debug.LogWarning("[Capture] " + e.Message); }
                        finally { Interlocked.Decrement(ref pending); }
                    });
                });
            }
        }

        /// <summary>오디오 스레드에서 호출. 리스너가 없던 공백은 무음으로 채워 영상과 맞춘다.</summary>
        internal static void WriteAudio(float[] data, int channels)
        {
            lock (AudioLock)
            {
                if (audioOut == null) return;
                if (audioStart < 0)
                {
                    audioStart = Now;
                    audioChannels = channels;
                    File.WriteAllText(Path.Combine(Dir, "audio.txt"), $"{SampleRate} {channels} {audioStart:F4}");
                }
                if (channels != audioChannels) return;
                long expected = (long)((Now - audioStart) * SampleRate) - data.Length / channels;
                for (; audioWritten < expected - SampleRate / 10; audioWritten++)
                    for (int c = 0; c < channels; c++) audioOut.Write(0f);
                foreach (float s in data) audioOut.Write(s);
                audioWritten += data.Length / channels;
            }
        }
    }
}
#endif

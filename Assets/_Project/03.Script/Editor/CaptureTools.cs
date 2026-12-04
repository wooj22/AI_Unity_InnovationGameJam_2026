using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Media;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 홍보 영상 촬영 도구 (배치 모드용).
    /// BuildCapture: NT_CAPTURE 정의를 넣은 캡처 전용 빌드 (자동 플레이 + 녹화, 실행 인자 -capture &lt;폴더&gt;).
    /// Encode: 녹화 폴더의 JPG 프레임과 오디오를 MP4(H.264, 30fps)로 묶는다. -captureDir -out [-ranges 시작-끝,시작-끝 (초)] [-quality Low|Medium|High].
    /// </summary>
    public static class CaptureTools
    {
        public static void BuildCapture()
        {
            string output = Arg("-buildOut") ?? "Temp/CaptureBuild/NightmareTeddy.exe";
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "NT_CAPTURE" },
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Capture] build {report.summary.result} → {output}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static void Encode()
        {
            string dir = Arg("-captureDir");
            string output = Arg("-out");
            var ranges = (Arg("-ranges") ?? "0-1e9").Split(',')
                .Select(r => r.Split('-'))
                .Select(p => (double.Parse(p[0], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture)))
                .ToArray();
            int exit = 0;
            try { EncodeRanges(dir, output, ranges); }
            catch (Exception e) { Debug.LogException(e); exit = 1; }
            EditorApplication.Exit(exit);
        }

        private static void EncodeRanges(string dir, string output, (double from, double to)[] ranges)
        {
            var frames = File.ReadAllLines(Path.Combine(dir, "frames.txt"))
                .Select(l => l.Split(' '))
                .Where(p => p.Length == 2 && File.Exists(FramePath(dir, int.Parse(p[0]))))
                .Select(p => (index: int.Parse(p[0]), time: double.Parse(p[1], CultureInfo.InvariantCulture)))
                .ToList();

            string[] info = File.ReadAllText(Path.Combine(dir, "audio.txt")).Split(' ');
            int rate = int.Parse(info[0]), channels = int.Parse(info[1]);
            double audioStart = double.Parse(info[2], CultureInfo.InvariantCulture);
            using var audio = new BinaryReader(File.OpenRead(Path.Combine(dir, "audio.raw")));
            long audioFrames = audio.BaseStream.Length / (4 * channels);

            var probe = Load(dir, frames[0].index, null);
            int w = probe.width, h = probe.height;
            var video = new VideoTrackAttributes
            {
                frameRate = new MediaRational(30),
                width = (uint)w,
                height = (uint)h,
                includeAlpha = false,
                bitRateMode = (VideoBitrateMode)Enum.Parse(typeof(VideoBitrateMode), Arg("-quality") ?? "High", true),
            };
            var sound = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(rate),
                channelCount = (ushort)channels,
                language = "ko",
            };

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            int perFrame = rate / 30;
            using var encoder = new MediaEncoder(output, video, sound);
            using var samples = new NativeArray<float>(perFrame * channels, Allocator.Persistent);
            var buffer = new float[perFrame * channels];
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            int loaded = -1, total = 0;
            foreach (var (from, rangeEnd) in ranges)
            {
                double to = Math.Min(rangeEnd, frames[frames.Count - 1].time);
                int cursor = 0;
                int count = (int)((to - from) * 30);
                for (int k = 0; k < count; k++, total++)
                {
                    double t = from + k / 30.0;
                    while (cursor + 1 < frames.Count && frames[cursor + 1].time <= t) cursor++;
                    if (frames[cursor].index != loaded)
                    {
                        loaded = frames[cursor].index;
                        Load(dir, loaded, tex);
                    }
                    encoder.AddFrame(tex);

                    long start = (long)Math.Round((t - audioStart) * rate);
                    for (int i = 0; i < perFrame; i++)
                    {
                        long s = start + i;
                        bool inside = s >= 0 && s < audioFrames;
                        if (inside) audio.BaseStream.Position = s * 4 * channels;
                        for (int c = 0; c < channels; c++) buffer[i * channels + c] = inside ? audio.ReadSingle() : 0f;
                    }
                    samples.CopyFrom(buffer);
                    encoder.AddSamples(samples);
                    if (k % 900 == 0) Debug.Log($"[Capture] {k}/{count}");
                }
            }
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[Capture] wrote {output} ({total} frames, {w}x{h})");
        }

        private static string FramePath(string dir, int index) => Path.Combine(dir, "frames", $"{index:D6}.jpg");

        /// <summary>JPG를 읽어 RGBA32로 옮긴다. D3D 캡처는 위아래가 뒤집혀 있으므로 되돌린다.</summary>
        private static Texture2D Load(string dir, int index, Texture2D into)
        {
            var jpg = new Texture2D(2, 2);
            jpg.LoadImage(File.ReadAllBytes(FramePath(dir, index)));
            if (into == null) return jpg;
            Color32[] src = jpg.GetPixels32();
            var dst = new Color32[src.Length];
            int w = jpg.width, h = jpg.height;
            for (int y = 0; y < h; y++) Array.Copy(src, y * w, dst, (h - 1 - y) * w, w);
            into.SetPixels32(dst);
            into.Apply(false);
            UnityEngine.Object.DestroyImmediate(jpg);
            return into;
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}

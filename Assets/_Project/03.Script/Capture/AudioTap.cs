#if NT_CAPTURE
using UnityEngine;

namespace NightmareTeddy.Capture
{
    /// <summary>AudioListener에 붙어 최종 믹스를 CaptureRecorder로 넘긴다 (소리는 그대로 통과).</summary>
    public sealed class AudioTap : MonoBehaviour
    {
        private void OnAudioFilterRead(float[] data, int channels) => CaptureRecorder.WriteAudio(data, channels);
    }
}
#endif

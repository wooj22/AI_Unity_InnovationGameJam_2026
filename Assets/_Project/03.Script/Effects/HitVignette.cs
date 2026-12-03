using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 플레이어 피격 때 화면 가장자리가 검붉게 조였다가 풀리는 URP 비네트 후처리.
    /// 메인 카메라에 없으면 Play가 붙이고, 카메라 후처리를 켠 뒤 전역 Volume을 하나 만든다.
    /// 사망 슬로모션 중에도 같은 속도로 보이도록 unscaled 시간을 쓴다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HitVignette : MonoBehaviour
    {
        [SerializeField] private Color color = new Color(0.45f, 0.01f, 0.04f);
        [SerializeField, Range(0f, 1f)] private float smoothness = 0.75f;
        [Tooltip("최대 세기에 닿는 시점 (전체 시간 대비). 나머지 동안 천천히 풀린다.")]
        [SerializeField, Range(0.02f, 0.9f)] private float peakAt = 0.12f;

        private Volume volume;
        private VolumeProfile profile;
        private Vignette vignette;
        private float strength;
        private float duration;
        private double started;
        private Vector2 hitCenter = Vector2.one * 0.5f;
        private bool lowHealth;
        private long lastBeat = -1;

        /// <summary>메인 카메라에 피격 비네트를 건다. 진행 중인 것보다 약하면 무시한다.</summary>
        public static void Play(float intensity, float seconds, Vector2 awayFromHit = default)
        {
            if (intensity <= 0f) return;
            var main = Camera.main;
            if (main == null) return;
            if (!main.TryGetComponent(out HitVignette hit)) hit = main.gameObject.AddComponent<HitVignette>();
            hit.Begin(intensity, seconds, awayFromHit);
        }

        internal static void SetLowHealth(bool enabled)
        {
            var main = Camera.main;
            if (main == null) return;
            if (!main.TryGetComponent(out HitVignette hit))
            {
                if (!enabled) return;
                hit = main.gameObject.AddComponent<HitVignette>();
            }
            hit.lowHealth = enabled;
        }

        private void Awake()
        {
            GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing = true;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vignette = profile.Add<Vignette>(true);
            vignette.color.Override(color);
            vignette.smoothness.Override(smoothness);
            vignette.rounded.Override(false);
            vignette.intensity.Override(0f);

            var go = new GameObject("Hit Vignette Volume") { layer = 0 };
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.sharedProfile = profile;
            volume.weight = 0f;
        }

        private void Begin(float intensity, float seconds, Vector2 awayFromHit)
        {
            if (Current() > intensity) return;
            strength = intensity;
            duration = Mathf.Max(0.05f, seconds);
            started = Time.unscaledTimeAsDouble;
            hitCenter = Vector2.one * 0.5f + awayFromHit.normalized * 0.135f;
        }

        private float Current()
        {
            if (strength <= 0f) return 0f;
            float p = (float)((Time.unscaledTimeAsDouble - started) / duration);
            if (p >= 1f) return 0f;
            float envelope = p < peakAt
                ? Mathf.SmoothStep(0f, 1f, p / peakAt)
                : 1f - Mathf.SmoothStep(0f, 1f, (p - peakAt) / (1f - peakAt));
            return strength * envelope;
        }

        private void LateUpdate()
        {
            float hit = Current();
            float heartbeat = lowHealth && Time.timeScale > 0f
                ? 0.035f + 0.12f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / 0.6f), 3f)
                : 0f;
            if (heartbeat > 0f)
            {
                // 비네트 맥박(0.6초 주기)의 정점마다 심장 박동 한 번.
                long beat = (long)(Time.unscaledTime / 0.6f);
                if (beat != lastBeat) NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.LowHealth);
                lastBeat = beat;
            }
            float value = Mathf.Max(hit, heartbeat);
            vignette.center.Override(Vector2.Lerp(Vector2.one * 0.5f, hitCenter, Mathf.Clamp01(hit * 3f)));
            vignette.intensity.value = value;
            volume.weight = value > 0f ? 1f : 0f;
        }

        private void OnDestroy()
        {
            if (volume != null) Destroy(volume.gameObject);
            if (profile != null) Destroy(profile);
        }
    }
}

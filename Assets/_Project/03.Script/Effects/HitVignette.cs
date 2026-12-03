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

        /// <summary>메인 카메라에 피격 비네트를 건다. 진행 중인 것보다 약하면 무시한다.</summary>
        public static void Play(float intensity, float seconds)
        {
            if (intensity <= 0f) return;
            var main = Camera.main;
            if (main == null) return;
            if (!main.TryGetComponent(out HitVignette hit)) hit = main.gameObject.AddComponent<HitVignette>();
            hit.Begin(intensity, seconds);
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

        private void Begin(float intensity, float seconds)
        {
            if (Current() > intensity) return;
            strength = intensity;
            duration = Mathf.Max(0.05f, seconds);
            started = Time.unscaledTimeAsDouble;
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
            float value = Current();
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

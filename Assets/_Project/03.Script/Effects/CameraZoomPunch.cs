using UnityEngine;
using UnityEngine.Rendering;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 샷건·바주카 발사 때 카메라가 잠깐 줌아웃했다가 돌아오는 연출.
    /// Pixel Perfect Camera와 Cinemachine이 매 프레임 orthographicSize를 다시 정하므로,
    /// 그 뒤(렌더 직전)에 배율만 곱한다. 메인 카메라에 없으면 Play가 붙인다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraZoomPunch : MonoBehaviour
    {
        [Tooltip("최대 줌아웃에 닿는 시점 (전체 시간 대비). 나머지 동안 천천히 돌아온다.")]
        [SerializeField, Range(0.05f, 0.9f)] private float peakAt = 0.18f;

        private Camera cam;
        private float amount;
        private float duration;
        private double started;

        /// <summary>메인 카메라에 줌 펀치를 건다. 진행 중인 것보다 약하면 무시한다.</summary>
        public static void Play(float amount, float duration)
        {
            if (amount <= 0f) return;
            var main = Camera.main;
            if (main == null) return;
            if (!main.TryGetComponent(out CameraZoomPunch punch)) punch = main.gameObject.AddComponent<CameraZoomPunch>();
            punch.Begin(amount, duration);
        }

        private void Begin(float newAmount, float newDuration)
        {
            if (Current() > newAmount) return;
            amount = newAmount;
            duration = Mathf.Max(0.05f, newDuration);
            started = Time.unscaledTimeAsDouble;
        }

        private void Awake() => cam = GetComponent<Camera>();

        // Pixel Perfect Camera보다 늦게 구독되도록 OnEnable에서 건다 (컴포넌트가 나중에 붙으므로 뒤에 실행된다).
        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        private float Current()
        {
            if (amount <= 0f) return 0f;
            float p = (float)((Time.unscaledTimeAsDouble - started) / duration);
            if (p >= 1f) return 0f;
            float envelope = p < peakAt
                ? Mathf.SmoothStep(0f, 1f, p / peakAt)
                : 1f - Mathf.SmoothStep(0f, 1f, (p - peakAt) / (1f - peakAt));
            return amount * envelope;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != cam || !cam.orthographic) return;
            float zoom = Current();
            if (zoom > 0f) cam.orthographicSize *= 1f + zoom;
        }
    }
}

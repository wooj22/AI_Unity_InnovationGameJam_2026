using UnityEngine;
using UnityEngine.Rendering;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 오프닝 독백 동안 카메라를 플레이어에게 확대해 두었다가, Release하면 기존 뷰(Cinemachine·방 경계)로 부드럽게 돌아온다.
    /// Pixel Perfect Camera와 Cinemachine이 매 프레임 카메라를 다시 정하므로 CameraZoomPunch처럼 렌더 직전에만 덮어쓴다.
    /// 확대 중에는 방 경계 대신 플레이어를 화면 가운데에 둔다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraIntroFocus : MonoBehaviour
    {
        [Tooltip("확대 중심을 플레이어 발 위치에서 위로 올리는 높이 (유닛). 음수면 카메라가 발보다 아래를 비춰 " +
                 "플레이어가 화면 위쪽에 온다 (하단 대화창에 가려지지 않게).")]
        [SerializeField] private float focusHeight = -0.35f;

        private Camera cam;
        private Transform target;
        private float zoomScale = 0.5f;
        private float weight;
        private float blendFrom, blendTo, blendStart, blendTime;

        internal float ZoomScale
        {
            get => zoomScale;
            set => zoomScale = Mathf.Clamp(value, 0.1f, 1f);
        }

        /// <summary>메인 카메라를 바로(첫 프레임부터) target에 확대한다. zoomScale 0.5 = 2배 확대.</summary>
        public static CameraIntroFocus Hold(Transform target, float zoomScale)
        {
            var main = Camera.main;
            if (main == null || target == null) return null;
            if (!main.TryGetComponent(out CameraIntroFocus focus)) focus = main.gameObject.AddComponent<CameraIntroFocus>();
            focus.target = target;
            focus.ZoomScale = zoomScale;
            focus.weight = 1f;
            focus.blendTime = 0f;
            focus.enabled = true;
            active = focus;
            return focus;
        }

        /// <summary>duration 동안 기존 뷰로 돌아온다 (실시간).</summary>
        public void Release(float duration)
        {
            BlendTo(0f, duration);
        }

        internal static CameraIntroFocus Approach(Transform target, float zoomScale, float duration)
        {
            var focus = Hold(target, zoomScale);
            if (focus == null) return null;
            focus.weight = 0f;
            focus.BlendTo(1f, duration);
            return focus;
        }

        private void BlendTo(float value, float duration)
        {
            blendFrom = weight;
            blendTo = value;
            blendStart = Time.unscaledTime;
            blendTime = Mathf.Max(0.01f, duration);
        }

        private void Awake() => cam = GetComponent<Camera>();
        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        private void Update()
        {
            if (blendTime <= 0f) return;
            float t = Mathf.Clamp01((Time.unscaledTime - blendStart) / blendTime);
            weight = Mathf.Lerp(blendFrom, blendTo, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f)
            {
                blendTime = 0f;
                if (weight <= 0f) enabled = false;
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != cam || !cam.orthographic || weight <= 0f || target == null) return;
            cam.orthographicSize *= Mathf.Lerp(1f, zoomScale, weight);
        }

        /// <summary>
        /// 카메라 위치는 Cinemachine이 정하므로 StageCameraBounds가 이 값을 받아 방 경계 대신 이 지점으로 옮긴다.
        /// </summary>
        internal static bool TryGetFocus(out Vector2 point, out float amount)
        {
            point = default;
            amount = 0f;
            if (active == null || !active.enabled || active.weight <= 0f || active.target == null) return false;
            point = (Vector2)active.target.position + Vector2.up * active.focusHeight;
            amount = active.weight;
            return true;
        }

        private static CameraIntroFocus active;
        private void OnDestroy() { if (active == this) active = null; }
    }
}

using Unity.Cinemachine;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 카메라를 현재 Stage 사각형(배경 범위) 안에 가둔다. SetBounds로 범위를 바꾸면 blendTime 동안
    /// 이전 범위의 위치에서 새 범위의 위치로 미끄러진다. 화면이 범위보다 큰 축은 가운데에 둔다.
    /// </summary>
    public sealed class StageCameraBounds : CinemachineExtension
    {
        [SerializeField, Min(0f)] private float aimLeadDistance = 1.5f;
        [SerializeField, Min(0.01f)] private float aimResponse = 0.16f;

        private Rect current;
        private Rect previous;
        private bool hasBounds;
        private float blendStart;
        private float blendTime;
        private Transform playerTarget;
        private Vector2 aimViewport;
        private Vector2 lead;
        private Vector2 leadVelocity;
        private Vector2 appliedLead;
        private int lastLeadFrame = -1;
        private Vector2 focusPoint;
        private float focusWeight, focusDuration, focusStart;
        private Transform deathCarryTarget;
        private float deathCarryStart;

        internal static StageCameraBounds ForCamera(Camera camera, Transform player)
        {
            if (camera == null || !camera.TryGetComponent<CinemachineBrain>(out var brain)
                || brain.ActiveVirtualCamera is not CinemachineCamera virtualCamera
                || virtualCamera.Follow != player) return null;
            if (!virtualCamera.TryGetComponent<StageCameraBounds>(out var framing))
                framing = virtualCamera.gameObject.AddComponent<StageCameraBounds>();
            framing.playerTarget = player;
            return framing;
        }

        internal void SetAim(Vector2 viewportOffset) => aimViewport = viewportOffset;

        internal void SetAim(Camera camera, Vector2 cursor, Vector3 origin)
        {
            Vector2 cursorViewport = camera.ScreenToViewportPoint(cursor);
            // Compare against the aim origin before the previous offset so the camera does not chase itself.
            Vector2 originViewport = camera.WorldToViewportPoint(origin + (Vector3)appliedLead);
            SetAim(cursorViewport - originViewport);
        }

        internal void Focus(Vector2 point, float duration, float weight)
        {
            if (duration <= 0f) return;
            focusPoint = point;
            focusDuration = duration;
            focusWeight = weight;
            focusStart = Time.unscaledTime;
        }

        internal void TrackDeathCarry(Transform target)
        {
            deathCarryTarget = target;
            deathCarryStart = Time.unscaledTime;
        }

        public void SetBounds(Rect rect, float blend)
        {
            previous = hasBounds ? current : rect;
            current = rect;
            hasBounds = true;
            blendTime = Mathf.Max(0f, blend);
            blendStart = Time.unscaledTime;
            focusDuration = 0f;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body) return;

            Vector3 position = state.GetCorrectedPosition();
            Vector2 basePosition = position;
            float focusBlend = 0f;
            if (playerTarget != null && vcam.Follow == playerTarget)
            {
                if (lastLeadFrame != Time.frameCount)
                {
                    lastLeadFrame = Time.frameCount;
                    float distance = Mathf.InverseLerp(0.08f, 0.5f, aimViewport.magnitude);
                    Vector2 targetLead = aimViewport.normalized * (aimLeadDistance * distance);
                    lead = Vector2.SmoothDamp(lead, targetLead, ref leadVelocity, aimResponse, Mathf.Infinity, Time.deltaTime);
                }
                float elapsed = Time.unscaledTime - focusStart;
                if (elapsed < focusDuration)
                {
                    float blendIn = Mathf.SmoothStep(0f, 1f, elapsed / (focusDuration * 0.22f));
                    float blendOut = Mathf.SmoothStep(0f, 1f, (focusDuration - elapsed) / (focusDuration * 0.38f));
                    focusBlend = focusWeight * blendIn * blendOut;
                    basePosition = Vector2.Lerp(basePosition, focusPoint, focusBlend);
                }
            }
            else lead = leadVelocity = Vector2.zero;

            float halfHeight = state.Lens.OrthographicSize;
            Vector2 half = new Vector2(halfHeight * state.Lens.Aspect, halfHeight);

            Vector2 target = Confine(basePosition + lead * (1f - focusBlend), half);
            if (deathCarryTarget != null)
            {
                float weight = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - deathCarryStart) / 0.45f);
                target = Vector2.Lerp(target, Confine(deathCarryTarget.position, half), weight);
            }
            appliedLead = lead.sqrMagnitude > 0f ? target - Confine(basePosition, half) : Vector2.zero;

            // 오프닝 독백 확대: 방 경계 대신 플레이어(약간 아래)를 화면 가운데에 둔다.
            if (CameraIntroFocus.TryGetFocus(out Vector2 introPoint, out float introWeight))
                target = Vector2.Lerp(target, introPoint, introWeight);

            state.PositionCorrection += new Vector3(target.x - position.x, target.y - position.y, 0f);
        }

        private Vector2 Confine(Vector2 position, Vector2 half)
        {
            if (!hasBounds) return position;
            Vector2 target = Clamp(position, current, half);
            float progress = blendTime > 0f ? (Time.unscaledTime - blendStart) / blendTime : 1f;
            return progress < 1f
                ? Vector2.Lerp(Clamp(position, previous, half), target, Mathf.SmoothStep(0f, 1f, progress))
                : target;
        }

        private static Vector2 Clamp(Vector2 position, Rect rect, Vector2 half)
        {
            return new Vector2(ClampAxis(position.x, rect.xMin, rect.xMax, half.x),
                ClampAxis(position.y, rect.yMin, rect.yMax, half.y));
        }

        private static float ClampAxis(float value, float min, float max, float half)
        {
            if (max - min <= half * 2f) return (min + max) * 0.5f;
            return Mathf.Clamp(value, min + half, max - half);
        }
    }
}

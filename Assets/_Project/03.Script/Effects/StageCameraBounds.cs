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
        private Rect current;
        private Rect previous;
        private bool hasBounds;
        private float blendStart;
        private float blendTime;

        public void SetBounds(Rect rect, float blend)
        {
            previous = hasBounds ? current : rect;
            current = rect;
            hasBounds = true;
            blendTime = Mathf.Max(0f, blend);
            blendStart = Time.unscaledTime;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !hasBounds) return;

            Vector3 position = state.GetCorrectedPosition();
            float halfHeight = state.Lens.OrthographicSize;
            Vector2 half = new Vector2(halfHeight * state.Lens.Aspect, halfHeight);

            Vector2 target = Clamp(position, current, half);
            float progress = blendTime > 0f ? (Time.unscaledTime - blendStart) / blendTime : 1f;
            if (progress < 1f)
                target = Vector2.Lerp(Clamp(position, previous, half), target, Mathf.SmoothStep(0f, 1f, progress));

            state.PositionCorrection += new Vector3(target.x - position.x, target.y - position.y, 0f);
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

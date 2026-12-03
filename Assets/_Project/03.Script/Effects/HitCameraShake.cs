using Unity.Cinemachine;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    public sealed class HitCameraShake : CinemachineExtension
    {
        public enum Priority
        {
            Shot,
            Hit,
            Kill
        }

        private Vector2 direction;
        private float strength;
        private float duration;
        private double started;
        private Priority priority;

        public void Play(Vector2 shotDirection, float distance, float seconds, Priority newPriority)
        {
            double now = Time.unscaledTimeAsDouble;
            if (newPriority < priority && now - started < duration) return;

            direction = shotDirection.sqrMagnitude > 0.001f ? shotDirection.normalized : Vector2.right;
            strength = distance;
            duration = Mathf.Max(0.01f, seconds);
            started = now;
            priority = newPriority;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase camera, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || strength <= 0f) return;

            float progress = Mathf.Max(0f, (float)((Time.unscaledTimeAsDouble - started) / duration));
            if (progress >= 1f) return;

            float falloff = (1f - progress) * (1f - progress);
            float phase = progress * 3f * Mathf.PI;
            Vector2 side = new Vector2(-direction.y, direction.x);
            Vector2 offset = -direction * Mathf.Cos(phase) + side * (Mathf.Sin(phase) * 0.35f);
            state.PositionCorrection += (Vector3)(offset * (strength * falloff));
        }
    }
}

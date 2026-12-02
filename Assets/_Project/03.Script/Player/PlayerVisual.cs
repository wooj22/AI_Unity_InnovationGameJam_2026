using NightmareTeddy.Core;
using NightmareTeddy.Player.States;
using UnityEngine;
using UnityEngine.Serialization;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// FSM의 상태와 타격 타이밍에 맞춰 방향별 스프라이트를 표시한다.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerHealth health;
        [FormerlySerializedAs("slashAnimations")]
        [SerializeField] private SpriteAnimationSet animations;
        [Tooltip("피격 무적 깜빡임 주기(초)")]
        [SerializeField] private float blinkInterval = 0.08f;

        private PlayerController controller;
        private Sprite restingSprite;
        private SpriteAnimationSet.Clip currentClip;
        private string currentClipName;
        private float clipStart;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            restingSprite = spriteRenderer.sprite;
        }

        private void LateUpdate()
        {
            var state = controller?.Machine?.Current;
            var slash = state as SlashState;
            var visualFacing = state switch
            {
                SlashState => slash.VisualFacing,
                ChargeState or WingState or WingIntervalState => Direction8.ClosestDiagonal(controller.Wing.GroundAim, facing.Current),
                _ => facing.Current
            };
            var spriteDirection = Direction8.ToSpriteDir(visualFacing, out bool flipX);
            var clipName = state switch
            {
                SlashState => slash.Step switch { 0 => "slash1", 1 => "slash2", _ => "slash3" },
                ChargeState or WingIntervalState => "charge",
                WingState => "wing",
                MoveState => controller.Input.SprintHeld ? "run" : "walk",
                DashState => "dash",
                HurtState => "hurt",
                DeadState => "dead",
                _ => "idle"
            };
            if (currentClipName != clipName)
            {
                currentClipName = clipName;
                currentClip = animations != null ? animations.Find(clipName) : null;
                clipStart = Time.time;
            }

            var frames = currentClip?.Frames(spriteDirection);
            var frame = frames != null && frames.Length > 0 ? frames[SelectFrame(state, frames.Length)] : null;
            spriteRenderer.sprite = frame != null ? frame : restingSprite;
            spriteRenderer.flipX = flipX;
            // 피격 무적 동안 깜빡임 (문서 03 §1). 대시 무적은 깜빡이지 않는다.
            spriteRenderer.enabled = health == null || !health.IsBlinking
                || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        }

        private int SelectFrame(IPlayerState state, int length)
        {
            var elapsed = Time.time - clipStart;
            switch (state)
            {
                case SlashState slash:
                    var step = controller.Hitbox.Data.slashSteps[slash.Step];
                    // 판정 시작에 타격 프레임을 맞춘다. 3타는 준비 자세가 두 장이다.
                    int impact = Mathf.Min(slash.Step == 2 ? 2 : 1, length - 1);
                    if (slash.Elapsed < step.startup)
                        return FrameIn(elapsed: slash.Elapsed, duration: step.startup, first: 0, count: impact);
                    float afterStartup = slash.Elapsed - step.startup;
                    if (afterStartup < step.active || impact == length - 1) return impact;
                    return FrameIn(afterStartup - step.active, step.recovery, impact + 1, length - impact - 1);
                case ChargeState:
                    if (length < 2) return 0;
                    int chargeFrame = Mathf.FloorToInt(elapsed * currentClip.fps);
                    return chargeFrame == 0 ? 0 : length - 2 + (chargeFrame - 1) % 2;
                case WingIntervalState:
                    return length - 1;
                case WingState:
                    return FrameIn(elapsed, controller.Hitbox.Data.wingTime, 0, length);
                case DashState:
                    return FrameIn(elapsed, controller.Motor.DashDuration, 0, length);
                case HurtState:
                    return FrameIn(elapsed, controller.Health.HurtStun, 0, length);
                default:
                    int frame = Mathf.FloorToInt(elapsed * currentClip.fps);
                    return currentClip.loop ? frame % length : Mathf.Min(frame, length - 1);
            }
        }

        private static int FrameIn(float elapsed, float duration, int first, int count) =>
            count <= 1 ? first : first + Mathf.Clamp(Mathf.FloorToInt(elapsed / duration * count), 0, count - 1);
    }
}

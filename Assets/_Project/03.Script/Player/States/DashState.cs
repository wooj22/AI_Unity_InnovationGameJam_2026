using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player.States
{
    public class DashState : IPlayerState
    {
        private readonly PlayerController ctx;
        private Vector2 direction;
        private float timer;
        private bool streakEmitted;

        public Vector2? AttackAim { get; private set; }
        public DashState(PlayerController ctx) => this.ctx = ctx;
        public void SetAttackAim(Vector2? aim) => AttackAim = aim;

        public void Enter()
        {
            if (!AttackAim.HasValue || !GameAudio.Play(Sfx.DashShoot)) GameAudio.Play(Sfx.DashRoll);
            if (AttackAim is Vector2 aim)
            {
                direction = -Direction8.ToScreen(aim).normalized;
            }
            else
            {
                var input = ctx.Input.Move;
                ctx.Facing.UpdateFrom(input);
                direction = input.sqrMagnitude > 0.0001f
                    ? Direction8.SnapInput(input)
                    : Direction8.ToVector(ctx.Facing.Current);
            }
            timer = ctx.Motor.DashDuration;
            streakEmitted = false;
            ctx.Health.GrantInvulnerability(ctx.Motor.DashInvulnerability);
            ctx.DashWake(direction, AttackAim.HasValue, false);
        }

        public void Tick(float dt)
        {
            if (timer <= 0f)
            {
                ctx.DashWake(direction, AttackAim.HasValue, true);
                ctx.ResumeMovement();
                return;
            }
            if (!streakEmitted && AttackAim.HasValue && timer <= ctx.Motor.DashDuration * 0.5f)
            {
                streakEmitted = true;
                ctx.DashWake(direction, true, false);
            }
            if (AttackAim.HasValue && ctx.WantsToFire) ctx.Gun.TryFire(AttackAim.Value);
        }

        public void FixedTick(float dt)
        {
            if (timer <= 0f)
            {
                ctx.Motor.Stop();
                return;
            }

            // Consume movement time where the rigidbody advances, including during render hitches.
            float duration = Mathf.Min(timer, dt);
            ctx.Motor.Dash(direction * (duration / dt), AttackAim.HasValue);
            timer -= duration;
        }
        public void Exit() => ctx.Motor.EndDash();
    }
}

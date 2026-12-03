using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player.States
{
    public sealed class FireState : IPlayerState
    {
        private readonly PlayerController ctx;
        public Vector2 Aim { get; private set; }

        public FireState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            ctx.Facing.UpdateFrom(ctx.MoveInput);
            Aim = ctx.RecoilAim ?? ctx.SampleAttackAim();
            ctx.Gun.TryFire(Aim);
        }

        public void Tick(float dt)
        {
            if (ctx.WantsToFire)
            {
                ctx.Facing.UpdateFrom(ctx.MoveInput);
                Aim = ctx.RecoilAim ?? ctx.SampleAttackAim();
                if (!ctx.TryStartDash(Aim)) ctx.Gun.TryFire(Aim);
                return;
            }

            if (!ctx.TryStartDash()) ctx.ResumeMovement();
        }

        public void FixedTick(float dt) =>
            ctx.Motor.MoveScaled(Direction8.SnapInput(ctx.MoveInput), ctx.Gun.MoveMultiplier);

        public void Exit() { }
    }
}

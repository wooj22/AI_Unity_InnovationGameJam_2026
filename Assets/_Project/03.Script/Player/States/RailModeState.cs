using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player.States
{
    public sealed class RailModeState : IPlayerState
    {
        private readonly PlayerController ctx;
        private bool retracting;

        public RailModeState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            retracting = false;
            ctx.Rail.Begin();
            ctx.Facing.UpdateFrom(ctx.Input.Move);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (!retracting && (!ctx.Input.Enabled || !ctx.Rail.Available || ctx.Input.RailPressed || ctx.Rail.DriveFinished))
            {
                retracting = true;
                ctx.Rail.Brake();
            }

            if (!ctx.Rail.Driving) ctx.Rail.AnimateDeployment(dt, retracting);
            if (retracting && ctx.Rail.Deployment <= 0f) ctx.ResumeMovement();
            else if (!retracting && !ctx.Rail.Driving && ctx.Rail.Deployment >= 1f) ctx.Rail.BeginDrive();
        }

        public void FixedTick(float dt)
        {
            if (!ctx.Input.Enabled || !ctx.Rail.Driving)
            {
                ctx.Motor.MoveRaw(Vector2.zero);
                return;
            }
            Vector2 input = ctx.Input.Move;
            ctx.Facing.UpdateFrom(input);
            ctx.Rail.FixedDrive(Direction8.SnapInput(input), dt);
        }

        public void Exit() => ctx.Rail.Finish();
    }
}

using NightmareTeddy.Core;

namespace NightmareTeddy.Player.States
{
    /// <summary>걷기/달리기(Shift 홀드), Facing 갱신. 입력 없음 → Idle, Space → Dash.</summary>
    public class MoveState : IPlayerState
    {
        private readonly PlayerController ctx;

        public MoveState(PlayerController ctx) => this.ctx = ctx;

        public void Enter() => ctx.Facing.UpdateFrom(ctx.MoveInput);

        public void Tick(float dt)
        {
            if (ctx.TryStartDash() || ctx.TryStartFire()) return;
            var input = ctx.MoveInput;
            if (input.sqrMagnitude <= 0.0001f)
            {
                ctx.Machine.ChangeState(ctx.States.Idle);
                return;
            }
            ctx.Facing.UpdateFrom(input);
        }

        public void FixedTick(float dt)
        {
            var direction = Direction8.SnapInput(ctx.MoveInput);
            if (ctx.IsReloading && !ctx.IsRunning) ctx.Motor.MoveReloading(direction);
            else ctx.Motor.Move(direction, ctx.IsRunning);
        }

        public void Exit() { }
    }
}

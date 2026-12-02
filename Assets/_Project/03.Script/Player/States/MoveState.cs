using NightmareTeddy.Core;

namespace NightmareTeddy.Player.States
{
    /// <summary>걷기/달리기(Shift 홀드), Facing 갱신. 입력 없음 → Idle, Space → Dash.</summary>
    public class MoveState : IPlayerState
    {
        private readonly PlayerController ctx;

        public MoveState(PlayerController ctx) => this.ctx = ctx;

        public void Enter() => ctx.Facing.UpdateFrom(ctx.Input.Move);

        public void Tick(float dt)
        {
            if (ctx.TryStartDash() || ctx.TryStartSlash() || ctx.TryStartCharge()) return;
            var input = ctx.Input.Move;
            if (input.sqrMagnitude <= 0.0001f)
            {
                ctx.Machine.ChangeState(ctx.States.Idle);
                return;
            }
            ctx.Facing.UpdateFrom(input);
        }

        public void FixedTick(float dt) =>
            ctx.Motor.Move(Direction8.SnapInput(ctx.Input.Move), ctx.Input.SprintHeld);

        public void Exit() { }
    }
}

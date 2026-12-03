namespace NightmareTeddy.Player.States
{
    /// <summary>멈춤, Facing 유지. 이동 → Move, Space → Dash.</summary>
    public class IdleState : IPlayerState
    {
        private readonly PlayerController ctx;

        public IdleState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            if (!ctx.Motor.IsRecoiling) ctx.Motor.Stop();
        }

        public void Tick(float dt)
        {
            if (ctx.TryStartDash() || ctx.TryStartFire()) return;
            if (ctx.MoveInput.sqrMagnitude > 0.0001f) ctx.Machine.ChangeState(ctx.States.Move);
        }

        public void FixedTick(float dt) => ctx.Motor.Stop();

        public void Exit() { }
    }
}

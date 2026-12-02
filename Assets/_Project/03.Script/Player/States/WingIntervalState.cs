namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 윙 간격 0.3초 (문서 04 §6-4). 떼는 즉시 Idle, Space면 대시.
    /// 끝나는 프레임에 홀드 중이고 (윙 횟수 &lt; 3 && 배터리 ≥ 10)이면 다음 Wing, 아니면 Idle (부족 연출 없음).
    /// </summary>
    public class WingIntervalState : IPlayerState
    {
        private readonly PlayerController ctx;
        private float timer;

        public WingIntervalState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            timer = ctx.Hitbox.Data.intervalTime;
            ctx.Motor.Stop();
        }

        public void Tick(float dt)
        {
            if (ctx.Input.DashPressed && ctx.Motor.CanDash) { ctx.EndWingSequence(ctx.States.Dash); return; }
            if (!ctx.Input.ChargeHeld) { ctx.EndWingSequence(ctx.States.Idle); return; }
            timer -= dt;
            if (timer > 0f) return;
            if (ctx.Wing.CanWingAgain(ctx.Battery)) ctx.Machine.ChangeState(ctx.States.Wing);
            else ctx.EndWingSequence(ctx.States.Idle);
        }

        public void FixedTick(float dt) => ctx.Motor.Stop();

        public void Exit() { }
    }
}

namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 차징 준비자세 0.5초 (문서 04 §6-4). 진입 시 커서 조준 고정, 윙 횟수 0. 제자리.
    /// 떼면 Idle(소모 없음), Space면 대시, 시간이 다 됐을 때 홀드 중이면 Wing.
    /// </summary>
    public class ChargeState : IPlayerState
    {
        private readonly PlayerController ctx;
        private float timer;

        public ChargeState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            ctx.Facing.Locked = true;
            ctx.Wing.BeginSequence(ctx.SampleAttackAim());
            ctx.Motor.Stop();
            timer = ctx.Hitbox.Data.chargeTime;
        }

        public void Tick(float dt)
        {
            if (ctx.Input.DashPressed && ctx.Motor.CanDash) { ctx.EndWingSequence(ctx.States.Dash); return; }
            if (!ctx.Input.ChargeHeld) { ctx.EndWingSequence(ctx.States.Idle); return; }
            timer -= dt;
            if (timer <= 0f) ctx.Machine.ChangeState(ctx.States.Wing);
        }

        public void FixedTick(float dt) => ctx.Motor.Stop();

        public void Exit() { }
    }
}

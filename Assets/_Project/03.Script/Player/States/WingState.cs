using NightmareTeddy.Core;

namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 윙 1회 0.25초 (문서 04 §6-4). Enter: 배터리 소모(실패하면 Idle) → 횟수 +1 → 포획 → 데미지 → 죽은 적 제외
    /// → (히트스톱·흔들림은 타격감 작업) → 첫 윙만 0.08초 전진.
    /// 도중에 한 번이라도 떼면 기록해 두고, 끝나면 Idle. 아니면 WingInterval. 대시 불가.
    /// </summary>
    public class WingState : IPlayerState
    {
        private readonly PlayerController ctx;
        private float timer;
        private float stepTimer;
        private bool releasedDuringWing;

        public WingState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            var data = ctx.Hitbox.Data;
            releasedDuringWing = false;
            timer = data.wingTime;
            stepTimer = 0f;
            if (!ctx.Battery.TryConsume(data.batteryCost))
            {
                timer = 0f;
                releasedDuringWing = true; // 바로 Idle로
                return;
            }
            ctx.Wing.Strike();
            if (ctx.Wing.WingCount == 1) stepTimer = data.firstWingStepTime;
        }

        public void Tick(float dt)
        {
            if (!ctx.Input.ChargeHeld) releasedDuringWing = true;
            timer -= dt;
            if (timer > 0f) return;
            if (releasedDuringWing) ctx.EndWingSequence(ctx.States.Idle);
            else ctx.Machine.ChangeState(ctx.States.WingInterval);
        }

        public void FixedTick(float dt)
        {
            if (stepTimer > 0f)
            {
                var data = ctx.Hitbox.Data;
                stepTimer -= dt;
                var screenAim = Direction8.ToScreen(ctx.Wing.GroundAim).normalized;
                ctx.Motor.MoveRaw(screenAim * (data.firstWingStep / data.firstWingStepTime));
                return;
            }
            ctx.Motor.Stop();
        }

        public void Exit() { }
    }
}

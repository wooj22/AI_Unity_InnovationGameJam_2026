using NightmareTeddy.Core;

namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 콤보 n타 (문서 04 §6-2).
    /// Startup 시작에 Facing을 갱신하고 그 타 동안 고정 → Active 시작 프레임에 판정 1회, Active 동안 전진(0.2)
    /// → Recovery. 이동 입력은 걷기 × 0.3. 좌클릭은 어느 구간에서든 예약 1개. Space는 콤보를 끊고 대시.
    /// </summary>
    public class SlashState : IPlayerState
    {
        private enum Phase { Startup, Active, Recovery }

        private readonly PlayerController ctx;
        private int step;
        private Phase phase;
        private float timer;
        private bool queued;

        public SlashState(PlayerController ctx) => this.ctx = ctx;

        public int Step => step;
        public Dir8 VisualFacing => ctx.Facing.Current;
        public float Elapsed { get; private set; }

        public void Enter()
        {
            step = ctx.Combo.BeginStep();
            queued = false;
            phase = Phase.Startup;
            timer = ctx.Hitbox.Data.slashSteps[step].startup;
            ctx.Facing.UpdateFrom(ctx.Input.Move);
            Elapsed = 0f;
        }

        public void Tick(float dt)
        {
            if (ctx.Input.DashPressed && ctx.Motor.CanDash)
            {
                ctx.Combo.Break();
                ctx.Machine.ChangeState(ctx.States.Dash);
                return;
            }
            if (ctx.Input.SlashPressed) queued = true;

            var s = ctx.Hitbox.Data.slashSteps[step];
            Elapsed += dt;
            timer -= dt;
            if (timer > 0f) return;

            switch (phase)
            {
                case Phase.Startup:
                    ctx.Hitbox.Slash(step, ctx.Facing.Current);
                    phase = Phase.Active;
                    timer += s.active;
                    break;
                case Phase.Active:
                    phase = Phase.Recovery;
                    timer += s.recovery;
                    break;
                case Phase.Recovery:
                    ctx.Combo.EndStep(step);
                    if (queued) ctx.Machine.ChangeState(ctx.States.Slash); // 같은 상태 재진입 = 다음 타 (3타 뒤는 1타)
                    else if (ctx.Input.Move.sqrMagnitude > 0.0001f) ctx.Machine.ChangeState(ctx.States.Move);
                    else ctx.Machine.ChangeState(ctx.States.Idle);
                    break;
            }
        }

        public void FixedTick(float dt)
        {
            var data = ctx.Hitbox.Data;
            if (phase == Phase.Active)
            {
                // 0.10초 동안 Facing 방향 등속 전진 (= slashStepDistance). 벽에 막히면 물리가 멈춘다.
                float speed = data.slashStepDistance / data.slashSteps[step].active;
                ctx.Motor.MoveRaw(Direction8.ToVector(ctx.Facing.Current) * speed);
                return;
            }
            ctx.Motor.MoveScaled(Direction8.SnapInput(ctx.Input.Move), data.slashMoveMultiplier);
        }

        public void Exit() { }
    }
}

using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 대시 (문서 02·03). 방향 = 입력 순간의 이동 방향(8방향), 입력이 없으면 Facing.
    /// 시작부터 무적, 지속 시간이 끝나면 이동 입력 여부로 Idle/Move.
    /// </summary>
    public class DashState : IPlayerState
    {
        private readonly PlayerController ctx;
        private Vector2 direction;
        private float timer;

        public DashState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            var input = ctx.Input.Move;
            ctx.Facing.UpdateFrom(input);
            direction = input.sqrMagnitude > 0.0001f
                ? Direction8.SnapInput(input)
                : Direction8.ToVector(ctx.Facing.Current);
            timer = ctx.Motor.DashDuration;
            ctx.Health.GrantInvulnerability(ctx.Motor.DashInvulnerability);
        }

        public void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            bool moving = ctx.Input.Move.sqrMagnitude > 0.0001f;
            ctx.Machine.ChangeState(moving ? (IPlayerState)ctx.States.Move : ctx.States.Idle);
        }

        public void FixedTick(float dt) => ctx.Motor.Dash(direction);

        public void Exit() => ctx.Motor.EndDash();
    }
}

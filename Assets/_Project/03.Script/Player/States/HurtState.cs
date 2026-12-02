using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 피격 경직 (문서 03 §1·§5). 경직 시간 동안 가해자 반대 방향으로 넉백(바닥 거리)하고 입력을 받지 않는다.
    /// 끝나면 이동 입력 여부로 Idle/Move. 좌클릭을 유지하면 경직 후 사격을 재개한다.
    /// </summary>
    public class HurtState : IPlayerState
    {
        private readonly PlayerController ctx;
        private float timer;
        private Vector2 velocity;

        public HurtState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            var health = ctx.Health;
            timer = health.HurtStun;
            Vector2 back = -Direction8.ToGroundVector(ctx.Facing.Current);
            Vector2 dir = HitQuery.GroundDirection(ctx.LastHitFrom, ctx.transform.position, back);
            velocity = timer > 0f ? Direction8.ToScreen(dir * health.HurtKnockback) / timer : Vector2.zero;
        }

        public void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            ctx.ResumeMovement();
        }

        public void FixedTick(float dt) => ctx.Motor.MoveRaw(velocity);

        public void Exit() => ctx.Motor.Stop();
    }
}

using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 공격 정의를 받아 HitQuery로 판정하고 IDamageable에 DamageInfo를 전달한다 (문서 15, 04 §6).
    /// 한 번 호출 = 한 타. 같은 적은 한 타에 한 번만 맞는다. 베기 넉백 방향 = 플레이어 → 적 (바닥 좌표).
    /// 히트스톱·화면 흔들림은 타격감 작업에서 연결한다.
    /// </summary>
    public class ChainsawHitbox : MonoBehaviour
    {
        [SerializeField] private ChainsawData data;
        [SerializeField] private LayerMask targetLayers;
        [SerializeField] private float gizmoDuration = 0.25f;

        private readonly List<Collider2D> hits = new List<Collider2D>(16);
        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();

        private SlashStep lastStep;
        private Vector2 lastOrigin, lastForward;
        private float lastTime = -99f;

        public ChainsawData Data => data;

        /// <summary>베기 stepIndex(0~2)를 facing 방향으로 판정한다. 맞힌 대상 수를 돌려준다.</summary>
        public int Slash(int stepIndex, Dir8 facing)
        {
            var step = data.slashSteps[stepIndex];
            Vector2 origin = transform.position;
            Vector2 forward = Direction8.ToGroundVector(facing);

            if (step.shape == HitShape.Fan)
                HitQuery.Fan(origin, forward, step.radius, step.angle, targetLayers, hits);
            else
                HitQuery.Circle(HitQuery.PointAhead(origin, forward, step.offset), step.radius, targetLayers, hits);

            struck.Clear();
            foreach (var c in hits)
            {
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || !struck.Add(target)) continue;
                Vector2 dir = HitQuery.GroundDirection(origin, c.transform.position, forward);
                target.TakeDamage(new DamageInfo(step.damage, dir, step.knockback, step.kind));
            }

            lastStep = step; lastOrigin = origin; lastForward = forward; lastTime = Time.time; lastWasWing = false;
            return struck.Count;
        }

        /// <summary>윙 직사각형 안의 적 콜라이더를 모은다 (데미지는 주지 않음, 포획·데미지는 ChainsawWing이 처리).</summary>
        public void QueryWing(Dir8 facing, List<Collider2D> results)
        {
            Vector2 origin = transform.position;
            Vector2 forward = Direction8.ToGroundVector(facing);
            HitQuery.Box(origin, forward, data.boxLength, data.boxWidth, targetLayers, results);
            lastStep = null; lastOrigin = origin; lastForward = forward; lastTime = Time.time; lastWasWing = true;
        }

        private bool lastWasWing;

        private void OnDrawGizmos()
        {
            if (Time.time - lastTime > gizmoDuration) return;
            Gizmos.color = Color.red;
            if (lastWasWing && lastStep == null)
            {
                HitQuery.DrawBoxGizmo(lastOrigin, lastForward, data.boxLength, data.boxWidth);
                return;
            }
            if (lastStep == null) return;
            if (lastStep.shape == HitShape.Fan)
                HitQuery.DrawFanGizmo(lastOrigin, lastForward, lastStep.radius, lastStep.angle);
            else
                HitQuery.DrawCircleGizmo(HitQuery.PointAhead(lastOrigin, lastForward, lastStep.offset), lastStep.radius);
        }
    }
}

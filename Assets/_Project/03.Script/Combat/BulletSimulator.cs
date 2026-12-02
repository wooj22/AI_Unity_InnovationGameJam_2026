using System.Collections.Generic;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 날아가는 원형 탄. 매 프레임 이동 구간을 CircleCast로 훑어 첫 적 또는 벽에서 멈춘다.
    /// 탄은 총구 높이(barrelHeight)로 날아가므로 폭발 범위는 그만큼 내린 바닥 지점에서 잰다.
    /// </summary>
    public sealed class BulletSimulator
    {
        private struct Bullet
        {
            public WeaponSpec Spec;
            public int Damage;
            public Vector2 Position;
            public Vector2 Direction;     // 화면 좌표 단위 벡터
            public Vector2 GroundAim;     // 바닥 좌표 단위 벡터 (피격 방향)
            public float Speed;           // 화면 유닛/초
            public float Remaining;       // 남은 화면 거리
            public float HiddenFor;       // 총구를 지날 때까지 숨김 거리
            public SpriteRenderer Renderer;
        }

        private readonly List<Bullet> bullets = new List<Bullet>(64);
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private readonly List<Collider2D> blast = new List<Collider2D>(32);
        private readonly HashSet<IDamageable> blasted = new HashSet<IDamageable>();
        private readonly CombatEffects effects;
        private readonly ContactFilter2D filter;
        private readonly LayerMask blastMask;
        private readonly int wallLayer;
        private readonly float barrelHeight;

        public BulletSimulator(CombatEffects effects, ContactFilter2D filter, float barrelHeight)
        {
            this.effects = effects;
            this.filter = filter;
            this.barrelHeight = barrelHeight;
            blastMask = LayerMask.GetMask("Enemy");
            wallLayer = LayerMask.NameToLayer("Wall");
        }

        /// <summary>speedScale·sizeScale은 산탄을 불규칙하게 보이게 하는 탄별 배율 (sizeScale은 보이는 크기만).</summary>
        public void Launch(WeaponSpec spec, int damage, float groundRange, Vector2 origin, Vector2 groundAim, float muzzleDistance,
            float speedScale = 1f, float sizeScale = 1f)
        {
            Vector2 screenDirection = Direction8.ToScreen(groundAim);
            float screenScale = screenDirection.magnitude;
            bullets.Add(new Bullet
            {
                Spec = spec,
                Damage = damage,
                Position = origin,
                Direction = screenDirection / screenScale,
                GroundAim = groundAim,
                Speed = spec.BulletSpeed * speedScale * screenScale,
                Remaining = groundRange * screenScale,
                HiddenFor = muzzleDistance,
                Renderer = effects.AcquireBullet(spec.BulletSize * sizeScale, spec.BulletColor,
                    spec.BulletShape == BulletShape.Laser),
            });
            // 쏜 프레임에 총구까지는 바로 훑어 바로 앞 적도 맞힌다.
            int last = bullets.Count - 1;
            if (!Advance(last, muzzleDistance)) Remove(last);
        }

        public void Tick(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                if (!Advance(i, bullets[i].Speed * dt)) Remove(i);
            }
        }

        /// <summary>방을 떠나거나 재시작할 때.</summary>
        public void Clear()
        {
            for (int i = bullets.Count - 1; i >= 0; i--) Remove(i);
        }

        /// <summary>distance만큼 전진. 탄이 사라져야 하면 false.</summary>
        private bool Advance(int index, float distance)
        {
            var bullet = bullets[index];
            float step = Mathf.Min(distance, bullet.Remaining);
            float radius = bullet.Spec.BulletSize * 0.5f;
            int count = Physics2D.CircleCast(bullet.Position, radius, bullet.Direction, filter, hits, step);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hits[i];
                var target = hit.collider.GetComponentInParent<IDamageable>();
                bool wall = target == null && hit.collider.gameObject.layer == wallLayer;
                if (target == null && !wall) continue;
                var enemy = hit.collider.GetComponentInParent<Enemy>();
                if (enemy != null && (enemy.IsDead || enemy.IsSpawning)) continue;

                Vector2 point = bullet.Position + bullet.Direction * hit.distance;
                if (bullet.Spec.Explodes) Explode(bullet, point);
                else
                {
                    target?.TakeDamage(new DamageInfo(bullet.Damage, bullet.GroundAim, 0f, AttackKind.Bullet));
                    effects.Impact(point, bullet.Direction, wall);
                }
                return false;
            }

            bullet.Position += bullet.Direction * step;
            bullet.Remaining -= step;
            bullet.HiddenFor -= step;
            if (bullet.Remaining <= 0.0001f)
            {
                if (bullet.Spec.Explodes) Explode(bullet, bullet.Position);
                return false;
            }

            var view = bullet.Renderer.transform;
            if (bullet.Spec.BulletShape == BulletShape.Laser)
            {
                // 머리는 탄 위치, 꼬리는 진행 반대로. 총구를 지난 만큼만 늘린다.
                float muzzleOut = Mathf.Max(0f, -bullet.HiddenFor);
                float length = Mathf.Min(bullet.Spec.LaserLength, muzzleOut);
                float angle = Mathf.Atan2(bullet.Direction.y, bullet.Direction.x) * Mathf.Rad2Deg;
                view.SetPositionAndRotation(bullet.Position - bullet.Direction * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
                view.localScale = new Vector3(length, bullet.Spec.BulletSize * 0.5f, 1f);
            }
            else view.position = bullet.Position;
            bullet.Renderer.enabled = bullet.HiddenFor <= 0f;
            bullets[index] = bullet;
            return true;
        }

        private void Explode(Bullet bullet, Vector2 point)
        {
            Vector2 foot = point - Vector2.up * barrelHeight;
            HitQuery.Circle(foot, bullet.Spec.ExplosionRadius, blastMask, blast);
            blasted.Clear();
            foreach (var c in blast)
            {
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || !blasted.Add(target)) continue;
                Vector2 away = HitQuery.GroundDirection(foot, c.transform.position, bullet.GroundAim);
                target.TakeDamage(new DamageInfo(bullet.Damage, away, bullet.Spec.ExplosionKnockback,
                    AttackKind.Explosion));
            }
            effects.Explosion(point, foot, bullet.Spec.ExplosionRadius);
        }

        private void Remove(int index)
        {
            effects.ReleaseBullet(bullets[index].Renderer);
            bullets[index] = bullets[bullets.Count - 1];
            bullets.RemoveAt(bullets.Count - 1);
        }
    }
}

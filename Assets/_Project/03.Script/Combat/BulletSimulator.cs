using System;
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
        private enum HitResult { Miss, Hit, Kill }

        public sealed class Volley
        {
            internal readonly Dictionary<IDamageable, int> Contacts;
            private int remaining;
            private bool hit;
            private bool reported;

            public Volley(int projectileCount, bool trackContacts)
            {
                remaining = projectileCount;
                if (trackContacts) Contacts = new Dictionary<IDamageable, int>();
            }

            internal bool FinishProjectile(bool damaged, bool killed)
            {
                remaining--;
                hit |= damaged;
                if (reported || (!killed && (remaining > 0 || !hit))) return false;

                reported = true;
                return true;
            }
        }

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
            public float DistanceToSmoke;
            public SpriteRenderer Renderer;
            public SpriteRenderer Glow;
            public SpriteRenderer Streak;  // 꼬리 안쪽의 밝은 줄 (trailLength가 있는 둥근 탄)
            public float SizeScale;
            public bool Tracer;
            public Volley Volley;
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
        private readonly Action<bool> shotHit;

        public BulletSimulator(CombatEffects effects, ContactFilter2D filter, float barrelHeight, Action<bool> shotHit)
        {
            this.effects = effects;
            this.filter = filter;
            this.barrelHeight = barrelHeight;
            this.shotHit = shotHit;
            blastMask = LayerMask.GetMask("Enemy");
            wallLayer = LayerMask.NameToLayer("Wall");
        }

        /// <summary>speedScale·sizeScale은 산탄을 불규칙하게 보이게 하는 탄별 배율 (sizeScale은 보이는 크기만).</summary>
        public void Launch(WeaponSpec spec, int damage, float groundRange, Vector2 origin, Vector2 groundAim, float muzzleDistance,
            float speedScale = 1f, float sizeScale = 1f, bool tracer = false, Volley volley = null)
        {
            Vector2 screenDirection = Direction8.ToScreen(groundAim);
            float screenScale = screenDirection.magnitude;
            bool laser = spec.BulletShape == BulletShape.Laser;
            bool trail = !laser && !tracer && spec.TrailLength > 0f;
            Color color = spec.BulletColor;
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
                Tracer = tracer,
                Volley = volley,
                SizeScale = sizeScale,
                Glow = laser ? effects.AcquireBullet(spec.BulletSize, new Color32(255, 64, 48, 90), laser: true)
                    : trail ? effects.AcquireBullet(spec.BulletSize, new Color(color.r, color.g * 0.75f, color.b * 0.5f, 0.38f), laser: true)
                    : null,
                Streak = trail ? effects.AcquireBullet(spec.BulletSize,
                    new Color(1f, Mathf.Lerp(color.g, 1f, 0.6f), Mathf.Lerp(color.b, 1f, 0.45f), 0.85f), laser: true) : null,
                Renderer = effects.AcquireBullet(spec.BulletSize * sizeScale, spec.BulletColor,
                    spec.BulletShape == BulletShape.Laser || tracer),
            });
            // 쏜 프레임에 총구까지는 바로 훑어 바로 앞 적도 맞힌다.
            int last = bullets.Count - 1;
            AdvanceOrFinish(last, muzzleDistance);
        }

        public void Tick(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                AdvanceOrFinish(i, bullets[i].Speed * dt);
            }
        }

        /// <summary>방을 떠나거나 재시작할 때.</summary>
        public void Clear()
        {
            for (int i = bullets.Count - 1; i >= 0; i--) Remove(i);
        }

        private void AdvanceOrFinish(int index, float distance)
        {
            if (Advance(index, distance, out HitResult result)) return;
            var volley = bullets[index].Volley;
            Remove(index);

            bool damaged = result != HitResult.Miss;
            bool killed = result == HitResult.Kill;
            // 처치는 즉시 표시하고, 일반 명중은 뒤따르는 산탄의 처치 여부가 확정된 뒤 표시한다.
            if (volley != null ? volley.FinishProjectile(damaged, killed) : damaged)
                shotHit?.Invoke(killed);
        }

        /// <summary>distance만큼 전진. 탄이 사라져야 하면 false.</summary>
        private bool Advance(int index, float distance, out HitResult result)
        {
            result = HitResult.Miss;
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
                if (bullet.Spec.Explodes)
                {
                    TrailRocket(ref bullet, hit.distance);
                    result = Explode(bullet, point);
                }
                else
                {
                    Vector2 surface = hit.distance > 0.0001f ? hit.point : point;
                    if (wall)
                    {
                        effects.WallImpact(surface, hit.distance > 0.0001f ? hit.normal : -bullet.Direction,
                            bullet.Spec.Kind == WeaponKind.MachineGun);
                    }
                    else
                    {
                        result = ApplyDamage(target, new DamageInfo(bullet.Damage, bullet.GroundAim, 0f,
                            AttackKind.Bullet, bullet.Spec.Kind, surface));
                        effects.EnemyImpact(surface, bullet.Direction, enemy != null && enemy.Data != null
                            ? enemy.Data.impactMaterial : EnemyData.ImpactMaterial.Generic);
                        var contactsByTarget = bullet.Volley?.Contacts;
                        if (contactsByTarget != null)
                        {
                            contactsByTarget.TryGetValue(target, out int contacts);
                            contactsByTarget[target] = ++contacts;
                            if (contacts == 1 && !GameAudio.Play(Sfx.ShotgunHit)) GameAudio.Play(Sfx.EnemyHit);
                            if (contacts == 3) effects.ShotgunImpact(surface, bullet.Direction);
                        }
                    }
                }
                return false;
            }

            if (bullet.Spec.Explodes)
                TrailRocket(ref bullet, step);
            bullet.Position += bullet.Direction * step;
            bullet.Remaining -= step;
            bullet.HiddenFor -= step;
            if (bullet.Remaining <= 0.0001f)
            {
                if (bullet.Spec.Explodes) result = Explode(bullet, bullet.Position);
                return false;
            }

            var view = bullet.Renderer.transform;
            if (bullet.Spec.BulletShape == BulletShape.Laser || bullet.Tracer)
            {
                // 머리는 탄 위치, 꼬리는 진행 반대로. 총구를 지난 만큼만 늘린다.
                float muzzleOut = Mathf.Max(0f, -bullet.HiddenFor);
                float length = Mathf.Min(bullet.Tracer ? 0.44f : bullet.Spec.LaserLength, muzzleOut);
                float angle = Mathf.Atan2(bullet.Direction.y, bullet.Direction.x) * Mathf.Rad2Deg;
                var rotation = Quaternion.Euler(0f, 0f, angle);
                view.SetPositionAndRotation(bullet.Position - bullet.Direction * (length * 0.5f), rotation);
                view.localScale = new Vector3(length, bullet.Spec.BulletSize * 0.5f, 1f);
                if (bullet.Glow != null)
                {
                    float tail = Mathf.Min(bullet.Spec.LaserLength * 1.42f, muzzleOut);
                    bullet.Glow.transform.SetPositionAndRotation(bullet.Position - bullet.Direction * (tail * 0.5f), rotation);
                    bullet.Glow.transform.localScale = new Vector3(tail, bullet.Spec.BulletSize * 0.9f, 1f);
                    bullet.Glow.sortingOrder = -1;
                    bullet.Glow.enabled = tail > 0f;
                }
            }
            else
            {
                view.position = bullet.Position;
                if (bullet.Streak != null)
                {
                    // 긴 흐린 꼬리 위에 짧고 밝은 줄을 겹쳐 뒤로 갈수록 옅어지게 보인다.
                    float muzzleOut = Mathf.Max(0f, -bullet.HiddenFor);
                    float tail = Mathf.Min(bullet.Spec.TrailLength * bullet.SizeScale, muzzleOut);
                    float width = bullet.Spec.BulletSize * bullet.SizeScale;
                    Stretch(bullet.Glow, bullet.Position, bullet.Direction, tail, width * 0.6f, -2);
                    Stretch(bullet.Streak, bullet.Position, bullet.Direction, tail * 0.45f, width * 0.32f, -1);
                }
            }
            bullet.Renderer.enabled = bullet.HiddenFor <= 0f;
            bullets[index] = bullet;
            return true;
        }

        private static void Stretch(SpriteRenderer renderer, Vector2 head, Vector2 direction, float length, float width, int order)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            renderer.transform.SetPositionAndRotation(head - direction * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = new Vector3(length, width, 1f);
            renderer.sortingOrder = order;
            renderer.enabled = length > 0f;
        }

        private void TrailRocket(ref Bullet bullet, float step)
        {
            const float smokeSpacing = 0.32f;
            float visibleFrom = Mathf.Max(0f, bullet.HiddenFor);
            if (step <= visibleFrom) return;
            float mark = visibleFrom + bullet.DistanceToSmoke;
            for (; mark < step; mark += smokeSpacing)
                effects.RocketSmoke(bullet.Position + bullet.Direction * mark, bullet.Direction);
            bullet.DistanceToSmoke = mark - step;
        }

        private HitResult Explode(Bullet bullet, Vector2 point)
        {
            HitResult result = HitResult.Miss;
            Vector2 foot = point - Vector2.up * barrelHeight;
            HitQuery.Circle(foot, bullet.Spec.ExplosionRadius, blastMask, blast);
            blasted.Clear();
            foreach (var c in blast)
            {
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || !blasted.Add(target)) continue;
                Vector2 away = HitQuery.GroundDirection(foot, c.transform.position, bullet.GroundAim);
                HitResult targetResult = ApplyDamage(target, new DamageInfo(bullet.Damage, away, bullet.Spec.ExplosionKnockback,
                    AttackKind.Explosion, bullet.Spec.Kind));
                if (targetResult > result) result = targetResult;
            }
            effects.Explosion(point, foot, bullet.Spec.ExplosionRadius);
            return result;
        }

        private static HitResult ApplyDamage(IDamageable target, DamageInfo info)
        {
            float previousHealth = target.Health;
            target.TakeDamage(info);
            float health = target.Health;
            if (previousHealth <= 0f || health >= previousHealth) return HitResult.Miss;
            return health <= 0f ? HitResult.Kill : HitResult.Hit;
        }

        private void Remove(int index)
        {
            effects.ReleaseBullet(bullets[index].Renderer);
            if (bullets[index].Glow != null) effects.ReleaseBullet(bullets[index].Glow);
            if (bullets[index].Streak != null) effects.ReleaseBullet(bullets[index].Streak);
            bullets[index] = bullets[bullets.Count - 1];
            bullets.RemoveAt(bullets.Count - 1);
        }
    }
}

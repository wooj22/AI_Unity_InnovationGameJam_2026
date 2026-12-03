using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
using NightmareTeddy.Effects;
using UnityEngine;

namespace NightmareTeddy.Player
{
    [RequireComponent(typeof(PlayerMotor), typeof(CircleCollider2D))]
    public sealed class PlayerRailMode : MonoBehaviour
    {
        [SerializeField, Min(0.02f)] private float driveDuration = 4.5f;
        [SerializeField, Min(0.01f)] private float cooldown = 9f;
        [SerializeField, Min(1f)] private float runSpeedMultiplier = 1.15f;
        [Header("일반 몬스터: 막히지 않고 통과하며 발동당 1회 베기")]
        [SerializeField, Min(1)] private int enemyRamDamage = 12;
        [SerializeField, Min(0f)] private float knockbackDistance = 0.6f;
        [Header("보스: 발밑에 막혀 접촉 유지 연속 타격")]
        [SerializeField, Min(1)] private int contactDamage = 2;
        [SerializeField, Min(0.02f)] private float bossContactDamageInterval = 0.02f;
        [SerializeField, Min(0.02f)] private float bossImpactEffectsInterval = 0.08f;
        [SerializeField, Range(0f, 1f)] private float bossImpactVolumeScale = 0.5f;
        [Header("전개·자국")]
        [SerializeField, Min(0.01f)] private float deployTime = 0.35f;
        [SerializeField, Min(0.01f)] private float retractTime = 0.28f;
        [SerializeField, Min(0.05f)] private float trackSpacing = 0.21f;

        private const float ContactSkin = 0.025f;

        private readonly Dictionary<IDamageable, HitTiming> hitTimings = new Dictionary<IDamageable, HitTiming>();
        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
        private readonly List<RaycastHit2D> sweepHits = new List<RaycastHit2D>(16);
        private readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        private ContactFilter2D enemyFilter;
        private Rigidbody2D body;
        private CircleCollider2D feet;
        private PlayerMotor motor;
        private CombatEffects effects;
        private BossController railBoss;
        private CircleCollider2D grindingCollider;
        private Vector2 grindNormal;
        private Vector2 previousCenter;
        private float distanceToTrack;
        private float driveLeft;
        private float cooldownLeft;

        public bool Available => GameSession.RailModeUnlocked || CheatMode.Enabled;
        public bool Engaged { get; private set; }
        public bool Driving { get; private set; }
        public bool CanStart => Available && !Engaged && cooldownLeft <= 0f;
        public bool DriveFinished => driveLeft <= 0f;
        public float Deployment { get; private set; }
        public float DriveProgress => Mathf.Clamp01(driveLeft / driveDuration);
        public float CooldownProgress => Mathf.Clamp01(1f - cooldownLeft / cooldown);
        public float Duration => driveDuration;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            feet = GetComponent<CircleCollider2D>();
            motor = GetComponent<PlayerMotor>();
            effects = GetComponent<CombatEffects>();
            enemyFilter = new ContactFilter2D { useTriggers = false };
            enemyFilter.SetLayerMask(LayerMask.GetMask("Enemy"));
        }

        public void TickCooldown(float dt)
        {
            if (cooldownLeft <= 0f) return;
            cooldownLeft = Mathf.Max(0f, cooldownLeft - dt);
            if (cooldownLeft <= 0f) GameAudio.Play(Sfx.RailReady);
        }

        public void Begin()
        {
            Engaged = true;
            GameAudio.Play(Sfx.RailDeploy);
            driveLeft = driveDuration;
            hitTimings.Clear();
            struck.Clear();
            motor.MoveRaw(Vector2.zero);
        }

        public void AnimateDeployment(float dt, bool retracting)
        {
            float target = retracting ? 0f : 1f;
            float seconds = retracting ? retractTime : deployTime;
            Deployment = Mathf.MoveTowards(Deployment, target, dt / seconds);
        }

        public void BeginDrive()
        {
            previousCenter = FootCenter();
            distanceToTrack = trackSpacing * 0.5f;
            Driving = true;
            GameAudio.StartLoop(Sfx.RailLoop);
            effects?.RailShift(previousCenter, true);
            railBoss = FindAnyObjectByType<BossController>();
            if (railBoss != null) railBoss.SetRailBlocking(true);
        }

        public void FixedDrive(Vector2 direction, float dt)
        {
            HitAlongTravel(direction);
            float time = Mathf.Min(driveLeft, dt);
            Vector2 velocity = direction * (motor.RunSpeed * runSpeedMultiplier * time / dt);
            motor.MoveRaw(ResolveContacts(FootCenter(), velocity, dt));
            driveLeft -= time;
        }

        public void Brake()
        {
            if (Driving)
            {
                HitAlongTravel(Vector2.zero);
                effects?.RailShift(previousCenter, false);
            }
            GameAudio.StopLoop(Sfx.RailLoop);
            if (Engaged) GameAudio.Play(Sfx.RailRetract);
            Driving = false;
            ReleaseBossBlocker();
            motor.MoveRaw(Vector2.zero);
        }

        public void Finish()
        {
            if (!Engaged) return;
            Driving = Engaged = false;
            GameAudio.StopLoop(Sfx.RailLoop);
            ReleaseBossBlocker();
            Deployment = 0f;
            cooldownLeft = cooldown;
            hitTimings.Clear();
            struck.Clear();
            motor.MoveRaw(Vector2.zero);
        }

        private Vector2 FootCenter() => body.position + (Vector2)transform.TransformVector(feet.offset);

        private void OnDisable()
        {
            ReleaseBossBlocker();
            GameAudio.StopLoop(Sfx.RailLoop);
        }

        private void ReleaseBossBlocker()
        {
            if (railBoss != null) railBoss.SetRailBlocking(false);
            railBoss = null;
            grindingCollider = null;
        }

        private Vector2 ResolveContacts(Vector2 center, Vector2 velocity, float dt)
        {
            float speed = velocity.magnitude;
            if (speed <= 0.0001f)
            {
                grindingCollider = null;
                return velocity;
            }

            var contact = new DriveContact(center, feet.bounds.extents.x, velocity, dt);
            if (railBoss != null && railBoss.RailFeet.isActiveAndEnabled)
                ResolveBossContact(railBoss.RailFeet, ref contact);
            grindingCollider = contact.Collider;
            grindNormal = contact.Normal;
            return contact.Result;
        }

        private struct DriveContact
        {
            public readonly Vector2 Center, Velocity;
            public readonly float Radius, DeltaTime, Speed;
            public float Earliest;
            public Vector2 Result;
            public CircleCollider2D Collider;
            public Vector2 Normal;

            public DriveContact(Vector2 center, float radius, Vector2 velocity, float dt)
            {
                Center = center;
                Radius = radius;
                Velocity = velocity;
                DeltaTime = dt;
                Speed = velocity.magnitude;
                Earliest = 1f;
                Result = velocity;
                Collider = null;
                Normal = Vector2.zero;
            }
        }

        // Boss only: stop at its feet and grind. Regular enemies never block; HitAlongTravel slices them.
        private void ResolveBossContact(CircleCollider2D circle, ref DriveContact drive)
        {
            float targetRadius = circle.bounds.extents.x;
            Vector2 targetCenter = railBoss.RailFootCenter;
            Vector2 offset = drive.Center - targetCenter;
            float distance = offset.magnitude;
            Vector2 away = distance > 0.001f ? offset / distance : -drive.Velocity / drive.Speed;
            float radius = drive.Radius + targetRadius;
            bool held = grindingCollider == circle && distance <= radius + ContactSkin + drive.Speed * drive.DeltaTime;
            Vector2 normal = held ? grindNormal : away;
            if (Vector2.Dot(drive.Velocity, normal) >= -drive.Speed * 0.05f) return;

            if (held || distance <= radius + ContactSkin)
            {
                if (drive.Earliest > 0f)
                {
                    drive.Earliest = 0f;
                    drive.Collider = circle;
                    drive.Normal = normal;
                    // Follow the contact point's measured position. Collision constraints can stop a moving body's requested velocity.
                    Vector2 anchor = targetCenter + normal * (radius + ContactSkin * 0.5f);
                    drive.Result = Vector2.ClampMagnitude((anchor - drive.Center) / drive.DeltaTime, drive.Speed);
                }
                // The boss is shoved along the drive heading.
                StrikeBoss(targetCenter + normal * targetRadius, normal, drive.Velocity / drive.Speed, drive.DeltaTime);
                return;
            }

            // Approach the contact point before applying damage.
            float length = drive.Speed * drive.DeltaTime;
            Vector2 heading = drive.Velocity / drive.Speed;
            float along = -Vector2.Dot(offset, heading);
            float shell = radius + ContactSkin * 0.5f;
            float chord = shell * shell - (offset + heading * along).sqrMagnitude;
            if (along <= 0f || chord < 0f) return;
            float fraction = (along - Mathf.Sqrt(chord)) / length;
            if (fraction >= drive.Earliest) return;
            drive.Earliest = Mathf.Max(0f, fraction);
            drive.Result = drive.Velocity * drive.Earliest;
        }

        private void StrikeBoss(Vector2 point, Vector2 away, Vector2 push, float dt)
        {
            IDamageable target = railBoss;
            double now = Time.fixedTimeAsDouble;
            const double tolerance = 0.0001;
            bool first = !hitTimings.TryGetValue(target, out HitTiming timing);
            if (!first && now + tolerance < timing.DamageAt) return;

            // Carry fractional physics steps forward while contact holds to preserve the configured DPS.
            double anchor = !first && timing.DamageAt >= now - dt - tolerance ? timing.DamageAt : now;
            timing.DamageAt = anchor + bossContactDamageInterval;
            bool showImpact = first || now + tolerance >= timing.EffectsAt;
            if (showImpact) timing.EffectsAt = now + bossImpactEffectsInterval;
            hitTimings[target] = timing;

            target.TakeDamage(new DamageInfo(contactDamage, Direction8.ToGround(push).normalized, 0f, AttackKind.Rail,
                impactPoint: point, suppressImpactEffects: !showImpact));
            if (!showImpact) return;
            effects?.RailBossImpact(point + Vector2.up * 0.12f, away);
            GameAudio.Play(Sfx.RailRam, bossImpactVolumeScale);
        }

        private struct HitTiming
        {
            public double DamageAt;
            public double EffectsAt;
        }

        private void HitAlongTravel(Vector2 direction)
        {
            Vector2 center = FootCenter();
            Vector2 travel = center - previousCenter;
            float radius = feet.bounds.extents.x;
            if (travel.sqrMagnitude > 0.000001f)
            {
                float distance = travel.magnitude;
                Vector2 heading = travel / distance;
                for (; distanceToTrack <= distance; distanceToTrack += trackSpacing)
                    effects?.RailTrack(previousCenter + heading * distanceToTrack, heading, trackSpacing);
                distanceToTrack -= distance;

                // Sweep the distance the rigidbody actually covered, including motion stopped by a wall.
                Physics2D.CircleCast(previousCenter, radius, heading, enemyFilter, sweepHits, distance);
                foreach (var hit in sweepHits) StrikeEnemy(hit.collider, center, travel);
            }
            Physics2D.OverlapCircle(center, radius, enemyFilter, overlaps);
            foreach (var overlap in overlaps) StrikeEnemy(overlap, center, direction);
            previousCenter = center;
        }

        private void StrikeEnemy(Collider2D hit, Vector2 center, Vector2 direction)
        {
            if (hit == null || !hit.isActiveAndEnabled) return;
            var enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && (enemy.IsDead || enemy.IsSpawning || enemy.IsCaptured)) return;
            if (hit.GetComponentInParent<BossController>() != null) return;
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || !struck.Add(target)) return;

            Vector2 away = direction.sqrMagnitude > 0.000001f
                ? Direction8.ToGround(direction).normalized
                : HitQuery.GroundDirection(center, hit.bounds.center, Vector2.right);
            effects?.RailEnemyImpact(enemy != null ? (Vector2)enemy.transform.position : center, Direction8.ToScreen(away).normalized);
            GameAudio.Play(Sfx.RailRam);
            target.TakeDamage(new DamageInfo(enemyRamDamage, away, knockbackDistance, AttackKind.Rail));
        }
    }
}

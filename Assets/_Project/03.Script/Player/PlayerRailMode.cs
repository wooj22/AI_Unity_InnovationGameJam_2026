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
        [SerializeField, Min(0.02f)] private float driveDuration = 7f;
        [SerializeField, Min(0.01f)] private float cooldown = 12f;
        [SerializeField, Min(1f)] private float runSpeedMultiplier = 1.15f;
        [SerializeField, Min(1)] private int contactDamage = 12;
        [SerializeField, Min(0f)] private float knockbackDistance = 0.6f;
        [SerializeField, Min(0.01f)] private float deployTime = 0.35f;
        [SerializeField, Min(0.01f)] private float retractTime = 0.28f;
        [SerializeField, Min(0.05f)] private float trackSpacing = 0.21f;

        [Header("보스 발밑 충돌")]
        [SerializeField, Min(1)] private int bossImpactDamage = 8;
        [SerializeField, Min(0.01f)] private float bossImpactInterval = 0.75f;
        [SerializeField, Min(0f)] private float bossRecoilSpeed = 4.5f;
        private const float BossContactSkin = 0.015f;

        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
        private readonly List<RaycastHit2D> sweepHits = new List<RaycastHit2D>(16);
        private readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        private ContactFilter2D enemyFilter;
        private ContactFilter2D bossFeetFilter;
        private Rigidbody2D body;
        private CircleCollider2D feet;
        private PlayerMotor motor;
        private CombatEffects effects;
        private BossController railBoss;
        private double nextBossImpact;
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
            bossFeetFilter = new ContactFilter2D { useTriggers = false };
            bossFeetFilter.SetLayerMask(LayerMask.GetMask("BossRailFeet"));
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
            motor.MoveRaw(ResolveBossContact(velocity, dt));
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
            nextBossImpact = 0;
        }

        private Vector2 ResolveBossContact(Vector2 velocity, float dt)
        {
            if (railBoss == null || !railBoss.RailFeet.isActiveAndEnabled) return velocity;

            var blocker = railBoss.RailFeet;
            Vector2 center = FootCenter();
            Vector2 bossCenter = railBoss.RailFootCenter;
            Vector2 offset = center - bossCenter;
            float radius = feet.bounds.extents.x;
            float bossRadius = blocker.bounds.extents.x;
            float gap = offset.magnitude - radius - bossRadius;
            Vector2 away = offset.sqrMagnitude > 0.000001f ? offset.normalized
                : velocity.sqrMagnitude > 0.000001f ? -velocity.normalized : Vector2.down;
            float stopDistance = 0f;

            if (gap > BossContactSkin)
            {
                float travel = velocity.magnitude * dt;
                if (gap > travel + BossContactSkin) return velocity;
                Physics2D.CircleCast(center, radius, velocity.normalized, bossFeetFilter, sweepHits, travel + BossContactSkin);
                RaycastHit2D hit = default;
                foreach (var result in sweepHits)
                {
                    if (result.collider != blocker) continue;
                    hit = result;
                    break;
                }
                if (hit.collider == null) return velocity;
                away = hit.normal;
                stopDistance = Mathf.Max(0f, hit.distance - BossContactSkin);
            }
            else if (gap >= -BossContactSkin && Vector2.Dot(velocity - blocker.attachedRigidbody.linearVelocity, away) >= 0f)
            {
                return velocity;
            }

            double now = Time.fixedTimeAsDouble;
            const double fixedTimeTolerance = 0.0001;
            if (now + fixedTimeTolerance >= nextBossImpact)
            {
                // Keep the impact interval on sustained contact when it falls between physics steps.
                double due = nextBossImpact > now - dt - fixedTimeTolerance ? nextBossImpact : now;
                nextBossImpact = due + bossImpactInterval;
                railBoss.TakeDamage(new DamageInfo(bossImpactDamage, Direction8.ToGround(-away).normalized, 0f, AttackKind.Rail));
                effects?.RailBossImpact(bossCenter + away * bossRadius, away);
                GameAudio.Play(Sfx.RailRam);
                return away * bossRecoilSpeed;
            }

            if (stopDistance > 0f) return Vector2.ClampMagnitude(velocity, stopDistance / dt);
            return velocity - away * Mathf.Min(0f, Vector2.Dot(velocity, away));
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
                foreach (var hit in sweepHits) Strike(hit.collider, center, travel);
            }
            Physics2D.OverlapCircle(center, radius, enemyFilter, overlaps);
            foreach (var overlap in overlaps) Strike(overlap, center, direction);
            previousCenter = center;
        }

        private void Strike(Collider2D hit, Vector2 center, Vector2 direction)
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
            target.TakeDamage(new DamageInfo(contactDamage, away, knockbackDistance, AttackKind.Rail));
        }
    }
}

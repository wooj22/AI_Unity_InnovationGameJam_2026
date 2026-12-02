using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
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

        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
        private readonly List<RaycastHit2D> sweepHits = new List<RaycastHit2D>(16);
        private readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        private ContactFilter2D enemyFilter;
        private Rigidbody2D body;
        private CircleCollider2D feet;
        private PlayerMotor motor;
        private Vector2 previousCenter;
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
            enemyFilter = new ContactFilter2D { useTriggers = false };
            enemyFilter.SetLayerMask(LayerMask.GetMask("Enemy"));
        }

        public void TickCooldown(float dt) => cooldownLeft = Mathf.Max(0f, cooldownLeft - dt);

        public void Begin()
        {
            Engaged = true;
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
            Driving = true;
        }

        public void FixedDrive(Vector2 direction, float dt)
        {
            HitAlongTravel(direction);
            float time = Mathf.Min(driveLeft, dt);
            motor.MoveRaw(direction * (motor.RunSpeed * runSpeedMultiplier * time / dt));
            driveLeft -= time;
        }

        public void Brake()
        {
            if (Driving) HitAlongTravel(Vector2.zero);
            Driving = false;
            motor.MoveRaw(Vector2.zero);
        }

        public void Finish()
        {
            if (!Engaged) return;
            Driving = Engaged = false;
            Deployment = 0f;
            cooldownLeft = cooldown;
            struck.Clear();
            motor.MoveRaw(Vector2.zero);
        }

        private Vector2 FootCenter() => body.position + (Vector2)transform.TransformVector(feet.offset);

        private void HitAlongTravel(Vector2 direction)
        {
            Vector2 center = FootCenter();
            Vector2 travel = center - previousCenter;
            float radius = feet.bounds.extents.x;
            if (travel.sqrMagnitude > 0.000001f)
            {
                // Sweep the distance the rigidbody actually covered, including motion stopped by a wall.
                Physics2D.CircleCast(previousCenter, radius, travel.normalized, enemyFilter, sweepHits, travel.magnitude);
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
            var boss = hit.GetComponentInParent<BossController>();
            if (boss != null && boss.Current is not (BossController.State.Chase or BossController.State.Summon)) return;
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || !struck.Add(target)) return;

            Vector2 away = direction.sqrMagnitude > 0.000001f
                ? Direction8.ToGround(direction).normalized
                : HitQuery.GroundDirection(center, hit.bounds.center, Vector2.right);
            target.TakeDamage(new DamageInfo(contactDamage, away, knockbackDistance, AttackKind.Rail));
        }
    }
}

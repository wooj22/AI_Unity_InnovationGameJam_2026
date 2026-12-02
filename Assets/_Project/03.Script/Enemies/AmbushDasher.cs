using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 깜짝 상자 (문서 06 §4, §7-5): Hidden → Pop → Aim → Dash → Rest → Aim ... (다시 숨지 않음).
    /// - Hidden: 바닥 거리 ≤ detectRadius, 맞음, 포획 → Pop. Hidden·Pop은 몸통 데미지 꺼짐.
    /// - Aim 시작 순간 플레이어 쪽을 8방향으로 고정. Dash는 등속, Wall 레이어에 부딪히면 즉시 Rest.
    /// - 넉백·경직은 Rest 중에만. 포획되면 행동이 끊기고 해제 후 Aim부터.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class AmbushDasher : MonoBehaviour
    {
        public enum Phase { Hidden, Pop, Aim, Dash, Rest }

        [SerializeField] private bool startHidden = true;
        [Tooltip("꺼져 있으면 숨기 단계 없이 얼굴이 나온 상태(Aim)로 등장한다. 스포너의 숨김 지정도 무시 (2026-12-03 우정: 숨기 단계 제거)")]
        [SerializeField] private bool allowHiding = false;
        [SerializeField] private LayerMask wallLayers;

        private Enemy enemy;
        private Phase phase;
        private bool entered;
        private float timer;
        private Vector2 dashDirection;

        public Phase Current => phase;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            enemy.Damaged += OnDamaged;
            enemy.CaptureBegan += OnCaptureBegan;
        }

        private void OnDestroy()
        {
            if (enemy == null) return;
            enemy.Damaged -= OnDamaged;
            enemy.CaptureBegan -= OnCaptureBegan;
        }

        private void OnEnable() => SetPhase(startHidden && allowHiding ? Phase.Hidden : Phase.Aim);

        /// <summary>스포너용: 숨은 상태(Hidden) 또는 튀어나온 상태(Aim부터)로 시작. allowHiding이 꺼져 있으면 항상 Aim부터.</summary>
        public void SetStartHidden(bool hidden)
        {
            startHidden = hidden;
            SetPhase(hidden && allowHiding ? Phase.Hidden : Phase.Aim);
        }

        private void OnDamaged(Enemy _, DamageInfo __)
        {
            if (phase == Phase.Hidden) SetPhase(Phase.Pop);
        }

        // 포획: 숨어 있던 상자는 튀어나온 상태로, 돌진은 끊김 → 풀려나 움직일 수 있게 되면 Aim부터
        private void OnCaptureBegan(Enemy _) => SetPhase(Phase.Aim);

        private void SetPhase(Phase next)
        {
            phase = next;
            entered = false;
            enemy.ContactSuppressed = next == Phase.Hidden || next == Phase.Pop;
            enemy.KnockbackAllowed = next == Phase.Rest;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        public void Step(float dt)
        {
            // 숨기는 플레이어가 죽어도 그대로, 나머지는 enemy.CanAct일 때만 진행
            if (phase == Phase.Hidden)
            {
                if (enemy.IsDead || enemy.IsCaptured || enemy.IsSpawning) return;
                enemy.Body.linearVelocity = Vector2.zero;
                if (enemy.TargetAlive && GroundDistanceToTarget() <= enemy.Data.detectRadius) SetPhase(Phase.Pop);
                return;
            }
            if (!enemy.CanAct) return;
            var d = enemy.Data;
            if (!entered) Enter(d);
            timer -= dt;
            switch (phase)
            {
                case Phase.Pop:
                    enemy.Body.linearVelocity = Vector2.zero;
                    if (timer <= 0f) SetPhase(Phase.Aim);
                    break;
                case Phase.Aim:
                    enemy.Body.linearVelocity = Vector2.zero;
                    if (timer <= 0f) SetPhase(Phase.Dash);
                    break;
                case Phase.Dash:
                    enemy.Body.linearVelocity = dashDirection * d.dashSpeed;
                    if (timer <= 0f) SetPhase(Phase.Rest);
                    break;
                case Phase.Rest:
                    enemy.Body.linearVelocity = Vector2.zero;
                    if (timer <= 0f) SetPhase(Phase.Aim);
                    break;
            }
        }

        private void Enter(EnemyData d)
        {
            entered = true;
            switch (phase)
            {
                case Phase.Pop: timer = d.popTime; break;
                case Phase.Aim:
                    timer = d.aimTime;
                    dashDirection = Direction8.SnapWorld((Vector2)enemy.Target.transform.position - enemy.Body.position);
                    if (dashDirection == Vector2.zero) dashDirection = Direction8.ToVector(enemy.Facing);
                    enemy.FaceMovement(dashDirection);
                    break;
                case Phase.Dash: timer = d.dashTime; break;
                case Phase.Rest: timer = d.restTime; break;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (phase != Phase.Dash || (wallLayers.value & (1 << collision.gameObject.layer)) == 0) return;
            SetPhase(Phase.Rest);
        }

        private float GroundDistanceToTarget() =>
            Direction8.ToGround((Vector2)enemy.Target.transform.position - enemy.Body.position).magnitude;
    }
}

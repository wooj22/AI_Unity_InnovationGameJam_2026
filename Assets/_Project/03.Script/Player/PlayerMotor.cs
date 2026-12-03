using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>Rigidbody2D 속도 지정 (문서 03). 이동 수치는 여기 인스펙터에서 조정한다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("이동 (유닛/초)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 5.5f;
        [Tooltip("재장전 중 이동 속도. 재장전 중에는 달리기·대시가 막힌다.")]
        [SerializeField] private float reloadMoveSpeed = 2.5f;

        [Header("대시")]
        [SerializeField] private float dashSpeed = 18f;
        [SerializeField, Range(0.1f, 1f)] private float attackDashSpeedMultiplier = 0.5f;
        [SerializeField] private float dashDuration = 0.22f;
        [SerializeField] private float dashInvulnerability = 0.26f;
        [SerializeField] private float dashCooldown = 0.5f;

        [Header("증강 카드")]
        [SerializeField, Min(0.01f)] private float movementBonusPerPick = 0.15f;
        [SerializeField, Range(0.1f, 0.99f)] private float dashCooldownScalePerPick = 0.8f;

        [Header("사격 반동 (샷건·바주카 등 WeaponSpec.playerRecoil)")]
        [Tooltip("반동 속도가 줄어드는 감속 (유닛/초²). 클수록 짧게 밀린다.")]
        [SerializeField, Min(1f)] private float recoilDeceleration = 50f;

        private Rigidbody2D body;
        private float dashCooldownLeft;
        private float dashCooldownTotal;
        private Vector2 recoilVelocity;
        private float initialRecoilSpeed;

        public float DashDuration => dashDuration;
        public float DashInvulnerability => dashInvulnerability;
        public bool CanDash => dashCooldownLeft <= 0f;
        public float DashCooldownProgress => CanDash ? 1f : Mathf.Clamp01(1f - dashCooldownLeft / dashCooldownTotal);
        public float MovementBonusPerPick => movementBonusPerPick;
        public float DashCooldownScalePerPick => dashCooldownScalePerPick;
        public float RunSpeed => runSpeed * MovementScale;
        internal Vector2 Position => body.position;
        private float MovementScale => 1f + movementBonusPerPick * GameSession.MovementUpgrades;

        /// <summary>쿨타임 진행. PlayerController.Update가 deltaTime으로 부른다.</summary>
        public void Tick(float dt)
        {
            if (dashCooldownLeft > 0f) dashCooldownLeft -= dt;
        }

        public bool IsRecoiling => recoilVelocity.sqrMagnitude > 0.000001f;
        public Vector2 RecoilVelocity => recoilVelocity;
        internal float RecoilProgress => IsRecoiling ? 1f - recoilVelocity.magnitude / initialRecoilSpeed : 1f;

        public void StartRecoil(Vector2 velocity)
        {
            recoilVelocity = velocity;
            initialRecoilSpeed = velocity.magnitude;
        }

        public bool ApplyRecoil(float dt)
        {
            if (!IsRecoiling) return false;

            // 평균 속도를 적용해 마지막 물리 틱 도중 반동이 끝나도 이동 거리가 튀지 않게 한다.
            float duration = Mathf.Min(dt, recoilVelocity.magnitude / recoilDeceleration);
            Vector2 nextVelocity = Vector2.MoveTowards(recoilVelocity, Vector2.zero, recoilDeceleration * dt);
            body.linearVelocity = (recoilVelocity + nextVelocity) * (0.5f * duration / dt);
            recoilVelocity = nextVelocity;
            return true;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        /// <summary>direction은 8방향 단위 벡터 (Direction8.SnapInput).</summary>
        public void Move(Vector2 direction, bool running) =>
            body.linearVelocity = direction * (running ? RunSpeed : walkSpeed * MovementScale);

        /// <summary>재장전 중 이동 (Shift와 관계없이 reloadMoveSpeed).</summary>
        public void MoveReloading(Vector2 direction) =>
            body.linearVelocity = direction * (reloadMoveSpeed * MovementScale);

        /// <summary>걷기 속도 × factor (사격 중 이동).</summary>
        public void MoveScaled(Vector2 direction, float factor) =>
            body.linearVelocity = direction * (walkSpeed * factor * MovementScale);

        /// <summary>속도를 그대로 지정 (피격 넉백 등).</summary>
        public void MoveRaw(Vector2 velocity) => body.linearVelocity = velocity;

        public void Dash(Vector2 direction, bool attacking) =>
            body.linearVelocity = direction * (dashSpeed * (attacking ? attackDashSpeedMultiplier : 1f));

        /// <summary>대시 종료 시점부터 쿨타임.</summary>
        public void EndDash()
        {
            dashCooldownTotal = dashCooldown * Mathf.Pow(dashCooldownScalePerPick, GameSession.DashCooldownUpgrades);
            dashCooldownLeft = dashCooldownTotal;
            Stop();
        }

        public void Stop() => body.linearVelocity = Vector2.zero;

        internal void StopImmediately()
        {
            recoilVelocity = Vector2.zero;
            Stop();
        }
    }
}

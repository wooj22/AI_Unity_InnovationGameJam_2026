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

        private Rigidbody2D body;
        private float dashCooldownLeft;

        public float DashDuration => dashDuration;
        public float DashInvulnerability => dashInvulnerability;
        public bool CanDash => dashCooldownLeft <= 0f;
        public float DashCooldownProgress => CanDash ? 1f : Mathf.Clamp01(1f - dashCooldownLeft / dashCooldown);

        /// <summary>쿨타임 진행. PlayerController.Update가 deltaTime으로 부른다.</summary>
        public void Tick(float dt)
        {
            if (dashCooldownLeft > 0f) dashCooldownLeft -= dt;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        /// <summary>direction은 8방향 단위 벡터 (Direction8.SnapInput).</summary>
        public void Move(Vector2 direction, bool running) =>
            body.linearVelocity = direction * (running ? runSpeed : walkSpeed);

        /// <summary>재장전 중 이동 (Shift와 관계없이 reloadMoveSpeed).</summary>
        public void MoveReloading(Vector2 direction) => body.linearVelocity = direction * reloadMoveSpeed;

        /// <summary>걷기 속도 × factor (사격 중 이동).</summary>
        public void MoveScaled(Vector2 direction, float factor) =>
            body.linearVelocity = direction * (walkSpeed * factor);

        /// <summary>속도를 그대로 지정 (피격 넉백 등).</summary>
        public void MoveRaw(Vector2 velocity) => body.linearVelocity = velocity;

        public void Dash(Vector2 direction, bool attacking) =>
            body.linearVelocity = direction * (dashSpeed * (attacking ? attackDashSpeedMultiplier : 1f));

        /// <summary>대시 종료 시점부터 쿨타임.</summary>
        public void EndDash()
        {
            dashCooldownLeft = dashCooldown;
            Stop();
        }

        public void Stop() => body.linearVelocity = Vector2.zero;
    }
}

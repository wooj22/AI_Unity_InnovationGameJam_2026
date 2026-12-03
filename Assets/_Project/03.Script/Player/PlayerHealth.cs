using System;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// 체력, 피격, 무적 (문서 03 §1·§5, 09 §7). 무적 타이머는 PlayerController.Tick이 deltaTime으로 흘린다(히트스톱 중 멈춤).
    /// 피격하면 Damaged(가해자 위치), 체력 0이면 Died. 전역 전이(Hurt/Dead)는 컨트롤러가 이벤트를 받아 처리한다.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 5;
        [Header("피격 (문서 03 §1)")]
        [SerializeField] private float hurtInvulnerability = 1.0f;
        [SerializeField] private float hurtStun = 0.2f;
        [Tooltip("바닥 거리")]
        [SerializeField] private float hurtKnockback = 1.0f;

        private float invulnerableLeft;
        private float blinkLeft;
        private PlayerRailMode rail;

        public int Current { get; private set; }
        public int Max => maxHealth + GameSession.MaxHealthUpgrades;
        public bool IsDead => Current <= 0;
        internal bool HasLostArm { get; private set; }
        public bool IsInvulnerable => invulnerableLeft > 0f || (rail != null && rail.Engaged);
        /// <summary>피격 무적 중 (깜빡임 표시용. 대시 무적은 깜빡이지 않는다).</summary>
        public bool IsBlinking => blinkLeft > 0f && !IsDead;
        public float HurtStun => hurtStun;
        public float HurtKnockback => hurtKnockback;

        /// <summary>(현재, 최대). HUD용.</summary>
        public event Action<int, int> OnChanged;
        /// <summary>피격(살아 있음). 인자는 가해자 위치(화면 좌표).</summary>
        public event Action<Vector2> Damaged;
        public event Action Died;

        private void Awake() => Current = maxHealth;

        internal void SetRailMode(PlayerRailMode mode) => rail = mode;

        public void Tick(float dt)
        {
            if (invulnerableLeft > 0f) invulnerableLeft -= dt;
            if (blinkLeft > 0f) blinkLeft -= dt;
        }

        /// <summary>지금부터 duration초 무적. 이미 더 긴 무적이 있으면 그대로 둔다.</summary>
        public void GrantInvulnerability(float duration) =>
            invulnerableLeft = Mathf.Max(invulnerableLeft, duration);

        /// <summary>몸통 데미지. 무적·사망 중이면 무시하고 false.</summary>
        public bool TakeDamage(int amount, Vector2 from)
        {
            if (amount <= 0 || IsDead || IsInvulnerable) return false;
            if (!CheatMode.Enabled) UpdateCurrent(Current - amount);
            invulnerableLeft = hurtInvulnerability;
            blinkLeft = hurtInvulnerability;
            OnChanged?.Invoke(Current, Max);
            if (IsDead) Died?.Invoke();
            else Damaged?.Invoke(from);
            return true;
        }

        /// <summary>씬 시작 시 GameSession 값으로 맞춘다 (방 진행 작업).</summary>
        public void Set(int value)
        {
            UpdateCurrent(value);
            OnChanged?.Invoke(Current, Max);
        }

        private void UpdateCurrent(int value)
        {
            Current = Mathf.Clamp(value, 0, Max);
            // A lethal hit preserves which parts were attached immediately before the hit.
            if (Current > 0) HasLostArm = Current <= Max / 2;
        }

        public void UpgradeMaxHealth()
        {
            GameSession.MaxHealthUpgrades++;
            Set(Max);
        }
    }
}

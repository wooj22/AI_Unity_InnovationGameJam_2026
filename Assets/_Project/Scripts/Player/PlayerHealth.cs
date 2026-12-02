using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// 체력과 무적 (문서 03). 지금은 무적 타이머만 있다 (대시 무적).
    /// 체력·피격·Damaged/Died 이벤트는 피격 작업에서 채운다.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        private float invulnerableUntil;

        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>지금부터 duration초 무적. 이미 더 긴 무적이 있으면 그대로 둔다.</summary>
        public void GrantInvulnerability(float duration) =>
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
    }
}

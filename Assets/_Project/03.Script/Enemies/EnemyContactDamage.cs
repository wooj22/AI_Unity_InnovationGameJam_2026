using NightmareTeddy.Player;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 몸통 데미지 (문서 03 §5, 06 §7-3). 자식 Contact 트리거(EnemyContact 레이어)에 붙인다.
    /// 트리거 Stay로 판정하므로 무적이 끝났는데 계속 닿아 있으면 다시 맞는다. 무적 판정은 PlayerHealth가 한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField] private Enemy enemy;
        private BossController boss;

        private void Awake()
        {
            if (enemy == null) enemy = GetComponentInParent<Enemy>();
            if (enemy == null) boss = GetComponentInParent<BossController>();
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;
            if (enemy != null && enemy.ContactActive)
                health.TakeDamage(enemy.Data.contactDamage, enemy.transform.position);
            else if (boss != null)
                boss.TryContact(health);
        }
    }
}

using NightmareTeddy.Combat;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 처치 시 EnemyData.batteryDrop만큼 배터리 아이템을 떨어뜨린다 (문서 05 §3, §7-2).
    /// 0이면 아무것도 안 한다. 몬스터 프리팹 루트에 Enemy와 함께 붙인다.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class EnemyBatteryDrop : MonoBehaviour
    {
        [SerializeField] private BatteryPickup pickupPrefab;

        private Enemy enemy;

        private void Awake() => enemy = GetComponent<Enemy>();
        private void OnEnable() { if (enemy != null) enemy.Died += OnDied; }
        private void OnDisable() { if (enemy != null) enemy.Died -= OnDied; }

        private void OnDied(Enemy e)
        {
            int amount = e.Data != null ? e.Data.batteryDrop : 0;
            if (amount <= 0 || pickupPrefab == null) return;

            PlayerBattery battery = e.Target != null
                ? e.Target.GetComponent<PlayerBattery>()
                : FindAnyObjectByType<PlayerBattery>();

            if (battery == null) return;

            // 부모 없이 씬에 둔다: 몬스터는 곧 비활성되고, 아이템은 방 안에 남아야 한다
            var pickup = Instantiate(pickupPrefab, e.transform.position, Quaternion.identity);
            pickup.Drop(amount, e.transform.position, battery);
        }
    }
}

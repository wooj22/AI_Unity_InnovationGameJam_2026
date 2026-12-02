using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    [RequireComponent(typeof(CombatEffects))]
    public sealed class MachineGun : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 3;
        [SerializeField, Min(0.01f)] private float shotInterval = 0.1f;
        [SerializeField, Min(0.1f)] private float groundRange = 18f;
        [SerializeField, Range(0.1f, 1f)] private float moveMultiplier = 0.8f;
        [SerializeField] private LayerMask targetLayers;
        [SerializeField, Min(0f)] private float barrelHeight = 0.58f;
        [SerializeField, Min(0f)] private float barrelLength = 0.52f;
        [SerializeField, Min(0f)] private float recoilDistance = 0.115f;
        [SerializeField, Min(0.01f)] private float recoilRecovery = 0.085f;
        [SerializeField] private WeaponMagazine magazine = new WeaponMagazine(50, 1.5f);

        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private CombatEffects effects;
        private ContactFilter2D filter;
        private float cooldown;
        private float recoil;
        private Vector2 recoilDirection;

        public float MoveMultiplier => moveMultiplier;
        public WeaponMagazine Magazine => magazine;
        public Sprite WeaponSprite => effects.WeaponSprite;
        public Vector2 AimOrigin => (Vector2)transform.position + Vector2.up * barrelHeight;

        private void Awake()
        {
            magazine.Reset();
            effects = GetComponent<CombatEffects>();
            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(targetLayers.value == 0 ? LayerMask.GetMask("Enemy", "Wall") : targetLayers.value);
        }

        public void Tick(float dt)
        {
            if (magazine.Tick(dt)) effects.PlayReload(completed: true);
            if (cooldown > 0f) cooldown -= dt;
            recoil = Mathf.MoveTowards(recoil, 0f, dt / recoilRecovery);
        }

        public void TryStartReload()
        {
            if (magazine.TryStartReload()) effects.PlayReload(completed: false);
        }

        public void TryFire(Vector2 groundAim)
        {
            if (cooldown > 0f || !magazine.TrySpendRound()) return;
            cooldown = Mathf.Max(0.01f, shotInterval + Mathf.Max(cooldown, -shotInterval * 0.5f));
            Vector2 origin = AimOrigin;
            Vector2 projected = Direction8.ToScreen(groundAim * groundRange);
            Vector2 direction = projected.normalized;
            Vector2 rayEnd = origin + projected;
            bool wallHit = false;

            int count = Physics2D.Raycast(origin, direction, filter, hits, projected.magnitude);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hits[i];
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target == null && hit.collider.gameObject.layer != LayerMask.NameToLayer("Wall")) continue;
                var enemy = hit.collider.GetComponentInParent<Enemy>();
                if (enemy != null && (enemy.IsDead || enemy.IsSpawning)) continue;
                rayEnd = hit.point;
                wallHit = target == null;
                target?.TakeDamage(new DamageInfo(damage, groundAim, 0f, AttackKind.Bullet));
                break;
            }

            float muzzleDistance = Mathf.Max(0f, barrelLength - recoilDistance);
            Vector2 muzzle = origin + direction * muzzleDistance;
            float shotLength = Vector2.Distance(origin, rayEnd);
            effects.Shot(muzzle, shotLength > muzzleDistance ? rayEnd : muzzle, direction,
                wallHit && shotLength > muzzleDistance);
            recoil = 1f;
            recoilDirection = direction;
            if (magazine.Rounds == 0) TryStartReload();
        }

        public void ShowWeapon(Vector2 groundAim, bool visible, bool behindActor)
        {
            Vector2 direction = Direction8.ToScreen(groundAim).normalized;
            effects.ShowWeapon(AimOrigin - recoilDirection * (recoil * recoilDistance), direction, visible, behindActor);
        }
    }
}

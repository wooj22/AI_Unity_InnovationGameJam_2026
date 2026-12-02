using System;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 플레이어 무기 슬롯 4칸(AR, 기관총, 샷건, 바주카). 1~4 키로 고른 무기 하나만 쏜다.
    /// 슬롯마다 탄창과 연사 쿨타임을 따로 가진다. 무기를 바꾸면 진행 중이던 장전은 취소된다.
    /// </summary>
    [RequireComponent(typeof(CombatEffects))]
    public sealed class PlayerArsenal : MonoBehaviour
    {
        [SerializeField] private LayerMask targetLayers;
        [SerializeField, Min(0f)] private float barrelHeight = 0.58f;
        [SerializeField, Min(0f)] private float barrelLength = 0.52f;
        [SerializeField, Min(0f)] private float recoilDistance = 0.115f;
        [SerializeField, Min(0.01f)] private float recoilRecovery = 0.085f;
        [Header("재장전 애니메이션 (총을 내려 탄창을 빼고, 앞발이 새 탄창을 끼워 치고, 총을 튕겨 올려 복귀)")]
        [SerializeField, Range(0f, 90f)] private float reloadTiltAngle = 70f;
        [SerializeField, Range(0f, 60f)] private float reloadSlapAngle = 32f;
        [SerializeField, Range(0f, 45f)] private float reloadCockAngle = 22f;
        [SerializeField, Min(0f)] private float reloadPullBack = 0.16f;
        [SerializeField, Min(0f)] private float reloadDrop = 0.12f;
        [Tooltip("총 피벗(손잡이)에서 탄창 구멍까지 총구 방향 거리")]
        [SerializeField, Min(0f)] private float magazineWellOffset = 0.14f;
        [Tooltip("앞발이 새 탄창을 들고 출발하는 거리 (탄창 구멍 아래쪽)")]
        [SerializeField, Min(0f)] private float pawReach = 0.38f;
        [SerializeField] private WeaponSpec[] slots = WeaponSpec.DefaultLoadout();

        private CombatEffects effects;
        private BulletSimulator bullets;
        private float[] cooldowns;
        private float recoil;
        private Vector2 recoilDirection;

        public int SlotCount => slots.Length;
        public int CurrentIndex { get; private set; }
        public WeaponSpec Current => slots[CurrentIndex];
        public WeaponSpec GetSlot(int index) => slots[index];
        public WeaponMagazine Magazine => Current.Magazine;
        private bool magazineEjected;
        public float MoveMultiplier => Current.MoveMultiplier;
        public Vector2 AimOrigin => (Vector2)transform.position + Vector2.up * barrelHeight;
        public Sprite WeaponSprite => effects.GetWeaponSprite(Current.Kind);

        /// <summary>선택한 슬롯이 바뀌었을 때 (HUD).</summary>
        public event Action WeaponChanged;

        private void Awake()
        {
            if (slots == null || slots.Length == 0) slots = WeaponSpec.DefaultLoadout();
            foreach (var slot in slots) slot.Magazine.Reset();
            cooldowns = new float[slots.Length];
            effects = GetComponent<CombatEffects>();
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(targetLayers.value == 0 ? LayerMask.GetMask("Enemy", "Wall") : targetLayers.value);
            bullets = new BulletSimulator(effects, filter, barrelHeight);
        }

        private void OnDisable() => bullets?.Clear();

        public void Tick(float dt)
        {
            if (Magazine.Tick(dt)) effects.PlayReload(completed: true);
            for (int i = 0; i < cooldowns.Length; i++)
                if (cooldowns[i] > 0f) cooldowns[i] -= dt;
            recoil = Mathf.MoveTowards(recoil, 0f, dt / recoilRecovery);
            bullets.Tick(dt);
        }

        public void TryStartReload()
        {
            if (Magazine.TryStartReload()) effects.PlayReload(completed: false);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= slots.Length || index == CurrentIndex) return;
            Magazine.CancelReload();
            CurrentIndex = index;
            WeaponChanged?.Invoke();
        }

        /// <summary>방 입장 시 남은 탄수와 고른 슬롯을 되살린다. rounds가 null이면 모두 가득.</summary>
        public void Restore(int[] rounds, int selected)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].Magazine.Reset(rounds != null && i < rounds.Length ? rounds[i] : (int?)null);
            CurrentIndex = Mathf.Clamp(selected, 0, slots.Length - 1);
            WeaponChanged?.Invoke();
        }

        public int[] SaveRounds()
        {
            var rounds = new int[slots.Length];
            for (int i = 0; i < slots.Length; i++) rounds[i] = slots[i].Magazine.Rounds;
            return rounds;
        }

        public void TryFire(Vector2 groundAim)
        {
            var spec = Current;
            ref float cooldown = ref cooldowns[CurrentIndex];
            if (cooldown > 0f || !spec.Magazine.TrySpendRound()) return;
            cooldown = Mathf.Max(0.01f, spec.ShotInterval + Mathf.Max(cooldown, -spec.ShotInterval * 0.5f));

            Vector2 origin = AimOrigin;
            Vector2 direction = Direction8.ToScreen(groundAim).normalized;
            float muzzleDistance = Mathf.Max(0f, barrelLength - recoilDistance);
            int pellets = spec.Pellets;
            float step = pellets > 1 ? spec.SpreadAngle / pellets : 0f;
            for (int i = 0; i < pellets; i++)
            {
                float angle = pellets > 1 ? -spec.SpreadAngle * 0.5f + step * (i + 0.5f) : 0f;
                angle += UnityEngine.Random.Range(-0.5f, 0.5f) * step * spec.SpreadJitter;
                Vector2 pelletAim = Quaternion.Euler(0f, 0f, angle) * groundAim;
                bullets.Launch(spec, origin, pelletAim, muzzleDistance);
            }

            effects.Shot(origin + direction * muzzleDistance, direction, spec.Kick);
            recoil = 1f;
            recoilDirection = direction;
            if (spec.Magazine.Rounds == 0) TryStartReload();
        }

        public void ShowWeapon(Vector2 groundAim, bool visible, bool behindActor)
        {
            Vector2 direction = Direction8.ToScreen(groundAim).normalized;
            bool flip = direction.x < 0f;
            float kick = recoil * recoilDistance * Mathf.Min(Current.Kick, 2f);
            Vector2 point = AimOrigin - recoilDirection * kick;
            bool reloading = Magazine.IsReloading;
            if (!reloading) magazineEjected = false;
            if (reloading)
            {
                float p = Magazine.ReloadProgress;
                // 0~15% 총을 몸쪽으로 당겨 아래로 기울임, 15~45% 흔들며 탄창을 빼서 떨어뜨림,
                // 40~62% 앞발이 새 탄창을 들고 올라옴, 62~74% 탄창을 쳐 넣어 총이 튐,
                // 80~100% 총을 위로 튕겨 올렸다가 조준으로 복귀.
                float tilt = Mathf.SmoothStep(0f, 1f, p / 0.15f) * Mathf.SmoothStep(0f, 1f, (0.85f - p) / 0.1f);
                float shake = p > 0.15f && p < 0.45f ? Mathf.Sin((p - 0.15f) / 0.3f * Mathf.PI * 6f) * 7f : 0f;
                float slap = Bump(p, 0.62f, 0.74f);
                float cock = Bump(p, 0.82f, 1f);
                float angle = reloadTiltAngle * tilt + shake - reloadSlapAngle * slap - reloadCockAngle * cock;
                angle *= flip ? 1f : -1f;
                point -= direction * (reloadPullBack * tilt);
                direction = Quaternion.Euler(0f, 0f, angle) * direction;
            }
            effects.ShowWeapon(point, direction, visible, behindActor, Current.Kind, flip);
        }
    }
}
                point += Vector2.down * (reloadDrop * tilt) + Vector2.up * (0.06f * slap);

                // 총 기준 아래쪽 (flipY면 반대쪽 법선).
                Vector2 down = flip ? new Vector2(-direction.y, direction.x) : new Vector2(direction.y, -direction.x);
                Vector2 well = point + direction * magazineWellOffset;
                if (p >= 0.2f && !magazineEjected)
                {
                    magazineEjected = true;
                    if (visible) effects.EjectMagazine(well, down, down * 2.2f - direction * 0.6f);
                }
                // 앞발: 40~62% 아래에서 탄창 구멍으로, 62~74% 쳐 넣기, 74~86% 다시 내려감.
                float reach = p < 0.62f ? Mathf.SmoothStep(0f, 1f, (p - 0.4f) / 0.22f)
                    : p < 0.74f ? 1f : Mathf.SmoothStep(1f, 0f, (p - 0.74f) / 0.12f);
                bool pawVisible = visible && p > 0.38f && p < 0.86f;
                Vector2 paw = well + down * (Mathf.Lerp(pawReach, 0.04f, reach) - 0.05f * slap);
                effects.ShowReloadPaw(pawVisible, paw, direction, carryingMagazine: p < 0.66f, behindActor, flip);
            else effects.ShowReloadPaw(false, point, direction, false, behindActor, flip);

        /// <summary>start~end 구간에서 0→1→0으로 한 번 솟는 값.</summary>
        private static float Bump(float p, float start, float end) =>
            p > start && p < end ? Mathf.Sin((p - start) / (end - start) * Mathf.PI) : 0f;

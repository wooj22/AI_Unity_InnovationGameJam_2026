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
            float kick = recoil * recoilDistance * Mathf.Min(Current.Kick, 2f);
            effects.ShowWeapon(AimOrigin - recoilDirection * kick, direction, visible, behindActor, Current.Kind);
        }
    }
}

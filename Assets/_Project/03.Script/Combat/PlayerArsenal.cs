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
        [Tooltip("샷건 발사 후 펌프 효과음까지의 지연(초)")]
        [SerializeField, Min(0f)] private float shotgunPumpDelay = 0.32f;
        [Header("증강 카드 (스테이지 클리어 보상)")]
        [Tooltip("탄창 늘리기 1회당 모든 무기 기본 탄창에 더하는 비율 (최소 +1발)")]
        [SerializeField, Range(0.05f, 2f)] private float magazineBonusPerPick = 0.3f;
        [Tooltip("재장전 시간 줄이기 1회당 곱하는 배율 (0.8 = 20% 단축)")]
        [SerializeField, Range(0.1f, 0.99f)] private float reloadScalePerPick = 0.8f;
        [SerializeField, Min(1)] private int damageBonusPerPick = 1;
        [SerializeField, Range(0.1f, 0.99f)] private float shotIntervalScalePerPick = 0.85f;
        [SerializeField, Min(0.01f)] private float rangeBonusPerPick = 0.25f;

        private bool[] owned;
        private CombatEffects effects;
        private BulletSimulator bullets;
        private float[] cooldowns;
        private float recoil;
        private Vector2 recoilDirection;
        private bool magazineEjected;
        private bool magazineSeated;
        private int rifleTracerCount;

        public int SlotCount => slots.Length;
        public int CurrentIndex { get; private set; }
        public WeaponSpec Current => slots[CurrentIndex];
        public WeaponSpec GetSlot(int index) => slots[index];
        public WeaponMagazine Magazine => Current.Magazine;
        public float MoveMultiplier => Current.MoveMultiplier;
        public Vector2 AimOrigin => (Vector2)transform.position + Vector2.up * barrelHeight;
        public Sprite WeaponSprite => effects.GetWeaponSprite(Current.Kind);
        public Sprite GetSlotSprite(int index) => effects.GetWeaponSprite(slots[index].Kind);
        /// <summary>실제로 소지한 무기 (증강·저장 기준. 치트 모드와 무관).</summary>
        public bool IsOwned(int index) => owned != null && index >= 0 && index < owned.Length && owned[index];
        /// <summary>지금 고를 수 있는 무기: 소지했거나 치트 모드.</summary>
        public bool CanUse(int index) => IsOwned(index) || (CheatMode.Enabled && index >= 0 && index < slots.Length);
        public int MagazineUpgrades { get; private set; }
        public int ReloadUpgrades { get; private set; }
        public float MagazineBonusPerPick => magazineBonusPerPick;
        public float ReloadScalePerPick => reloadScalePerPick;
        public int DamageBonusPerPick => damageBonusPerPick;
        public float ShotIntervalScalePerPick => shotIntervalScalePerPick;
        public float RangeBonusPerPick => rangeBonusPerPick;

        public int DamageAt(int index) => slots[index].Damage + damageBonusPerPick * GameSession.DamageUpgrades;

        /// <summary>탄창 늘리기를 level번 받았을 때 그 슬롯의 탄창 크기.</summary>
        public int CapacityAt(int index, int level)
        {
            int baseCapacity = slots[index].Magazine.BaseCapacity;
            return baseCapacity + Mathf.Max(level, Mathf.RoundToInt(baseCapacity * magazineBonusPerPick * level));
        }

        /// <summary>재장전 시간 줄이기를 level번 받았을 때 그 슬롯의 장전 시간.</summary>
        public float ReloadAt(int index, int level) =>
            slots[index].Magazine.BaseReloadDuration * Mathf.Pow(reloadScalePerPick, level);

        /// <summary>선택한 슬롯이 바뀌었을 때 (HUD).</summary>
        public event Action WeaponChanged;

        /// <summary>한 번 쐈을 때 (무기, 화면 좌표 사격 방향). 플레이어 반동용.</summary>
        public event Action<WeaponSpec, Vector2> Fired;

        /// <summary>탄이 피해를 줬을 때. 처치였다면 true.</summary>
        public event Action<bool> ShotHit;

        private void Awake()
        {
            if (slots == null || slots.Length == 0) slots = WeaponSpec.DefaultLoadout();
            foreach (var slot in slots) slot.Magazine.Reset();
            owned = new bool[slots.Length];
            owned[0] = true; // 처음에는 AR 한 자루만
            cooldowns = new float[slots.Length];
            effects = GetComponent<CombatEffects>();
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(targetLayers.value == 0 ? LayerMask.GetMask("Enemy", "Wall") : targetLayers.value);
            bullets = new BulletSimulator(effects, filter, barrelHeight, killed => ShotHit?.Invoke(killed));
        }

        private void OnEnable() => CheatMode.Changed += OnCheatChanged;

        private void OnDisable()
        {
            CheatMode.Changed -= OnCheatChanged;
            ClearProjectiles();
        }

        internal void ClearProjectiles() => bullets?.Clear();

        /// <summary>치트를 끄면 소지하지 않은 무기를 들고 있던 경우 AR로 돌아간다.</summary>
        private void OnCheatChanged()
        {
            if (!CanUse(CurrentIndex))
            {
                Magazine.CancelReload();
                CurrentIndex = 0;
            }
            WeaponChanged?.Invoke();
        }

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
            if (!Magazine.TryStartReload()) return;
            magazineEjected = magazineSeated = false;
            effects.PlayReload(completed: false);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= slots.Length || index == CurrentIndex || !CanUse(index)) return;
            Magazine.CancelReload();
            CurrentIndex = index;
            GameAudio.Play(Sfx.WeaponSwitch);
            WeaponChanged?.Invoke();
        }

        /// <summary>마우스 휠: step 방향(+1 높은 번호, -1 낮은 번호)으로 다음 쓸 수 있는 무기. 끝에서 반대쪽 끝으로 돈다.</summary>
        public void SelectNext(int step)
        {
            if (step == 0) return;
            int dir = step > 0 ? 1 : -1;
            for (int i = 1; i < slots.Length; i++)
            {
                int index = ((CurrentIndex + dir * i) % slots.Length + slots.Length) % slots.Length;
                if (!CanUse(index)) continue;
                Select(index);
                return;
            }
        }

        /// <summary>
        /// 방 입장 시 소지 무기·증강·남은 탄수·고른 슬롯을 되살린다.
        /// rounds가 null이면 모두 가득, ownedSlots가 null이면 AR만 소지.
        /// </summary>
        public void Restore(int[] rounds, int selected, bool[] ownedSlots, int magazineUpgrades, int reloadUpgrades)
        {
            for (int i = 0; i < slots.Length; i++)
                owned[i] = i == 0 || (ownedSlots != null && i < ownedSlots.Length && ownedSlots[i]);
            MagazineUpgrades = Mathf.Max(0, magazineUpgrades);
            ReloadUpgrades = Mathf.Max(0, reloadUpgrades);
            ApplyUpgrades();
            for (int i = 0; i < slots.Length; i++)
                slots[i].Magazine.Reset(rounds != null && i < rounds.Length ? rounds[i] : (int?)null);
            CurrentIndex = Mathf.Clamp(selected, 0, slots.Length - 1);
            if (!CanUse(CurrentIndex)) CurrentIndex = 0;
            WeaponChanged?.Invoke();
        }

        public bool[] SaveOwned() => (bool[])owned.Clone();

        /// <summary>증강: 새 무기를 가득 찬 탄창으로 얻는다.</summary>
        public void Grant(int index)
        {
            if (index < 0 || index >= slots.Length || owned[index]) return;
            owned[index] = true;
            slots[index].Magazine.Reset();
            WeaponChanged?.Invoke();
        }

        /// <summary>증강: 모든 무기 탄창 늘리기. 늘어난 만큼 탄도 채운다.</summary>
        public void UpgradeMagazine()
        {
            MagazineUpgrades++;
            ApplyUpgrades();
            WeaponChanged?.Invoke();
        }

        /// <summary>증강: 모든 무기 재장전 시간 줄이기.</summary>
        public void UpgradeReload()
        {
            ReloadUpgrades++;
            ApplyUpgrades();
            WeaponChanged?.Invoke();
        }

        private void ApplyUpgrades()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var magazine = slots[i].Magazine;
                magazine.SetUpgrades(CapacityAt(i, MagazineUpgrades) - magazine.BaseCapacity,
                    Mathf.Pow(reloadScalePerPick, ReloadUpgrades));
            }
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
            float interval = spec.ShotInterval * Mathf.Pow(shotIntervalScalePerPick, GameSession.FireRateUpgrades);
            cooldown = Mathf.Max(0.01f, interval + Mathf.Max(cooldown, -interval * 0.5f));
            int damage = DamageAt(CurrentIndex);
            float range = spec.GroundRange * (1f + rangeBonusPerPick * GameSession.RangeUpgrades);

            Vector2 origin = AimOrigin;
            Vector2 direction = Direction8.ToScreen(groundAim).normalized;
            float muzzleDistance = Mathf.Max(0f, barrelLength - recoilDistance);
            int pellets = spec.Pellets;
            float step = pellets > 1 ? spec.SpreadAngle / pellets : 0f;
            bool tracer = spec.Kind == WeaponKind.AssaultRifle && ++rifleTracerCount % 4 == 0;
            var volley = spec.Kind == WeaponKind.Shotgun || (spec.Explodes && pellets > 1)
                ? new BulletSimulator.Volley(pellets, spec.Kind == WeaponKind.Shotgun)
                : null;
            for (int i = 0; i < pellets; i++)
            {
                float angle = pellets > 1 ? -spec.SpreadAngle * 0.5f + step * (i + 0.5f) : 0f;
                angle += UnityEngine.Random.Range(-0.5f, 0.5f) * step * spec.SpreadJitter;
                Vector2 pelletAim = Quaternion.Euler(0f, 0f, angle) * groundAim;
                float speedScale = 1f + UnityEngine.Random.Range(-1f, 1f) * spec.PelletSpeedJitter;
                float sizeScale = 1f + UnityEngine.Random.Range(-1f, 1f) * spec.PelletSizeJitter;
                bullets.Launch(spec, damage, range, origin, pelletAim, muzzleDistance, speedScale, sizeScale, tracer, volley);
            }

            float flashDistance = spec.Kind is WeaponKind.Shotgun or WeaponKind.Bazooka
                ? effects.GetWeaponSprite(spec.Kind).bounds.max.x : muzzleDistance;
            effects.Shot(origin + direction * flashDistance, direction, spec);
            recoil = 1f;
            recoilDirection = direction;
            Fired?.Invoke(spec, direction);
            if (spec.Magazine.Rounds == 0) TryStartReload();
            else if (spec.Kind == WeaponKind.Shotgun) StartCoroutine(PumpAfterShot(spec));
        }

        private System.Collections.IEnumerator PumpAfterShot(WeaponSpec spec)
        {
            yield return new WaitForSeconds(shotgunPumpDelay);
            if (Current == spec && !spec.Magazine.IsReloading && spec.Magazine.Rounds > 0) GameAudio.Play(Sfx.ShotgunPump);
        }

        public void ShowWeapon(Vector2 groundAim, bool visible, bool behindActor, bool hasSupportArm = true)
        {
            Vector2 direction = Direction8.ToScreen(groundAim).normalized;
            bool flip = direction.x < 0f;
            float kick = recoil * recoilDistance * Mathf.Min(Current.Kick, 2.5f);
            Vector2 point = AimOrigin - recoilDirection * kick;
            bool reloading = Magazine.IsReloading;
            if (!reloading) magazineEjected = magazineSeated = false;
            if (recoil > 0f && Current.Kind is WeaponKind.Shotgun or WeaponKind.Bazooka)
            {
                float lift = Current.Kind == WeaponKind.Bazooka ? 12f : 8f;
                direction = Quaternion.Euler(0f, 0f, (flip ? -1f : 1f) * lift * recoil) * direction;
            }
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
                point += Vector2.down * (reloadDrop * tilt) + Vector2.up * (0.06f * slap);
                direction = Quaternion.Euler(0f, 0f, angle) * direction;

                // 총 기준 아래쪽 (flipY면 반대쪽 법선).
                Vector2 down = flip ? new Vector2(-direction.y, direction.x) : new Vector2(direction.y, -direction.x);
                Vector2 well = point + direction * magazineWellOffset;
                if (p >= 0.2f && !magazineEjected)
                {
                    magazineEjected = true;
                    if (visible) effects.EjectMagazine(well, down, down * 2.2f - direction * 0.6f);
                }
                if (p >= 0.65f && !magazineSeated)
                {
                    magazineSeated = true;
                    GameAudio.Play(Sfx.ReloadInsert);
                    if (visible) effects.MagazineSeated(well);
                }
                // 앞발: 40~62% 아래에서 탄창 구멍으로, 62~74% 쳐 넣기, 74~86% 다시 내려감.
                float reach = p < 0.62f ? Mathf.SmoothStep(0f, 1f, (p - 0.4f) / 0.22f)
                    : p < 0.74f ? 1f : Mathf.SmoothStep(1f, 0f, (p - 0.74f) / 0.12f);
                bool pawVisible = visible && hasSupportArm && p > 0.38f && p < 0.86f;
                Vector2 paw = well + down * (Mathf.Lerp(pawReach, 0.04f, reach) - 0.05f * slap);
                effects.ShowReloadPaw(pawVisible, paw, direction, carryingMagazine: p < 0.66f, behindActor, flip);
            }
            else effects.ShowReloadPaw(false, point, direction, false, behindActor, flip);
            effects.ShowWeapon(point, direction, visible, behindActor, Current.Kind, flip);
        }

        /// <summary>start~end 구간에서 0→1→0으로 한 번 솟는 값.</summary>
        private static float Bump(float p, float start, float end) =>
            p > start && p < end ? Mathf.Sin((p - start) / (end - start) * Mathf.PI) : 0f;
    }
}

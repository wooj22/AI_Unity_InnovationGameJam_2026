using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightmareTeddy.Effects
{
    public sealed class CombatEffects : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float stainDuration = 8f;
        [SerializeField, Min(0.1f)] private float stainFade = 1f;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.45f;
        [SerializeField, Min(1)] private int deathBurstMultiplier = 3;
        [SerializeField] private AudioClip boxPopClip;

        [Header("Camera shake")]
        [SerializeField, Min(0f)] private float shotShakeDistance = 0.035f;
        [SerializeField, Min(0.01f)] private float shotShakeDuration = 0.06f;
        [SerializeField, Min(0f)] private float shotgunShakeMultiplier = 1.65f;
        [SerializeField, Min(0.01f)] private float shotgunShakeDuration = 0.2f;
        [SerializeField, Min(0f)] private float hitShakeDistance = 0.08f;
        [SerializeField, Min(0.01f)] private float hitShakeDuration = 0.09f;
        [SerializeField, Min(0f)] private float killShakeDistance = 0.18f;
        [SerializeField, Min(0.01f)] private float killShakeDuration = 0.17f;

        [Header("Player hit (피격 비네트, 피 분출, 깜빡임 중 혈흔 자국)")]
        [SerializeField, Range(0f, 1f)] private float hitVignetteIntensity = 0.5f;
        [SerializeField, Min(0.05f)] private float hitVignetteDuration = 0.55f;
        [SerializeField, Range(0f, 1f)] private float deathVignetteIntensity = 0.65f;
        [SerializeField, Min(0.05f)] private float deathVignetteDuration = 1.2f;
        [SerializeField, Min(0)] private int playerHitBlood = 22;
        [Tooltip("피가 맞은 방향으로 날아가는 기본 속도 (화면 유닛/초)")]
        [SerializeField, Min(0f)] private float playerHitSpeed = 6f;
        [Tooltip("분출 원뿔 반각 (도)")]
        [SerializeField, Range(0f, 90f)] private float playerHitSpread = 35f;
        [Tooltip("피격 깜빡임 동안 이 거리(화면 유닛)를 움직일 때마다 바닥에 혈흔을 하나 남긴다")]
        [SerializeField, Min(0.05f)] private float bloodTrailSpacing = 0.3f;
        [SerializeField, Min(0.05f)] private float bloodTrailDuration = 1.5f;
        [SerializeField, Min(0.05f)] private float bloodTrailFade = 0.5f;

        [Header("Boss hit blood")]
        [SerializeField, Min(1)] private int bossHitBlood = 14;
        [SerializeField, Min(1)] private int bossExitBloodMultiplier = 3;
        [SerializeField, Min(0.01f)] private float bossHitBloodSize = 0.16f;
        [SerializeField, Min(0.05f)] private float bossHitBloodLifetime = 0.32f;
        [SerializeField, Min(0.05f)] private float bossBloodStainInterval = 0.35f;

        [Header("Heavy muzzle smoke")]
        [SerializeField, Min(0.05f)] private float heavyMuzzleSmokeLifetime = 0.55f;
        [SerializeField, Min(0f)] private float heavyMuzzleSmokeGrow = 2.2f;

        [Header("Recoil scuffs")]
        [SerializeField, Min(0f)] private float recoilScuffMinSpeed = 1.5f;
        [SerializeField, Min(0.05f)] private float recoilScuffLifetime = 0.42f;
        [SerializeField, Min(0.01f)] private float recoilScuffHalfStance = 0.16f;
        [SerializeField, Min(0.01f)] private float recoilScuffWidth = 0.15f;
        [SerializeField] private Color recoilScuffColor = new Color32(164, 139, 133, 212);

        [Header("Explosion and rail effects")]
        [SerializeField] private Color groundDustColor = new Color32(196, 180, 160, 150);
        [SerializeField, Min(0.05f)] private float blastRingDuration = 0.36f;
        [SerializeField, Min(0.05f)] private float blastSmokeDuration = 0.9f;
        [SerializeField, Min(0.02f)] private float railTrackHalfWidth = 0.29f;
        [SerializeField, Min(0.05f)] private float railTrackDuration = 1.45f;
        [SerializeField, Min(0.1f)] private float bloodyTrackCarryDistance = 1.5f;
        [Header("Gore extras (벽 혈흔, 오버킬)")]
        [SerializeField, Min(0f), Tooltip("초과 피해 ≥ 최대 체력 × 이 값이면 오버킬")] private float overkillRatio = 0.3f;
        [SerializeField, Min(0f), Tooltip("이 거리(유닛) 안에서 샷건으로 처치하면 오버킬")] private float pointBlankDistance = 1.8f;
        [SerializeField, Min(1f)] private float overkillBloodMultiplier = 2.2f;
        [SerializeField, Min(0f)] private float wallSplatterReach = 2.4f;
        [SerializeField, Min(0.1f)] private float wallSplatterLifetime = 12f;
        [Header("Blood splash (피 웅덩이를 밟으면 발밑에서 피가 튄다)")]
        [SerializeField, Min(0.05f), Tooltip("바닥 이동 거리마다 한 번 검사")] private float bloodSplashSpacing = 0.4f;
        [SerializeField, Min(0)] private int bloodSplashDrops = 7;
        [SerializeField, Min(0.1f), Tooltip("이 속도(유닛/초)에서 기본 세기, 빠를수록 크게 튄다")] private float bloodSplashReferenceSpeed = 5.5f;

        [Header("Player footprints")]
        [SerializeField, Min(0.05f)] private float footprintSpacing = 0.47f;
        [SerializeField, Min(0.05f)] private float footprintLifetime = 0.47f;
        [SerializeField] private Color footprintColor = new Color32(154, 131, 130, 152);
        [SerializeField] private Color bloodyFootprintColor = new Color32(207, 30, 29, 228);

        private static readonly Color32 BloodDark = new Color32(89, 7, 8, 255);
        private static readonly Color32 BloodRed = new Color32(185, 12, 13, 255);
        private static readonly Color32 BloodBright = new Color32(245, 37, 33, 255);
        private static readonly Color32 Flash = new Color32(255, 206, 93, 255);

        private struct Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Lifetime;
            public float Fade;
            public float Age;
            public float Grow;   // 초당 크기 증가율 (먼지)
            public float ExpandTo;
            public Vector3 InitialScale;
            public float FloorY, Spin;
            public bool Bounced;
            public Color Color;
            public GoreVisual Gore;
            public Vector4 Wound;
            public float GoreStyle;
            public bool Finale;
            public bool Unscaled;
        }

        private readonly List<Particle> active = new List<Particle>(240);
        private readonly Stack<SpriteRenderer> available = new Stack<SpriteRenderer>();
        private Transform effectRoot;
        private SpriteRenderer weapon, reloadPaw, reloadMagazine;
        private Sprite pixel, splatter, muzzle, bulletSprite, blastSprite, ringSprite, trackSprite, magazineSprite, pawSprite, dustSprite;
        private Sprite bloodDrop;
        private Sprite woodChip, springChip, clothChip, stuffing, button;
        private Sprite casingSprite, muzzleGlow, footprintSprite, recoilScuffSprite;
        private Material defaultParticleMaterial, rippleMaterial, goreMaterial;
        private MaterialPropertyBlock goreProperties;
        private Vector2 railBlood;
        private Vector2 previousFootprintPoint;
        private bool tracingFootprints, rightFoot;
        private float distanceToFootprint;
        private Vector2 footprintBlood;
        private Vector2 previousSplashPoint;
        private float distanceToSplash;
        private bool splashing;
        private double finaleUntil;
        private float barrelHeat, nextCasing;
        private float nextBossBloodStain;
        private Vector2 lastMuzzle, lastShotDirection;
        private float lastAutomaticShot = float.NegativeInfinity;
        private bool automaticSmokePending;
        private Vector2 previousRecoilPoint, previousRecoilVelocity;
        private NightmareTeddy.Player.PlayerHealth playerHealth;
        private Vector2 lastTrailPoint;
        private bool trailing;
        private bool lowHealthVignette;
        private Sprite[] weaponSprites;
        private readonly Stack<SpriteRenderer> bulletPool = new Stack<SpriteRenderer>();
        private AudioSource audioSource;
        private AudioClip fireClip, reloadStartClip, reloadCompleteClip, deathClip, blastClip;
        private AudioClip soldierStepClip, boxLandClip, dollLandClip;
        private HitCameraShake cameraShake;

        /// <summary>무기별 총 그림 (HUD 탄창 아이콘).</summary>
        public Sprite GetWeaponSprite(WeaponKind kind) =>
            weaponSprites[Mathf.Clamp((int)kind, 0, weaponSprites.Length - 1)];

        private void Awake()
        {
            var root = new GameObject("Gun and blood effects");
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            effectRoot = root.transform;
            audioSource = root.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            pixel = MakeSprite(1, 1, (_, _) => Color.white, 1f, new Vector2(0.5f, 0.5f));
            splatter = MakeSprite(24, 16, StainPixel, 32f, new Vector2(0.5f, 0.5f));
            bloodDrop = MakeSprite(14, 10, BloodDropPixel, 14f, new Vector2(0.5f, 0.5f));
            muzzle = MakeSprite(19, 15, FlashPixel, 32f, new Vector2(0.2f, 0.5f));
            bulletSprite = MakeSprite(8, 8, BulletPixel, 8f, new Vector2(0.5f, 0.5f));
            blastSprite = MakeSprite(32, 32, BlastPixel, 16f, new Vector2(0.5f, 0.5f));
            ringSprite = MakeSprite(64, 64, RingPixel, 64f, new Vector2(0.5f, 0.5f));
            trackSprite = MakeSprite(12, 5, TrackPixel, 12f, new Vector2(0.5f, 0.5f));
            woodChip = MakeSprite(6, 3, WoodPixel, 6f, new Vector2(0.5f, 0.5f));
            springChip = MakeSprite(7, 5, SpringPixel, 7f, new Vector2(0.5f, 0.5f));
            clothChip = MakeSprite(6, 5, ClothPixel, 6f, new Vector2(0.5f, 0.5f));
            stuffing = MakeSprite(10, 8, DustPixel, 10f, new Vector2(0.5f, 0.5f));
            button = MakeSprite(7, 7, ButtonPixel, 7f, new Vector2(0.5f, 0.5f));
            casingSprite = MakeSprite(5, 3, CasingPixel, 32f, new Vector2(0.5f, 0.5f));
            muzzleGlow = MakeSprite(32, 32, GlowPixel, 32f, new Vector2(0.5f, 0.5f));
            footprintSprite = MakeSprite(12, 9, FootprintPixel, 12f, new Vector2(0.5f, 0.5f));
            recoilScuffSprite = MakeSprite(12, 7, RecoilScuffPixel, 12f, new Vector2(0.5f, 0.5f));
            dustSprite = MakeSprite(10, 8, DustPixel, 32f, new Vector2(0.5f, 0.5f));
            weapon = NewRenderer("Player weapon");
            defaultParticleMaterial = weapon.sharedMaterial;
            rippleMaterial = Resources.Load<Material>("CombatGroundRipple");
            goreMaterial = Resources.Load<Material>("CombatGore");
            goreProperties = new MaterialPropertyBlock();
            weaponSprites = new[]
            {
                MakeSprite(23, 10, RiflePixel, 32f, new Vector2(0.25f, 0.55f)),
                MakeSprite(27, 11, MachineGunPixel, 32f, new Vector2(0.22f, 0.55f)),
                MakeSprite(20, 10, ShotgunPixel, 32f, new Vector2(0.28f, 0.55f)),
                MakeSprite(28, 12, BazookaPixel, 32f, new Vector2(0.35f, 0.5f)),
            };
            weapon.sprite = weaponSprites[0];
            weapon.sortingLayerName = "Actors";
            weapon.enabled = false;
            magazineSprite = MakeSprite(5, 8, MagazinePixel, 32f, new Vector2(0.5f, 0.85f));
            pawSprite = MakeSprite(7, 7, PawPixel, 32f, new Vector2(0.5f, 0.5f));
            playerHealth = GetComponent<NightmareTeddy.Player.PlayerHealth>();
            reloadMagazine = NewRenderer("Reload magazine");
            reloadMagazine.sprite = magazineSprite;
            reloadMagazine.sortingLayerName = "Actors";
            reloadMagazine.enabled = false;
            reloadPaw = NewRenderer("Reload paw");
            reloadPaw.sprite = pawSprite;
            reloadPaw.sortingLayerName = "Actors";
            reloadPaw.enabled = false;
            var actor = GetComponent<NightmareTeddy.Player.PlayerVisual>()?.Renderer;
            if (actor != null)
            {
                // Keep the held weapon and hands in the player's feet-sorted group. Projectiles stay in the world.
                weapon.transform.SetParent(actor.transform, false);
                reloadMagazine.transform.SetParent(actor.transform, false);
                reloadPaw.transform.SetParent(actor.transform, false);
            }
            fireClip = MakeSound("Gunshot", 0.12f, 81, 112f, 34f);
            reloadStartClip = MakeReloadSound("Reload start", 53, 0.18f, 310f, 36f, 0.45f);
            reloadCompleteClip = MakeReloadSound("Reload complete", 83, 0.10f, 940f, 65f, 0.76f);
            deathClip = MakeSound("Death impact", 0.2f, 42, 58f, 20f);
            blastClip = MakeSound("Explosion", 0.45f, 17, 46f, 9f);
            soldierStepClip = MakeReloadSound("Clockwork step", 39, 0.1f, 510f, 52f, 0.55f);
            boxLandClip = MakeSound("Box landing", 0.13f, 37, 82f, 36f);
            dollLandClip = MakeReloadSound("Porcelain step", 31, 0.09f, 1120f, 64f, 0.83f);
        }

        public void PlayReload(bool completed)
        {
            if (GameAudio.Play(completed ? Sfx.ReloadComplete : Sfx.ReloadStart)) return;
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(completed ? reloadCompleteClip : reloadStartClip, soundVolume);
        }

        internal void EnemyEntranceImpact(Vector2 foot, EnemyData.ImpactMaterial material)
        {
            var clip = material switch
            {
                EnemyData.ImpactMaterial.Wood => soldierStepClip,
                EnemyData.ImpactMaterial.Spring => boxLandClip,
                _ => dollLandClip
            };
            var sfx = material switch
            {
                EnemyData.ImpactMaterial.Wood => Sfx.SoldierSpawn,
                EnemyData.ImpactMaterial.Spring => Sfx.BoxLand,
                _ => Sfx.DollSpawn
            };
            if (!GameAudio.Play(sfx)) audioSource.PlayOneShot(clip, soundVolume * 0.34f);
            if (material == EnemyData.ImpactMaterial.Cloth) return;

            float spread = material == EnemyData.ImpactMaterial.Spring ? 1.15f : 0.6f;
            for (int side = -1; side <= 1; side++)
            {
                Vector2 velocity = new Vector2(side * spread, 0.3f + (1 - Mathf.Abs(side)) * 0.25f);
                Emit(dustSprite, foot + Vector2.right * (side * 0.12f), velocity, Vector2.one * 0.72f,
                    0f, groundDustColor, 0.26f, 0.2f, "Effects", expandTo: 1.45f);
            }
        }

        internal void PlayBoxOpening()
        {
            if (GameAudio.Play(Sfx.BoxOpen)) return;
            if (boxPopClip != null) audioSource.PlayOneShot(boxPopClip, soundVolume * 0.38f);
        }

        /// <summary>flip은 조준 방향 기준으로 정한다 (재장전으로 총이 돌아가도 뒤집히지 않게).</summary>
        public void ShowWeapon(Vector2 point, Vector2 direction, bool visible, bool behindActor, WeaponKind kind, bool flip)
        {
            weapon.enabled = visible;
            if (!visible) return;
            weapon.sprite = weaponSprites[Mathf.Clamp((int)kind, 0, weaponSprites.Length - 1)];
            weapon.transform.SetPositionAndRotation(point, Rotation(direction));
            weapon.flipY = flip;
            weapon.sortingOrder = behindActor ? -2 : 1;
            weapon.color = kind == WeaponKind.MachineGun
                ? Color.Lerp(Color.white, new Color(1f, 0.52f, 0.42f), barrelHeat * 0.65f)
                : Color.white;
        }

        /// <summary>재장전 중 새 탄창을 들고 올라와 총에 쳐 넣는 앞발. point는 탄창 구멍 아래 앞발 위치.</summary>
        public void ShowReloadPaw(bool visible, Vector2 point, Vector2 gunDirection, bool carryingMagazine,
            bool behindActor, bool flip)
        {
            reloadPaw.enabled = visible;
            reloadMagazine.enabled = visible && carryingMagazine;
            if (!visible) return;
            var rotation = Rotation(gunDirection);
            reloadPaw.transform.SetPositionAndRotation(point, rotation);
            reloadPaw.sortingOrder = behindActor ? -1 : 2;
            // 탄창은 앞발 바로 위(총 쪽)에 붙어 따라간다.
            Vector2 up = flip ? new Vector2(gunDirection.y, -gunDirection.x) : new Vector2(-gunDirection.y, gunDirection.x);
            reloadMagazine.transform.SetPositionAndRotation(point + up * 0.2f,
                Quaternion.Euler(0f, 0f, Rotation(up).eulerAngles.z - 90f));
            reloadMagazine.sortingOrder = behindActor ? -2 : 1;
        }

        /// <summary>재장전 시작 때 빈 탄창이 총에서 빠져 떨어진다.</summary>
        public void EjectMagazine(Vector2 point, Vector2 gunDown, Vector2 velocity)
        {
            float angle = Rotation(gunDown).eulerAngles.z + 90f + Random.Range(-25f, 25f);
            GameAudio.Play(Sfx.Casing);
            Emit(magazineSprite, point, velocity, Vector2.one, angle, Color.white, 0.85f, 0.25f, "Effects",
                floorY: transform.position.y - 0.07f, lift: 0.35f, spin: 360f);
        }

        internal void MagazineSeated(Vector2 well)
        {
            Emit(muzzleGlow, well, Vector2.zero, Vector2.one * 0.28f, 0f, Color.white, 0.13f, 0.12f, "Effects");
            for (int i = -1; i <= 1; i++)
                Emit(pixel, well, new Vector2(i * 1.1f, 1.25f), new Vector2(0.044f, 0.083f), -i * 30f,
                    Flash, 0.12f, 0.11f, "Effects");
        }

        /// <summary>총구 섬광, 반동 화면 흔들림, 총성. kick은 무기별 세기 배율.</summary>
        public void Shot(Vector2 muzzlePoint, Vector2 direction, WeaponSpec spec)
        {
            float kick = spec.Kick;
            float angle = Rotation(direction).eulerAngles.z;
            Vector2 size;
            Color32 tint;
            float duration;
            HitCameraShake.Motion motion;
            switch (spec.Kind)
            {
                case WeaponKind.MachineGun:
                    size = new Vector2(1.65f, 0.65f);
                    tint = new Color32(255, 88, 57, 255);
                    duration = 0.052f;
                    motion = HitCameraShake.Motion.Rattle;
                    barrelHeat = Mathf.Min(1f, barrelHeat + 0.15f);
                    TrackAutomaticMuzzle(muzzlePoint, direction);
                    EmitCasing(muzzlePoint, direction, false);
                    break;
                case WeaponKind.Shotgun:
                    size = new Vector2(1.65f, 1.85f);
                    tint = new Color32(255, 180, 83, 255);
                    duration = 0.095f;
                    motion = HitCameraShake.Motion.Kick;
                    for (int branch = -1; branch <= 1; branch += 2)
                        Emit(muzzle, muzzlePoint, Vector2.zero, new Vector2(1.14f, 0.67f), angle + branch * 24f,
                            tint, 0.075f, 0.058f, "Effects");
                    HeavyMuzzleSmoke(muzzlePoint, direction, 5, 1.15f);
                    EmitCasing(muzzlePoint, direction, true);
                    break;
                case WeaponKind.Bazooka:
                    size = new Vector2(2.2f, 2.05f);
                    tint = new Color32(255, 149, 69, 255);
                    duration = 0.12f;
                    motion = HitCameraShake.Motion.HeavyKick;
                    HeavyMuzzleSmoke(muzzlePoint, direction, 6, 1.3f);
                    MuzzleSmoke(muzzlePoint - direction * 0.72f, -direction, 3, 1.85f);
                    break;
                default:
                    size = new Vector2(1.2f, 0.95f);
                    tint = Flash;
                    duration = 0.055f;
                    motion = HitCameraShake.Motion.Tap;
                    TrackAutomaticMuzzle(muzzlePoint, direction);
                    EmitCasing(muzzlePoint, direction, false);
                    break;
            }

            float shakeDuration = motion switch
            {
                HitCameraShake.Motion.Rattle => Mathf.Max(shotShakeDuration, spec.ShotInterval * 1.2f),
                HitCameraShake.Motion.Kick => shotgunShakeDuration,
                HitCameraShake.Motion.HeavyKick => shotShakeDuration * 3f,
                _ => shotShakeDuration
            };
            float shakeDistance = shotShakeDistance * kick;
            if (spec.Kind == WeaponKind.Shotgun) shakeDistance *= shotgunShakeMultiplier;
            PlayCameraShake(direction, shakeDistance, shakeDuration, HitCameraShake.Priority.Shot, motion);
            Emit(muzzle, muzzlePoint, Vector2.zero, size, angle, tint, duration, duration * 0.72f, "Effects");
            Emit(muzzle, muzzlePoint, Vector2.zero, size * 0.55f, angle, Color.white, duration * 0.65f, duration * 0.5f, "Effects");
            tint.a = 150;
            Emit(muzzleGlow, muzzlePoint, Vector2.zero, size * 1.25f, 0f, tint, duration, duration, "Effects");
            var shotSound = spec.Kind switch
            {
                WeaponKind.MachineGun => Sfx.MgFire,
                WeaponKind.Shotgun => Sfx.ShotgunFire,
                WeaponKind.Bazooka => Sfx.BazookaFire,
                _ => Sfx.ArFire
            };
            if (GameAudio.Play(shotSound)) return;
            audioSource.pitch = Random.Range(0.92f, 1.06f) / Mathf.Lerp(1f, kick, 0.25f);
            audioSource.PlayOneShot(fireClip, soundVolume);
        }

        private void TrackAutomaticMuzzle(Vector2 muzzlePoint, Vector2 direction)
        {
            lastMuzzle = muzzlePoint;
            lastShotDirection = direction;
            lastAutomaticShot = Time.time;
            automaticSmokePending = true;
        }

        private void EmitCasing(Vector2 point, Vector2 direction, bool shell)
        {
            if (!shell && Time.time < nextCasing) return;
            nextCasing = Time.time + 0.1f;
            GameAudio.Play(Sfx.Casing);
            Vector2 side = new Vector2(-direction.y, direction.x) * (direction.x < 0f ? -1f : 1f);
            Vector2 velocity = side * 1.55f - direction * 0.85f;
            Emit(casingSprite, point - direction * 0.24f, velocity, Vector2.one * (shell ? 1.55f : 1f),
                Rotation(velocity).eulerAngles.z, shell ? new Color32(248, 122, 106, 255) : Flash, 0.75f, 0.27f, "Effects",
                floorY: transform.position.y - 0.05f, lift: 0.65f, spin: 510f);
        }

        private void MuzzleSmoke(Vector2 point, Vector2 direction, int count, float scale)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < count; i++)
            {
                float spread = i - (count - 1) * 0.5f;
                Vector2 velocity = direction * 1.55f + side * spread * 0.55f + Vector2.up * 0.42f;
                Emit(dustSprite, point + side * spread * 0.08f, velocity, Vector2.one * scale,
                    i * 49f, new Color32(130, 111, 126, 148), 0.32f, 0.26f, "Effects", expandTo: 1.7f, delay: 0.065f);
            }
        }

        private void HeavyMuzzleSmoke(Vector2 point, Vector2 direction, int count, float scale)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < count; i++)
            {
                float spread = 2f * i / (count - 1) - 1f;
                Vector2 jet = (direction * Random.Range(1.7f, 2.5f) + side * (spread * 1.1f)) * scale;
                float angle = Rotation(jet).eulerAngles.z;
                float size = scale * Random.Range(0.8f, 1.1f);
                Emit(dustSprite, point, jet, new Vector2(1.5f, 0.85f) * size, angle,
                    new Color32(255, 123, 48, 190), 0.12f, 0.1f, "Effects", expandTo: 1.35f);
                Emit(dustSprite, point + jet * 0.045f, jet * 0.68f + Vector2.up * 0.25f,
                    new Vector2(1.35f, 1f) * size, angle, new Color32(142, 122, 127, 172),
                    heavyMuzzleSmokeLifetime * Random.Range(0.85f, 1.1f), heavyMuzzleSmokeLifetime * 0.8f,
                    "Effects", grow: heavyMuzzleSmokeGrow, delay: 0.045f);
            }
        }

        internal void WallImpact(Vector2 point, Vector2 normal, bool heated = false)
        {
            GameAudio.Play(Sfx.BulletWall);
            float angle = Rotation(normal).eulerAngles.z;
            Emit(dustSprite, point, Vector2.zero, new Vector2(0.44f, 0.72f), angle,
                new Color32(52, 40, 55, 205), 1.2f, 0.45f, "Effects");
            Emit(blastSprite, point, Vector2.zero, Vector2.one * 0.09f, 0f, Color.white, 0.065f, 0.05f, "Effects");
            if (heated)
                Emit(muzzleGlow, point, normal * 0.09f, Vector2.one * 0.23f, 0f,
                    new Color32(255, 119, 59, 190), 0.31f, 0.27f, "Effects", expandTo: 1.2f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 velocity = normal * Random.Range(1.2f, 4f) + Random.insideUnitCircle * 1.5f;
                Emit(pixel, point, velocity, new Vector2(0.19f, 0.045f), Rotation(velocity).eulerAngles.z,
                    i < 2 ? Color.white : Flash, Random.Range(0.1f, 0.22f), 0.09f, "Effects");
            }
        }

        internal void EnemyImpact(Vector2 point, Vector2 direction, EnemyData.ImpactMaterial material)
        {
            Color32 color;
            Vector2 size;
            Sprite debris;
            switch (material)
            {
                case EnemyData.ImpactMaterial.Wood:
                    color = new Color32(231, 155, 91, 255);
                    size = new Vector2(0.24f, 0.22f);
                    debris = woodChip;
                    break;
                case EnemyData.ImpactMaterial.Spring:
                    color = new Color32(156, 244, 218, 255);
                    size = new Vector2(0.22f, 0.20f);
                    debris = springChip;
                    break;
                case EnemyData.ImpactMaterial.Cloth:
                    color = new Color32(250, 205, 216, 255);
                    size = new Vector2(0.18f, 0.18f);
                    debris = clothChip;
                    break;
                default:
                    color = Flash;
                    size = new Vector2(0.12f, 0.045f);
                    debris = pixel;
                    break;
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 velocity = direction * Random.Range(0.25f, 1.8f) + Random.insideUnitCircle * 1.8f + Vector2.up * 0.45f;
                Emit(debris, point, velocity, size, Rotation(velocity).eulerAngles.z + Random.Range(-35f, 35f),
                    color, Random.Range(0.13f, 0.27f), 0.1f, "Effects");
            }
        }

        internal void ShotgunImpact(Vector2 point, Vector2 direction)
        {
            Emit(muzzleGlow, point, Vector2.zero, Vector2.one * 0.68f, 0f, Flash, 0.13f, 0.11f, "Effects", expandTo: 1.5f);
            Spray(point, direction * 2.1f, 11, 0.13f, 0.25f);
        }

        /// <summary>바주카 폭발. point는 탄 위치(화면), foot은 그 아래 바닥 지점, radius는 바닥 반지름.</summary>
        public void Explosion(Vector2 point, Vector2 foot, float radius)
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 1.6f, killShakeDuration * 1.5f, HitCameraShake.Priority.Kill);
            Emit(blastSprite, point, Vector2.zero, Vector2.one * (radius * 0.5f), 0f, Flash, 0.15f, 0.12f, "Effects", expandTo: 1.35f);
            Emit(blastSprite, point, Vector2.zero, Vector2.one * (radius * 0.28f), 0f, Color.white, 0.09f, 0.06f, "Effects");
            GroundWave(foot, radius, new Color32(255, 141, 66, 235), blastRingDuration, 0.05f, refract: true);
            GroundWave(foot, radius * 0.84f, new Color32(255, 217, 131, 160), blastRingDuration, 0.1f);
            Emit(blastSprite, foot, Vector2.zero, new Vector2(radius, radius * Direction8.GroundYScale), 0f,
                new Color32(255, 129, 52, 105), 0.21f, 0.16f, "Decal", expandTo: 1.55f);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                Vector2 outward = Direction8.ToScreen(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                float scale = radius * Random.Range(0.9f, 1.7f);
                var smoke = i % 3 == 0 ? new Color32(124, 75, 64, 170) : new Color32(65, 49, 61, 190);
                Emit(dustSprite, point + outward * radius * 0.22f, outward * 1.25f + Vector2.up * 1.1f,
                    new Vector2(scale, scale * 0.82f), i * 37f, smoke, blastSmokeDuration, blastSmokeDuration * 0.65f,
                    "Effects", expandTo: 2f, delay: 0.12f + i * 0.025f);
            }
            for (int i = 0; i < 26; i++)
            {
                Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(2.5f, 9f) * radius * 0.5f;
                velocity.y *= 0.6f;
                Color color = i % 3 == 0 ? Color.white : i % 2 == 0 ? (Color)Flash : (Color)new Color32(255, 110, 50, 255);
                Emit(pixel, point, velocity, new Vector2(0.16f, 0.08f), Rotation(velocity).eulerAngles.z, color,
                    Random.Range(0.25f, 0.55f), 0.2f, "Effects");
            }
            Emit(splatter, foot, Vector2.zero, new Vector2(radius * 1.1f, radius * 0.7f), Random.Range(-18f, 18f),
                new Color32(38, 30, 34, 255), stainDuration + stainFade, stainFade, "Decal");
            if (GameAudio.Play(Sfx.Explosion)) return;
            audioSource.pitch = Random.Range(0.85f, 0.95f);
            audioSource.PlayOneShot(blastClip, soundVolume);
        }

        private void GroundWave(Vector2 foot, float radius, Color color, float seconds, float delay = 0f,
            bool refract = false, bool unscaled = false)
        {
            var initialSize = new Vector2(1f, Direction8.GroundYScale) * (radius * 0.36f);
            Emit(ringSprite, foot, Vector2.zero, initialSize, 0f, color, seconds, seconds * 0.65f,
                "Decal", expandTo: 2f / 0.36f, delay: delay, material: refract ? rippleMaterial : null, unscaled: unscaled);
        }

        internal void RocketSmoke(Vector2 point, Vector2 direction)
        {
            Emit(dustSprite, point, -direction * 0.75f + Vector2.up * 0.45f, new Vector2(1.25f, 1.1f),
                Random.Range(0f, 360f), new Color32(125, 103, 120, 145), 0.32f, 0.23f, "Effects", expandTo: 1.6f);
        }

        internal void RailTrack(Vector2 foot, Vector2 direction, float spacing)
        {
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float angle = Rotation(direction).eulerAngles.z;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 contact = foot + normal * (side * railTrackHalfWidth);
                int index = (side + 1) / 2;
                railBlood[index] = StainAt(contact) ? 1f
                    : Mathf.MoveTowards(railBlood[index], 0f, spacing / bloodyTrackCarryDistance);
                Color clean = new Color32(116, 88, 93, 215);
                Color bloody = new Color32(205, 25, 24, 247);
                float treadWidth = Mathf.Lerp(0.22f, 0.30f, railBlood[index]);
                var track = Emit(trackSprite, contact, Vector2.zero, new Vector2(spacing * 1.03f, treadWidth),
                    angle, Color.Lerp(clean, bloody, railBlood[index]), railTrackDuration, railTrackDuration * 0.55f, "Decal");
                // Keep the transferred tread readable over the pool it drove through.
                track.sortingOrder = railBlood[index] > 0f ? 2 : 1;
                Color dust = Color.Lerp(groundDustColor, new Color32(154, 49, 45, 68), railBlood[index]);
                Emit(dustSprite, contact + normal * (side * 0.06f),
                    normal * side * 0.8f - direction * 0.45f + Vector2.up * 0.25f,
                    new Vector2(0.7f, 0.58f), angle, dust, 0.35f, 0.27f, "Effects", expandTo: 1.8f);
            }
        }

        private bool StainAt(Vector2 contact)
        {
            foreach (var particle in active)
            {
                if (particle.Gore != GoreVisual.WetBlood || !particle.Renderer.enabled || particle.Renderer.color.a < 0.2f) continue;
                Vector2 local = particle.Renderer.transform.InverseTransformPoint(contact);
                var bounds = particle.Renderer.sprite.bounds;
                Vector2 pad = particle.Renderer.transform.InverseTransformVector(new Vector2(0.035f, 0.014f));
                var normalized = new Vector2(local.x / (bounds.extents.x + Mathf.Abs(pad.x)),
                    local.y / (bounds.extents.y + Mathf.Abs(pad.y)));
                if (normalized.sqrMagnitude <= 0.85f) return true;
            }
            return false;
        }

        internal void RailShift(Vector2 foot, bool opening)
        {
            if (opening) railBlood = Vector2.zero;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 edge = foot + Vector2.right * (side * railTrackHalfWidth);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 velocity = new Vector2(side * (1.3f + 0.4f * i), 0.35f + 0.4f * i);
                    Emit(opening ? pixel : dustSprite, edge, velocity,
                        opening ? new Vector2(0.15f, 0.04f) : new Vector2(0.68f, 0.55f),
                        Rotation(velocity).eulerAngles.z, opening ? Flash : new Color32(183, 178, 198, 165),
                        opening ? 0.2f : 0.35f, 0.16f, "Effects", expandTo: opening ? 0f : 1.8f);
                }
            }
        }

        internal void RailEnemyImpact(Vector2 foot, Vector2 direction)
        {
            GroundWave(foot, 0.61f, new Color32(134, 236, 213, 210), 0.23f);
            RailBossImpact(foot + Vector2.up * 0.18f, -direction);
        }

        internal void DashWake(Vector2 foot, Vector2 direction, bool shooting, bool landing)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            if (shooting)
            {
                if (landing) GroundWave(foot, 0.64f, new Color32(184, 125, 254, 215), 0.24f);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 point = foot + side * (i * 0.23f) + Vector2.up * 0.3f;
                    Emit(pixel, point, -direction * (2.2f + Mathf.Abs(i)), new Vector2(0.35f, 0.035f),
                        Rotation(direction).eulerAngles.z, new Color32(195, 139, 255, 200), 0.19f, 0.16f, "Effects");
                }
                return;
            }

            for (int i = -1; i <= 1; i++)
            {
                Vector2 velocity = -direction * (landing ? 1.4f : 2.2f) + side * (i * 1.35f);
                Emit(dustSprite, foot + side * (i * 0.12f), velocity, Vector2.one * 0.92f,
                    Rotation(velocity).eulerAngles.z, groundDustColor, 0.34f, 0.25f, "Effects", expandTo: 1.7f);
            }
            if (landing)
                Emit(trackSprite, foot - direction * 0.22f, Vector2.zero, new Vector2(0.52f, 0.31f),
                    Rotation(direction).eulerAngles.z, new Color32(129, 102, 107, 155), 0.42f, 0.32f, "Decal");
        }

        internal void BossTeleportWarning(Vector2 foot, float radius, float travelTime)
        {
            GroundWave(foot, radius, new Color32(197, 140, 255, 205), travelTime);
            Emit(muzzleGlow, foot, Vector2.zero, new Vector2(radius * 1.4f, radius * Direction8.GroundYScale),
                0f, new Color32(170, 96, 255, 150), travelTime, travelTime, "Decal", expandTo: 1.6f);
        }

        internal void TickFootprints(Vector2 position, bool walking, bool sound)
        {
            Vector2 start = previousFootprintPoint;
            previousFootprintPoint = position;
            Vector2 delta = Direction8.ToGround(position - start);
            float distance = delta.magnitude;
            if (!walking || !tracingFootprints || distance > 1.15f)
            {
                tracingFootprints = walking;
                distanceToFootprint = footprintSpacing * 0.45f;
                return;
            }
            if (distance < 0.0001f) return;

            Vector2 heading = delta / distance;
            Vector2 offset = Direction8.ToScreen(new Vector2(-heading.y, heading.x)) * 0.16f;
            float angle = Rotation(Direction8.ToScreen(heading)).eulerAngles.z;
            for (; distanceToFootprint <= distance; distanceToFootprint += footprintSpacing)
            {
                rightFoot = !rightFoot;
                if (sound) GameAudio.Play(Sfx.Footstep);
                Vector2 step = start + Direction8.ToScreen(heading * distanceToFootprint);
                Vector2 contact = step + (rightFoot ? -offset : offset);
                int side = rightFoot ? 1 : 0;
                footprintBlood[side] = StainAt(contact) ? 1f : Mathf.MoveTowards(footprintBlood[side], 0f, 0.5f);
                Color color = Color.Lerp(footprintColor, bloodyFootprintColor, footprintBlood[side]);
                var footprint = Emit(footprintSprite, contact, Vector2.zero,
                    new Vector2(0.27f, 0.22f), angle + (rightFoot ? 8f : -8f), color,
                    footprintLifetime, footprintLifetime * 0.76f, "Decal");
                footprint.flipY = rightFoot;
                footprint.sortingOrder = footprintBlood[side] > 0f ? 2 : 0;
            }
            distanceToFootprint -= distance;
        }

        /// <summary>걷기·달리기·사격 백대시·넉백·레일 주행 중 혈흔을 밟으면 발(궤도) 밑에서 피가 튄다.</summary>
        internal void TickBloodSplash(Vector2 foot, bool moving, bool rail)
        {
            float halfWidth = rail ? railTrackHalfWidth : 0.16f; // 0.16: 발자국 좌우 간격과 같다
            Vector2 delta = foot - previousSplashPoint;
            previousSplashPoint = foot;
            float distance = Direction8.ToGround(delta).magnitude;
            if (!moving || !splashing || distance > 1.15f || distance < 0.0001f)
            {
                splashing = moving;
                if (!moving) distanceToSplash = 0f;
                return;
            }
            distanceToSplash += distance;
            if (distanceToSplash < bloodSplashSpacing) return;
            distanceToSplash = 0f;

            Vector2 heading = delta.normalized;
            Vector2 side = new Vector2(-heading.y, heading.x);
            float power = Mathf.Clamp(distance / Time.fixedDeltaTime / bloodSplashReferenceSpeed, 0.5f, 1.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 contact = foot + side * (s * halfWidth);
                if (!StainAt(contact)) continue;
                int drops = Mathf.RoundToInt(bloodSplashDrops * power);
                for (int i = 0; i < drops; i++)
                {
                    Vector2 velocity = (heading * Random.Range(0.2f, 1.5f) + side * (s * Random.Range(0.3f, 1.4f))
                                        + Random.insideUnitCircle * 0.45f) * power;
                    float size = Random.Range(0.05f, 0.11f) * Mathf.Sqrt(power);
                    Emit(pixel, contact, velocity, new Vector2(size, size * 0.7f), Rotation(velocity).eulerAngles.z,
                        i % 3 == 0 ? BloodBright : BloodRed, Random.Range(0.45f, 0.7f), 0.25f, "Effects",
                        floorY: contact.y + Random.Range(-0.06f, 0.06f), lift: Random.Range(1.1f, 2.3f) * power);
                }
                // 튄 자국: WetBlood가 아니라서 StainAt에 걸리지 않는다 (밟을 때마다 번지는 연쇄 방지).
                Emit(splatter, contact + heading * (0.18f * power) + side * (s * 0.1f), Vector2.zero,
                    new Vector2(0.42f, 0.24f) * power, Rotation(heading).eulerAngles.z, BloodRed,
                    footprintLifetime * 3f, footprintLifetime * 1.5f, "Decal", expandTo: 1.25f).sortingOrder = 1;
            }
        }

        internal void BossCrownFlash(Vector2 head) =>
            Emit(muzzleGlow, head, Vector2.zero, new Vector2(1.9f, 0.92f), 0f,
                new Color32(243, 192, 255, 235), 0.34f, 0.26f, "Effects", expandTo: 1.45f, unscaled: true);

        /// <summary>날아가는 탄 하나. diameter는 화면 유닛. 레이저는 1×1 픽셀을 BulletSimulator가 길이·두께로 늘린다.</summary>
        public SpriteRenderer AcquireBullet(float diameter, Color color, bool laser = false)
        {
            var renderer = bulletPool.Count > 0 ? bulletPool.Pop() : NewRenderer("Bullet");
            renderer.sprite = laser ? pixel : bulletSprite;
            renderer.sortingLayerName = "Effects";
            renderer.sortingOrder = 0;
            renderer.transform.rotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one * diameter;
            renderer.color = color;
            renderer.enabled = false;
            return renderer;
        }

        public void ReleaseBullet(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            renderer.enabled = false;
            bulletPool.Push(renderer);
        }

        public void Hit(Vector2 foot, Vector2 direction, bool lethal)
        {
            PlayCameraShake(direction, lethal ? killShakeDistance : hitShakeDistance,
                lethal ? killShakeDuration : hitShakeDuration,
                lethal ? HitCameraShake.Priority.Kill : HitCameraShake.Priority.Hit);
            if (lethal) return;
            Spray(foot + Vector2.up * 0.34f, direction * 2.5f, 8, 0.09f, 0.23f);
        }

        internal void BossHit(Vector2 wound, Vector2 foot, Vector2 direction, int actorSortOrder, Vector2? exitWound)
        {
            PlayCameraShake(direction, hitShakeDistance * 1.35f, hitShakeDuration, HitCameraShake.Priority.Hit);
            Vector2 outward = direction.sqrMagnitude > 0.001f ? -direction : Vector2.right;
            EmitBossBlood(wound, outward, actorSortOrder, throughShot: false);
            if (exitWound is Vector2 exit) EmitBossBlood(exit, direction, actorSortOrder, throughShot: true);

            if (Time.time < nextBossBloodStain) return;
            nextBossBloodStain = Time.time + bossBloodStainInterval;
            Vector2 towardFoot = Direction8.ToScreen(Direction8.ToGround(outward).normalized);
            Vector2 landing = foot + towardFoot * Random.Range(0.4f, 0.75f);
            float angle = Rotation(towardFoot).eulerAngles.z;
            EmitBloodPool(landing, new Vector2(0.50f, 0.28f), angle, stainDuration + stainFade, stainFade, delay: 0.20f);
            EmitBloodPool(landing + towardFoot * 0.27f, new Vector2(0.22f, 0.13f), angle,
                stainDuration + stainFade, stainFade, delay: 0.27f);
        }

        private void EmitBossBlood(Vector2 wound, Vector2 direction, int actorSortOrder, bool throughShot)
        {
            int count = throughShot ? bossHitBlood * bossExitBloodMultiplier : bossHitBlood;
            float sizeScale = throughShot ? 1.18f : 1f;
            float lifetime = bossHitBloodLifetime * (throughShot ? 1.25f : 1f);
            float spread = throughShot ? 2.8f : 2.1f;
            float minSpeed = throughShot ? 3.8f : 1.6f;
            float maxSpeed = throughShot ? 8.8f : 4.1f;
            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = direction * Random.Range(minSpeed, maxSpeed) + Random.insideUnitCircle * spread;
                Vector2 origin = wound + Random.insideUnitCircle * 0.10f;
                float size = bossHitBloodSize * sizeScale * Random.Range(0.45f, 1.25f);
                Vector2 shape = new Vector2(size * Random.Range(0.95f, 1.65f), size);
                Color tint = Color32.Lerp(new Color32(83, 12, 21, 190), new Color32(169, 35, 42, 225), Random.value);
                bool behind = direction.y > 0.12f || i % 4 == 0;
                Emit(bloodDrop, origin, velocity, shape, Rotation(velocity).eulerAngles.z, tint,
                    lifetime * Random.Range(0.65f, 1.15f), lifetime * 0.73f, "Actors")
                    .sortingOrder = actorSortOrder + (behind ? -1 : 2);
            }
        }

        public void BossDefeatImpact()
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 2.6f, killShakeDuration * 2f, HitCameraShake.Priority.BossEvent);
            CameraZoomPunch.Play(0.1f, 0.66f);
        }

        internal void BossPhaseImpact(Vector2 foot, float radius)
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 1.5f, killShakeDuration * 1.7f, HitCameraShake.Priority.BossEvent);
            GroundWave(foot, radius, new Color32(166, 121, 255, 245), 0.53f, refract: true, unscaled: true);
            GroundWave(foot, radius * 0.84f, new Color32(231, 194, 255, 190), 0.46f, 0.11f, unscaled: true);
            Emit(blastSprite, foot, Vector2.zero, new Vector2(radius, radius * Direction8.GroundYScale), 0f,
                new Color32(125, 83, 237, 120), 0.51f, 0.42f, "Decal", expandTo: 1.6f, unscaled: true);
            for (int i = 0; i < 14; i++)
            {
                float angle = i * Mathf.PI * 2f / 14f;
                Vector2 outward = Direction8.ToScreen(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                Vector2 velocity = outward * 4.5f + Vector2.up * 1.5f;
                Emit(pixel, foot + outward * 0.65f, velocity, new Vector2(0.21f, 0.055f),
                    Rotation(velocity).eulerAngles.z, new Color32(221, 164, 255, 230), 0.45f, 0.26f, "Effects", unscaled: true);
            }
        }

        internal void BossPhaseAftershock(Vector2 foot, float radius) =>
            GroundWave(foot, radius * 0.72f, new Color32(212, 181, 255, 154), 0.66f, unscaled: true);

        internal void RailBossImpact(Vector2 point, Vector2 away)
        {
            Vector2 tangent = new Vector2(-away.y, away.x);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 velocity = away * (2.6f + Random.value * 1.2f) + tangent * i * 1.6f;
                Color color = i == 0 ? new Color32(249, 235, 160, 255) : new Color32(139, 232, 209, 255);
                Emit(pixel, point, velocity, new Vector2(0.15f, 0.045f), Rotation(velocity).eulerAngles.z,
                    color, 0.11f, 0.07f, "Effects");
            }
        }

        /// <summary>
        /// 플레이어 피격: 검붉은 비네트, 맞은 방향(적→플레이어)으로 피가 원뿔 모양으로 터져 나간다.
        /// 바닥 혈흔은 여기서 찍지 않고, 깜빡이는 동안 지나간 자리에 Update가 남긴다.
        /// direction은 화면 좌표 방향.
        /// </summary>
        public void PlayerHit(Vector2 foot, Vector2 direction)
        {
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
            HitVignette.Play(hitVignetteIntensity, hitVignetteDuration, direction);
            PlayCameraShake(direction, hitShakeDistance * 1.5f, hitShakeDuration * 1.5f, HitCameraShake.Priority.Hit);
            Vector2 origin = foot + Vector2.up * 0.4f;
            for (int i = 0; i < playerHitBlood; i++)
            {
                Vector2 velocity = Cone(direction) * (playerHitSpeed * Random.Range(0.45f, 1.3f));
                float scale = Random.Range(0.5f, 1.4f) * 0.12f;
                Color color = i % 4 == 0 ? BloodBright : i % 3 == 0 ? BloodDark : BloodRed;
                Emit(pixel, origin, velocity, new Vector2(scale, scale * 0.5f), Rotation(velocity).eulerAngles.z,
                    color, Random.Range(0.22f, 0.4f), 0.15f, "Effects");
            }
        }

        internal void PlayerArmBurst(Vector2 shoulder, Vector2 direction)
        {
            Emit(splatter, shoulder, direction * 1.1f, new Vector2(0.9f, 0.72f),
                Rotation(direction).eulerAngles.z, BloodDark, 0.19f, 0.16f, "Effects", expandTo: 1.6f);
            Spray(shoulder, direction * 3.6f, 38, 0.17f, 0.38f, 1.4f);
            Spray(shoulder, direction * 6.2f + Vector2.up * 1.1f, 18, 0.24f, 0.48f, 1.15f);
            PlayCameraShake(direction, hitShakeDistance * 2.6f, hitShakeDuration * 1.7f, HitCameraShake.Priority.Kill);
        }

        internal void PlayerArmLanding(Vector2 point, Vector2 direction)
        {
            EmitBloodPool(point, new Vector2(0.72f, 0.35f), Rotation(direction).eulerAngles.z,
                bloodTrailDuration + bloodTrailFade, bloodTrailFade);
            Spray(point, direction * 1.35f, 8, 0.085f, 0.22f, 0.65f);
        }

        internal const float ArmRestorationDuration = 0.55f;

        internal void PlayerArmRestored(Vector2 shoulder)
        {
            var cream = new Color32(255, 240, 205, 255);
            var mint = new Color32(152, 245, 206, 235);
            Emit(muzzleGlow, shoulder, Vector2.zero, new Vector2(0.83f, 0.94f), 0f,
                mint, 0.4f, 0.32f, "Effects", expandTo: 1.35f);
            Emit(muzzle, shoulder, Vector2.up * 0.35f, new Vector2(0.39f, 0.54f), 0f,
                cream, 0.2f, 0.14f, "Effects", expandTo: 1.45f, delay: 0.045f);

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 drift = outward * 0.9f + Vector2.up * 0.9f;
                bool cotton = i % 3 == 0;
                Vector2 size = cotton ? new Vector2(0.17f, 0.12f) : new Vector2(0.13f, 0.04f);
                Emit(cotton ? stuffing : pixel, shoulder + outward * 0.09f, drift, size,
                    Rotation(outward).eulerAngles.z, cotton ? cream : mint, 0.45f, 0.26f,
                    "Effects", delay: i % 4 * 0.02f);
            }
        }

        /// <summary>피격 깜빡임 동안 일정 거리마다 발밑에 짧게 남는 혈흔.</summary>
        private void TickBloodTrail()
        {
            if (playerHealth == null) return;
            Vector2 foot = transform.position;
            if (!playerHealth.IsBlinking)
            {
                trailing = false;
                return;
            }
            if (trailing && (foot - lastTrailPoint).sqrMagnitude < bloodTrailSpacing * bloodTrailSpacing) return;
            trailing = true;
            lastTrailPoint = foot;
            Vector2 offset = Random.insideUnitCircle * 0.12f;
            offset.y *= 0.5f;
            float size = Random.Range(0.35f, 0.6f);
            EmitBloodPool(foot + offset, new Vector2(size, size * 0.7f), Random.Range(-30f, 30f),
                bloodTrailDuration + bloodTrailFade, bloodTrailFade);
        }

        /// <summary>플레이어 사망 때 피격보다 진하고 긴 비네트.</summary>
        public void PlayerDeath()
        {
            HitVignette.Play(deathVignetteIntensity, deathVignetteDuration);
            PlayDeathSound(true);
        }

        private Vector2 Cone(Vector2 direction)
        {
            float angle = Random.Range(-playerHitSpread, playerHitSpread) * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(direction.x * c - direction.y * s, direction.x * s + direction.y * c);
        }

        private void PlayCameraShake(Vector2 direction, float distance, float duration, HitCameraShake.Priority priority,
            HitCameraShake.Motion motion = HitCameraShake.Motion.Impact)
        {
            if (distance <= 0f) return;
            if (cameraShake == null)
            {
                var main = Camera.main;
                if (main != null && main.TryGetComponent<CinemachineBrain>(out var brain)
                    && brain.ActiveVirtualCamera is CinemachineVirtualCameraBase camera
                    && !camera.TryGetComponent(out cameraShake))
                    cameraShake = camera.gameObject.AddComponent<HitCameraShake>();
            }
            cameraShake?.Play(direction, distance, duration, priority, motion);
        }

        public void Death(Vector2 foot, bool player)
        {
            float size = player ? 2.8f : 2.15f;
            EmitBloodPool(foot, new Vector2(size, size * 0.8f), Random.Range(-18f, 18f), stainDuration + stainFade, stainFade);
            for (int i = 1; i < 4 * deathBurstMultiplier; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 1.05f;
                offset.y *= 0.5f;
                EmitBloodPool(foot + offset, Vector2.one * Random.Range(0.35f, 0.95f),
                    Random.Range(-30f, 30f), stainDuration + stainFade, stainFade);
            }

            int particles = (player ? 36 : 25) * deathBurstMultiplier;
            int heavyParticles = particles / 3;
            Vector2 burstOrigin = foot + Vector2.up * 0.25f;
            Spray(burstOrigin, Vector2.zero, particles - heavyParticles, 0.14f, 0.47f, 1.45f);
            Spray(burstOrigin, Vector2.up * 0.65f, heavyParticles, 0.25f, 0.58f, 1.15f);
            PlayDeathSound(player);
        }

        private void PlayDeathSound(bool player)
        {
            if (GameAudio.Play(player ? Sfx.PlayerDie : Sfx.GoreBurst)) return;
            audioSource.pitch = player ? 0.75f : 1f;
            audioSource.PlayOneShot(deathClip, soundVolume * 0.85f);
        }

        private void EmitBloodPool(Vector2 point, Vector2 size, float angle, float lifetime, float fade, float delay = 0f, bool finale = false)
        {
            Emit(splatter, point, Vector2.zero, size, angle, BloodRed, lifetime, fade, "Decal",
                expandTo: 1.85f, delay: delay, material: goreMaterial, gore: GoreVisual.WetBlood, finale: finale);
        }

        internal void EnemyDeath(Enemy enemy, float finaleDuration = 0f)
        {
            var source = enemy.GoreSprite;
            if (source == null || source.sprite == null)
            {
                Death(enemy.transform.position, false);
                return;
            }

            DamageInfo hit = enemy.LastHit;
            Vector2 foot = enemy.transform.position;
            Vector2 direction = Direction8.ToScreen(hit.KnockbackDirection).normalized;
            if (direction == Vector2.zero) direction = Vector2.right;
            Vector2 wound = hit.ImpactPoint ?? (Vector2)source.bounds.center - direction * source.bounds.extents.x * 0.48f;
            Vector2 local = GoreSurface.ToSpritePoint(source, wound);
            Vector2 localDirection = (GoreSurface.ToSpritePoint(source, wound + direction * 0.18f) - local).normalized;
            if (localDirection == Vector2.zero) localDirection = Vector2.right;
            var material = enemy.Data != null ? enemy.Data.impactMaterial : EnemyData.ImpactMaterial.Generic;
            bool shotgun = hit.Weapon == WeaponKind.Shotgun;
            bool blast = hit.Kind == AttackKind.Explosion;
            bool machineGun = hit.Weapon == WeaponKind.MachineGun;
            bool finale = finaleDuration > 0f;
            bool rail = hit.Kind == AttackKind.Rail;
            float playerDistance = Direction8.ToGround(foot - (Vector2)transform.position).magnitude;
            // Health는 죽은 뒤 음수: 남은 체력보다 넘친 피해가 오버킬 양.
            bool overkill = (enemy.Data != null && -enemy.Health >= enemy.Data.maxHealth * overkillRatio)
                            || (shotgun && playerDistance <= pointBlankDistance);
            bool heavy = finale || shotgun || blast || rail || overkill;
            float hold = finale ? 0.095f : heavy ? 0.05f : 0f;
            float style = (blast ? 3f : shotgun ? 2f : machineGun ? 1f : 0f) + 4f * (int)material;
            if (finale)
            {
                finaleUntil = Time.unscaledTimeAsDouble + finaleDuration;
                PlayCameraShake(direction, killShakeDistance * 1.35f, killShakeDuration * 1.8f, HitCameraShake.Priority.Finisher);
                Emit(muzzleGlow, wound, Vector2.zero, new Vector2(1.35f, 0.82f), 0f,
                    new Color32(255, 67, 52, 210), 0.13f, 0.13f, "Effects", expandTo: 1.35f, delay: hold, finale: true);
            }

            if (goreMaterial != null)
            {
                Vector3 scale = source.transform.lossyScale;
                float angle = source.transform.eulerAngles.z;
                var cut = Emit(source.sprite, source.transform.position, Vector2.zero, scale, angle, source.color,
                    0.22f + hold, 0.06f, "Actors", material: goreMaterial, gore: GoreVisual.Rupture,
                    wound: new Vector4(local.x, local.y, localDirection.x, localDirection.y), goreStyle: style, finale: finale);
                cut.flipX = source.flipX;
                cut.flipY = source.flipY;
                cut.sortingOrder = source.sortingOrder;

                if (heavy || material == EnemyData.ImpactMaterial.Spring)
                {
                    float split = material == EnemyData.ImpactMaterial.Spring ? 0.65f : 0.51f;
                    var fragment = Emit(source.sprite, source.transform.position, direction * (blast ? 4.7f : 3f), scale,
                        angle, Color.white, 1.9f, 0.65f, "Effects", delay: hold + 0.045f,
                        floorY: foot.y - source.bounds.extents.y * 0.75f, lift: 3.6f, spin: 120f * (direction.x < 0f ? -1f : 1f),
                        material: goreMaterial, gore: GoreVisual.Fragment,
                        wound: new Vector4(0f, split, localDirection.x * 0.28f, 0f), finale: finale);
                    fragment.flipX = source.flipX;
                    fragment.flipY = source.flipY;
                }
            }

            EmitBloodPool(foot, new Vector2(1.8f, 1.35f), Rotation(direction).eulerAngles.z,
                stainDuration + stainFade, stainFade, hold + 0.055f, finale);
            Vector2 seam = Direction8.ToScreen(new Vector2(direction.x < 0f ? -1f : 1f, direction.y < 0f ? -1f : 1f)).normalized;
            EmitBloodPool(foot + seam * 0.53f, new Vector2(1.46f, 0.42f), Rotation(seam).eulerAngles.z,
                stainDuration + stainFade, stainFade, hold + 0.13f, finale);
            int droplets = finale ? 46 : blast ? 31 : shotgun ? 25 : machineGun ? 17 : 13;
            if (overkill)
            {
                droplets = Mathf.RoundToInt(droplets * overkillBloodMultiplier);
                PlayCameraShake(direction, killShakeDistance * 1.25f, killShakeDuration * 1.3f, HitCameraShake.Priority.Kill);
                EmitBloodPool(foot + direction * 0.4f, new Vector2(2.6f, 1.8f), Rotation(direction).eulerAngles.z,
                    stainDuration + stainFade, stainFade, hold + 0.09f, finale);
                // 붉은 핏빛 안개
                for (int i = 0; i < 7; i++)
                    Emit(dustSprite, wound + Random.insideUnitCircle * 0.25f,
                        direction * Random.Range(0.6f, 2.4f) + Random.insideUnitCircle * 0.7f,
                        Vector2.one * Random.Range(1.1f, 1.8f), Random.Range(0f, 360f), new Color32(120, 6, 12, 150),
                        0.95f * Random.Range(0.8f, 1.2f), 0.6f, "Effects", grow: 1.4f, delay: hold + i * 0.012f, finale: finale);
            }
            WallSplatter(foot, direction, overkill ? 6 : heavy ? 4 : 2, hold, finale);            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < droplets; i++)
            {
                float width = finale ? 4.5f : shotgun ? 3.8f : machineGun ? 0.9f : 2.3f;
                Vector2 velocity = direction * Random.Range(0.7f, finale || blast ? 7.6f : 5f) + side * Random.Range(-width, width);
                float size = Random.Range(0.065f, finale ? 0.28f : heavy ? 0.22f : 0.15f);
                Emit(pixel, wound, velocity, new Vector2(size, size * 0.64f), Rotation(velocity).eulerAngles.z,
                    i % 5 == 0 ? BloodBright : BloodRed, 0.44f, 0.32f, "Effects", delay: hold + i % 3 * 0.016f, finale: finale);
                if (i % 3 == 0)
                {
                    Vector2 landing = foot + velocity * 0.17f;
                    EmitBloodPool(landing, new Vector2(size * 4f, size * 2.6f), Rotation(direction).eulerAngles.z,
                        stainDuration + stainFade, stainFade, hold + 0.12f + i * 0.006f, finale);
                }
            }
            ThrowDebris(material, wound, foot, direction, heavy, hold, finale);
            var deathSound = material switch
            {
                EnemyData.ImpactMaterial.Wood => Sfx.SoldierDie,
                EnemyData.ImpactMaterial.Spring => Sfx.BoxDie,
                EnemyData.ImpactMaterial.Cloth => Sfx.DollDie,
                _ => Sfx.GoreBurst
            };
            if (GameAudio.Play(deathSound)) return;
            audioSource.pitch = heavy ? 0.88f : 1f;
            audioSource.PlayOneShot(deathClip, soundVolume * 0.85f);
        }

        /// <summary>처치 방향 앞쪽 뒷벽에 피가 튀어 붙고 아래로 흘러내린다.</summary>
        private void WallSplatter(Vector2 foot, Vector2 direction, int count, float delay, bool finale)
        {
            RaycastHit2D hit = Physics2D.Raycast(foot, direction, wallSplatterReach, LayerMask.GetMask("Wall"));
            // 화면 아래를 향한 면(그림으로 보이는 뒷벽)만. 앞쪽 경계는 벽 그림이 없다.
            if (hit.collider == null || hit.normal.y > -0.2f) return;
            Vector2 along = new Vector2(-hit.normal.y, hit.normal.x).normalized;
            for (int i = 0; i < count; i++)
            {
                Vector2 point = hit.point + along * Random.Range(-0.45f, 0.45f) + Vector2.up * Random.Range(0.25f, 1.35f);
                float size = Random.Range(0.45f, 1.05f);
                float wait = delay + 0.07f + i * 0.02f;
                Emit(splatter, point, Vector2.zero, new Vector2(size, size * 0.75f), Random.Range(-35f, 35f),
                    i % 3 == 0 ? BloodDark : BloodRed, wallSplatterLifetime, stainFade, "Decal",
                    expandTo: 1.3f, delay: wait, finale: finale);
                float length = Random.Range(0.25f, 0.8f);
                var drip = Emit(pixel, point + Vector2.down * length * 0.5f, Vector2.down * Random.Range(0.4f, 1.1f),
                    new Vector2(Random.Range(0.04f, 0.075f), length), 0f, BloodRed, wallSplatterLifetime, stainFade, "Decal",
                    delay: wait + 0.05f, finale: finale);
                drip.sortingOrder = -1; // 얼룩 뒤에서 흘러나오게
            }
        }

        private void ThrowDebris(EnemyData.ImpactMaterial material, Vector2 wound, Vector2 foot, Vector2 direction, bool heavy,
            float delay, bool finale = false)
        {
            if (material == EnemyData.ImpactMaterial.Spring)
                Emit(springChip, wound, direction * 2.2f, new Vector2(0.48f, 0.24f), Rotation(direction).eulerAngles.z,
                    new Color32(213, 129, 145, 255), 1.18f, 0.35f, "Effects", expandTo: 1.5f, delay: delay,
                    floorY: foot.y, lift: 2.9f, spin: 220f, finale: finale);
            for (int i = 0; i < (finale ? 17 : heavy ? 11 : 7); i++)
            {
                Sprite sprite;
                Color color;
                switch (material)
                {
                    case EnemyData.ImpactMaterial.Wood:
                        sprite = i % 3 == 0 ? splatter : woodChip;
                        color = i % 3 == 0 ? BloodRed : new Color32(192, 119, 74, 255);
                        break;
                    case EnemyData.ImpactMaterial.Spring:
                        sprite = i % 3 == 0 ? springChip : woodChip;
                        color = i % 3 == 0 ? new Color32(185, 199, 196, 255) : BloodDark;
                        break;
                    default:
                        sprite = i % 5 == 0 ? button : i % 3 == 0 ? clothChip : stuffing;
                        color = i % 3 == 0 ? new Color32(211, 150, 142, 255) : new Color32(181, 38, 37, 255);
                        break;
                }
                Vector2 flight = direction * Random.Range(0.4f, heavy ? 4.5f : 2.7f) + Random.insideUnitCircle * 1.35f;
                float size = Random.Range(0.12f, heavy ? 0.32f : 0.25f);
                Emit(sprite, wound, flight, Vector2.one * size, Random.Range(-180f, 180f), color, 3.1f, 0.7f,
                    "Effects", delay: delay + 0.035f, floorY: foot.y + Random.Range(-0.15f, 0.16f),
                    lift: Random.Range(1.6f, 3.2f), spin: Random.Range(-470f, 470f), finale: finale);
            }
        }

        internal void BossSeep(Vector2 wound, Vector2 foot)
        {
            Emit(stuffing, wound, Random.insideUnitCircle * 0.55f, Vector2.one * 0.15f, 0f,
                new Color32(182, 77, 133, 235), 0.95f, 0.44f, "Effects", floorY: foot.y, lift: 0.35f, spin: 170f);
        }

        internal void BossGoreBurst(Vector2 foot, Vector2 direction)
        {
            EmitBloodPool(foot, new Vector2(4f, 2.6f), 20f, stainDuration + stainFade, stainFade);
            ThrowDebris(EnemyData.ImpactMaterial.Cloth, foot + Vector2.up * 1.1f, foot,
                direction == Vector2.zero ? Vector2.right : direction, true, 0f);
        }

        /// <summary>이전 물리 스텝에서 반동으로 실제 밀린 구간을 두 발의 바닥 자국으로 남긴다.</summary>
        internal void TickRecoilScuffs(Vector2 foot, Vector2 recoilVelocity)
        {
            Vector2 start = previousRecoilPoint;
            Vector2 slide = previousRecoilVelocity;
            previousRecoilPoint = foot;
            previousRecoilVelocity = recoilVelocity;
            if (slide.sqrMagnitude <= recoilScuffMinSpeed * recoilScuffMinSpeed) return;

            Vector2 segment = foot - start;
            float length = segment.magnitude;
            if (length < 0.015f || length > 1.15f || Vector2.Dot(segment, slide) <= 0f) return;

            Vector2 groundHeading = Direction8.ToGround(slide).normalized;
            Vector2 side = Direction8.ToScreen(new Vector2(-groundHeading.y, groundHeading.x));
            Vector2 midpoint = (start + foot) * 0.5f;
            Vector2 size = new Vector2(length + 0.018f, recoilScuffWidth * side.magnitude);
            float angle = Rotation(segment).eulerAngles.z;
            for (int i = -1; i <= 1; i += 2)
                Emit(recoilScuffSprite, midpoint + side * (i * recoilScuffHalfStance), Vector2.zero,
                    size, angle, recoilScuffColor, recoilScuffLifetime, recoilScuffLifetime * 0.8f, "Decal").flipY = i > 0;
        }

        private void Spray(Vector2 point, Vector2 bias, int count, float size, float duration, float spread = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = bias + Random.insideUnitCircle * Random.Range(1.7f, 6.5f) * spread;
                float scale = Random.Range(0.4f, 1.35f) * size;
                Color color = i % 4 == 0 ? BloodBright : i % 3 == 0 ? BloodDark : BloodRed;
                Emit(pixel, point, velocity, new Vector2(scale, scale * 0.5f),
                    Rotation(velocity).eulerAngles.z, color, duration * Random.Range(0.65f, 1.25f),
                    duration * 0.6f, "Effects");
            }
        }

        private SpriteRenderer Emit(Sprite sprite, Vector2 point, Vector2 velocity, Vector2 size,
            float angle, Color color, float lifetime, float fade, string layer, float grow = 0f,
            float expandTo = 0f, float delay = 0f, float floorY = float.NegativeInfinity, float lift = 0f, float spin = 0f,
            Material material = null, GoreVisual gore = GoreVisual.None, Vector4 wound = default, float goreStyle = 0f,
            bool finale = false, bool unscaled = false)
        {
            var renderer = available.Count > 0 ? available.Pop() : NewRenderer("Combat particle");
            renderer.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = 0;
            renderer.flipX = renderer.flipY = false;
            renderer.SetPropertyBlock(null);
            renderer.sharedMaterial = material != null ? material : defaultParticleMaterial;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.enabled = delay <= 0f;
            if (material != null && gore != GoreVisual.None)
                GoreSurface.Draw(renderer, goreProperties, gore, 0f, wound, goreStyle);
            active.Add(new Particle
            {
                Renderer = renderer, Velocity = velocity + Vector2.up * lift, Lifetime = lifetime, Fade = fade, Color = color, Grow = grow,
                Age = -delay, ExpandTo = expandTo, InitialScale = renderer.transform.localScale, FloorY = floorY, Spin = spin,
                Gore = gore, Wound = wound, GoreStyle = goreStyle, Finale = finale, Unscaled = unscaled
            });
            return renderer;
        }

        /// <summary>남은 피·혈흔을 모두 지운다 (이어진 맵에서 다음 Stage로 넘어갈 때).</summary>
        public void ClearParticles()
        {
            foreach (var particle in active)
            {
                particle.Renderer.enabled = false;
                available.Push(particle.Renderer);
            }
            active.Clear();
            tracingFootprints = rightFoot = false;
            previousRecoilVelocity = Vector2.zero;
            footprintBlood = Vector2.zero;
            finaleUntil = 0f;
            railBlood = Vector2.zero;
            barrelHeat = 0f;
            nextBossBloodStain = 0f;
            automaticSmokePending = false;
        }

        private void Update()
        {
            TickBloodTrail();
            bool inDanger = playerHealth != null && playerHealth.Current == 1;
            if (inDanger != lowHealthVignette)
            {
                lowHealthVignette = inDanger;
                HitVignette.SetLowHealth(inDanger);
            }
            float dt = Time.deltaTime;
            barrelHeat = Mathf.MoveTowards(barrelHeat, 0f, dt * 0.75f);
            if (automaticSmokePending && Time.time - lastAutomaticShot >= 0.16f)
            {
                automaticSmokePending = false;
                MuzzleSmoke(lastMuzzle, lastShotDirection, 1, 0.96f + barrelHeat * 0.65f);
            }
            // Keep the decisive burst readable even while the rest of the room almost stops.
            float finaleDelta = Time.unscaledTimeAsDouble < finaleUntil ? Mathf.Max(dt, Time.unscaledDeltaTime * 0.55f) : dt;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var particle = active[i];
                float delta = particle.Unscaled ? Time.unscaledDeltaTime : particle.Finale ? finaleDelta : dt;
                particle.Age += delta;
                if (particle.Age < 0f)
                {
                    active[i] = particle;
                    continue;
                }
                float remaining = particle.Lifetime - particle.Age;
                if (remaining <= 0f)
                {
                    particle.Renderer.enabled = false;
                    available.Push(particle.Renderer);
                    active[i] = active[active.Count - 1];
                    active.RemoveAt(active.Count - 1);
                    continue;
                }

                particle.Renderer.enabled = true;
                float step = Mathf.Min(delta, particle.Age);
                MoveParticle(ref particle, step);
                if (particle.Grow > 0f) particle.Renderer.transform.localScale *= 1f + particle.Grow * dt;
                if (particle.ExpandTo > 0f)
                {
                    float t = particle.Gore == GoreVisual.WetBlood
                        ? Mathf.Clamp01(particle.Age / 0.55f) : particle.Age / particle.Lifetime;
                    particle.Renderer.transform.localScale = particle.InitialScale * Mathf.Lerp(1f, particle.ExpandTo, 1f - (1f - t) * (1f - t));
                }
                var color = particle.Color;
                color.a *= Mathf.Clamp01(remaining / particle.Fade);
                particle.Renderer.color = color;
                if (particle.Gore is GoreVisual.Rupture or GoreVisual.WetBlood && goreMaterial != null)
                {
                    float phase = particle.Gore == GoreVisual.Rupture
                        ? Mathf.Clamp01((particle.Age - (particle.Lifetime - 0.22f)) / 0.22f)
                        : Mathf.Clamp01(particle.Age / 2.4f);
                    GoreSurface.Draw(particle.Renderer, goreProperties, particle.Gore, phase, particle.Wound, particle.GoreStyle);
                }
                active[i] = particle;
            }
        }

        private static void MoveParticle(ref Particle particle, float dt)
        {
            var view = particle.Renderer.transform;
            Vector3 position = view.position + (Vector3)(particle.Velocity * dt);
            if (float.IsNegativeInfinity(particle.FloorY))
            {
                particle.Velocity *= Mathf.Max(0f, 1f - dt * 4f);
            }
            else
            {
                particle.Velocity.y -= 15f * dt;
                view.Rotate(0f, 0f, particle.Spin * dt);
                if (position.y <= particle.FloorY)
                {
                    position.y = particle.FloorY;
                    particle.Velocity = particle.Bounced ? Vector2.zero : new Vector2(particle.Velocity.x * 0.4f, 1.75f);
                    particle.Spin = particle.Bounced ? 0f : particle.Spin * 0.4f;
                    particle.Bounced = true;
                    particle.Renderer.sortingLayerName = "Decal";
                }
            }
            view.position = position;
        }

        private SpriteRenderer NewRenderer(string label)
        {
            var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(effectRoot, false);
            return renderer;
        }

        private static Quaternion Rotation(Vector2 direction) =>
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        private static Color StainPixel(int x, int y)
        {
            float dx = (x - 11.5f) / 11f;
            float dy = (y - 7.5f) / 6.8f;
            float scatter = ((x * 29 + y * 47 + x * y * 7) % 19) * 0.018f;
            float radius = dx * dx + dy * dy + scatter;
            if (radius > 0.95f && (radius > 1.34f || (x * 7 + y * 13) % 11 != 0)) return Color.clear;
            float shade = radius < 0.42f ? 0.56f + scatter : 0.82f + scatter * 0.5f;
            return new Color(shade, shade, shade, 0.95f);
        }

        private static Color BloodDropPixel(int x, int y)
        {
            float u = (x - 6.5f) / 6.5f;
            float v = (y - 4.5f) / 4.5f;
            float body = new Vector2((u - 0.20f) / 0.68f, v / 0.82f).sqrMagnitude;
            float tail = new Vector2((u + 0.36f) / 0.59f, (v + u * 0.11f) / 0.44f).sqrMagnitude;
            float edge = Mathf.Min(body, tail);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.73f, 1.04f, edge));
            float shade = Mathf.Clamp01(0.78f + v * 0.19f + u * 0.12f);
            return new Color(shade, shade, shade, alpha);
        }

        private static Color FlashPixel(int x, int y)
        {
            int d = Mathf.Abs(y - 7);
            if (x < 2 || d > Mathf.Max(1, 6 - Mathf.Abs(x - 6))
                && !(d <= 1 && x < 18) && !(d == 2 && x < 14)) return Color.clear;
            return Color.white;
        }

        private static readonly Color32 GunLight = new Color32(182, 178, 190, 255);
        private static readonly Color32 GunMid = new Color32(65, 61, 82, 255);
        private static readonly Color32 GunBodyLight = new Color32(149, 139, 163, 255);
        private static readonly Color32 GunBody = new Color32(49, 39, 56, 255);
        private static readonly Color32 GunGrip = new Color32(32, 25, 35, 255);
        private static readonly Color32 GunTip = new Color32(40, 34, 49, 255);

        // AR: 기존 기관총 그림.
        private static Color RiflePixel(int x, int y)
        {
            if (x >= 4 && x <= 21 && y >= 4 && y <= 6) return y == 6 ? GunLight : GunMid;
            if (x >= 2 && x <= 12 && y >= 3 && y <= 8) return y == 8 ? GunBodyLight : GunBody;
            if (x >= 7 && x <= 10 && y >= 1 && y <= 3) return GunGrip;
            if (x == 22 && y >= 3 && y <= 7) return GunTip;
            return Color.clear;
        }

        // 탄창: 세로로 긴 어두운 상자, 위쪽 끝에 놋쇠 탄 한 줄.
        private static Color MagazinePixel(int x, int y)
        {
            if (y == 7 && x >= 1 && x <= 3) return new Color32(232, 184, 82, 255);
            if (x == 0 || x == 4 || y == 0) return new Color32(28, 24, 30, 255);
            return x == 1 ? new Color32(120, 116, 128, 255) : new Color32(70, 66, 78, 255);
        }

        // 곰인형 앞발: 갈색 동그라미, 가운데 밝은 발바닥.
        private static Color PawPixel(int x, int y)
        {
            float dx = x - 3f, dy = y - 3f;
            float d = dx * dx + dy * dy;
            if (d > 10.5f) return Color.clear;
            if (d > 6.5f) return new Color32(58, 32, 22, 255);
            if (d < 2.5f) return new Color32(236, 190, 140, 255);
            return new Color32(150, 92, 52, 255);
        }

        // 기관총: 더 길고 두꺼운 총열, 아래 탄통.
        private static Color MachineGunPixel(int x, int y)
        {
            if (x >= 5 && x <= 25 && y >= 4 && y <= 7) return y == 7 ? GunLight : GunMid;
            if (x >= 1 && x <= 13 && y >= 3 && y <= 9) return y == 9 ? GunBodyLight : GunBody;
            if (x >= 8 && x <= 12 && y >= 0 && y <= 3) return new Color32(150, 112, 52, 255);
            if (x >= 3 && x <= 5 && y >= 1 && y <= 3) return GunGrip;
            if (x == 26 && y >= 3 && y <= 8) return GunTip;
            return Color.clear;
        }

        // 샷건: 짧고 굵은 쌍열.
        private static Color ShotgunPixel(int x, int y)
        {
            if (x >= 6 && x <= 18 && (y == 4 || y == 6)) return GunMid;
            if (x >= 6 && x <= 18 && (y == 5 || y == 7)) return GunLight;
            if (x >= 1 && x <= 9 && y >= 3 && y <= 8) return y == 8 ? new Color32(176, 120, 78, 255) : new Color32(110, 66, 40, 255);
            if (x >= 4 && x <= 6 && y >= 1 && y <= 3) return GunGrip;
            if (x == 19 && y >= 3 && y <= 8) return GunTip;
            return Color.clear;
        }

        // 바주카: 굵은 통, 앞쪽 탄두색 테.
        private static Color BazookaPixel(int x, int y)
        {
            if (x >= 2 && x <= 25 && y >= 4 && y <= 9)
            {
                if (x >= 22) return y >= 8 ? new Color32(170, 255, 150, 255) : new Color32(70, 150, 70, 255);
                return y >= 8 ? new Color32(124, 140, 104, 255) : y <= 4 ? new Color32(36, 46, 34, 255) : new Color32(74, 92, 66, 255);
            }
            if (x >= 9 && x <= 11 && y >= 1 && y <= 3) return GunGrip;
            if (x >= 14 && x <= 15 && y >= 2 && y <= 3) return GunGrip;
            if ((x == 0 || x == 1) && y >= 3 && y <= 10) return GunTip;
            if (x >= 26 && y >= 5 && y <= 8) return GunTip;
            return Color.clear;
        }

        // 원형 탄: 밝은 중심, 가장자리.
        private static Color BulletPixel(int x, int y)
        {
            float d = new Vector2(x - 3.5f, y - 3.5f).magnitude;
            if (d > 3.9f) return Color.clear;
            float shade = d < 1.8f ? 1f : 0.78f;
            return new Color(shade, shade, shade, 1f);
        }

        // 흙먼지 뭉치: 납작한 타원, 가운데가 진하고 가장자리가 성긴 픽셀.
        private static Color DustPixel(int x, int y)
        {
            float d = new Vector2((x - 4.5f) / 5f, (y - 3.5f) / 4f).magnitude;
            if (d > 1f) return Color.clear;
            if (d > 0.7f && (x + y) % 2 == 0) return Color.clear;
            float shade = d < 0.45f ? 1f : 0.85f;
            return new Color(shade, shade, shade, 1f);
        }

        // 폭발 원판: 가장자리가 부서진 원.
        private static Color BlastPixel(int x, int y)
        {
            float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16f;
            float scatter = ((x * 31 + y * 17 + x * y * 5) % 13) * 0.012f;
            if (d + scatter > 1f) return Color.clear;
            float alpha = d > 0.8f ? 1f : 0.55f + d * 0.4f;
            return new Color(1f, 1f, 1f, alpha);
        }

        private static Color RingPixel(int x, int y)
        {
            float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f;
            if (distance > 1f || distance < 0.86f) return Color.clear;
            if (distance < 0.92f && (x + y) % 2 == 0) return Color.clear;
            return new Color(1f, 1f, 1f, distance < 0.92f ? 0.45f : 1f);
        }

        private static Color TrackPixel(int x, int y)
        {
            if (y == 0 || y == 4) return x % 4 < 3 ? new Color(1f, 1f, 1f, 0.45f) : Color.clear;
            return x % 4 < 2 ? Color.white : new Color(1f, 1f, 1f, 0.18f);
        }

        private static Color WoodPixel(int x, int y) =>
            (y == 1 || y == 0 && x < 4 || y == 2 && x >= 2 && x < 5) ? Color.white : Color.clear;

        private static Color SpringPixel(int x, int y) =>
            y == 1 + Mathf.Abs(x % 4 - 2) || y == Mathf.Abs(x % 4 - 2) ? Color.white : Color.clear;

        private static Color ClothPixel(int x, int y) =>
            (x > 0 && x < 5 && y > 0 && y < 4 || x == 0 && y == 1 || x == 5 && y == 3) ? Color.white : Color.clear;

        private static Color ButtonPixel(int x, int y)
        {
            float distance = new Vector2(x - 3, y - 3).sqrMagnitude;
            if (distance > 11f) return Color.clear;
            return y == 3 && (x == 2 || x == 4) ? new Color(0.18f, 0.12f, 0.14f)
                : distance > 6f ? new Color(0.58f, 0.49f, 0.51f) : Color.white;
        }

        private static Color FootprintPixel(int x, int y)
        {
            Vector2 point = new Vector2(x, y);
            bool pad = new Vector2((x - 4.4f) / 3.5f, (y - 4f) / 2.55f).sqrMagnitude < 1f;
            bool toes = (point - new Vector2(8.7f, 1.5f)).sqrMagnitude < 1.45f
                || (point - new Vector2(10.1f, 4f)).sqrMagnitude < 1.55f
                || (point - new Vector2(8.7f, 6.4f)).sqrMagnitude < 1.45f;
            return pad || toes ? Color.white : Color.clear;
        }

        private static Color RecoilScuffPixel(int x, int y)
        {
            if (y == 3 || y == 4 && x % 5 != 0) return Color.white;
            if ((y == 1 || y == 5) && x % 4 != 0 || y == 2 && x % 3 != 0)
                return new Color(1f, 1f, 1f, 0.55f);
            return Color.clear;
        }

        private static Color CasingPixel(int x, int y) =>
            x == 4 && y == 2 ? Color.clear : new Color(y == 2 || x == 0 ? 1f : 0.62f, y == 2 ? 1f : 0.72f, 0.68f);

        private static Color GlowPixel(int x, int y)
        {
            float distance = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16f;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 1.8f);
            return new Color(1f, 1f, 1f, Mathf.Round(alpha * 9f) / 9f);
        }

        private static Sprite MakeSprite(int width, int height, System.Func<int, int, Color> paint,
            float pixelsPerUnit, Vector2 pivot)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, paint(x, y));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, pixelsPerUnit);
        }

        private static AudioClip MakeSound(string label, float duration, int seed, float bass, float decay)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(duration * rate)];
            var noise = new System.Random(seed);
            float previousNoise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float currentNoise = (float)noise.NextDouble() * 2f - 1f;
                float crack = (currentNoise - previousNoise * 0.65f) * Mathf.Exp(-t * decay * 2.2f);
                float thud = Mathf.Sin(2f * Mathf.PI * (bass * t + 3f * (1f - Mathf.Exp(-t * 12f))));
                samples[i] = Mathf.Clamp(crack * 0.58f + thud * Mathf.Exp(-t * decay) * 0.54f, -0.95f, 0.95f);
                previousNoise = currentNoise;
            }
            var clip = AudioClip.Create(label, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeReloadSound(string label, int seed, float duration,
            float frequency, float decay, float metalMix)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            var noise = new System.Random(seed);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / rate;
                float metal = Mathf.Sin(2f * Mathf.PI * frequency * time);
                float rattle = (float)noise.NextDouble() * 2f - 1f;
                float envelope = Mathf.Min(1f, time * 600f) * Mathf.Exp(-time * decay);
                samples[i] = Mathf.Lerp(rattle, metal, metalMix) * envelope;
            }
            var clip = AudioClip.Create(label, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (lowHealthVignette) HitVignette.SetLowHealth(false);
            if (weapon != null) Destroy(weapon.gameObject);
            if (reloadMagazine != null) Destroy(reloadMagazine.gameObject);
            if (reloadPaw != null) Destroy(reloadPaw.gameObject);
            if (effectRoot != null) Destroy(effectRoot.gameObject);
            Release(pixel);
            Release(splatter);
            Release(muzzle);
            foreach (var sprite in weaponSprites) Release(sprite);
            Release(bulletSprite);
            Release(blastSprite);
            Release(ringSprite);
            Release(trackSprite);
            Release(woodChip);
            Release(springChip);
            Release(clothChip);
            Release(stuffing);
            Release(button);
            Release(footprintSprite);
            Release(recoilScuffSprite);
            Release(casingSprite);
            Release(muzzleGlow);
            Release(magazineSprite);
            Release(pawSprite);
            Release(dustSprite);
            Destroy(blastClip);
            Destroy(fireClip);
            Destroy(reloadStartClip);
            Destroy(reloadCompleteClip);
            Destroy(deathClip);
            Destroy(soldierStepClip);
            Destroy(boxLandClip);
            Destroy(dollLandClip);
        }

        private static void Release(Sprite sprite)
        {
            if (sprite == null) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}

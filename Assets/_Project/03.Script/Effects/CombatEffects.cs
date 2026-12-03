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

        [Header("Camera shake")]
        [SerializeField, Min(0f)] private float shotShakeDistance = 0.035f;
        [SerializeField, Min(0.01f)] private float shotShakeDuration = 0.06f;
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

        [Header("Recoil dust (사격 반동으로 밀릴 때 발밑 흙먼지)")]
        [Tooltip("반동 속도가 이 값(유닛/초)보다 클 때만 먼지가 난다")]
        [SerializeField, Min(0f)] private float recoilDustMinSpeed = 1.5f;
        [Tooltip("밀려난 거리(화면 유닛)마다 먼지 한 무더기")]
        [SerializeField, Min(0.02f)] private float recoilDustSpacing = 0.12f;
        [SerializeField, Min(1)] private int recoilDustPerPuff = 2;
        [SerializeField, Min(0.05f)] private float recoilDustLifetime = 0.55f;
        [Tooltip("먼지 크기가 초당 커지는 비율")]
        [SerializeField, Min(0f)] private float recoilDustGrow = 2.2f;
        [SerializeField] private Color recoilDustColor = new Color32(196, 180, 160, 150);

        [Header("Explosion and rail effects")]
        [SerializeField, Min(0.05f)] private float blastRingDuration = 0.36f;
        [SerializeField, Min(0.05f)] private float blastSmokeDuration = 0.9f;
        [SerializeField, Min(0.02f)] private float railTrackHalfWidth = 0.29f;
        [SerializeField, Min(0.05f)] private float railTrackDuration = 1.45f;

        private static readonly Color32 BloodDark = new Color32(89, 8, 24, 255);
        private static readonly Color32 BloodRed = new Color32(185, 12, 42, 255);
        private static readonly Color32 BloodBright = new Color32(255, 61, 67, 255);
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
        }

        private readonly List<Particle> active = new List<Particle>(240);
        private readonly Stack<SpriteRenderer> available = new Stack<SpriteRenderer>();
        private Transform effectRoot;
        private SpriteRenderer weapon, reloadPaw, reloadMagazine;
        private Sprite pixel, splatter, muzzle, bulletSprite, blastSprite, ringSprite, trackSprite, magazineSprite, pawSprite, dustSprite;
        private Sprite woodChip, springChip, clothChip;
        private Sprite casingSprite, muzzleGlow;
        private Material defaultParticleMaterial, rippleMaterial;
        private float barrelHeat, nextCasing;
        private Vector2 lastMuzzle, lastShotDirection;
        private float lastAutomaticShot = float.NegativeInfinity;
        private bool automaticSmokePending;
        private Vector2 lastDustPoint;
        private bool dusting;
        private NightmareTeddy.Player.PlayerHealth playerHealth;
        private Vector2 lastTrailPoint;
        private bool trailing;
        private bool lowHealthVignette;
        private Sprite[] weaponSprites;
        private readonly Stack<SpriteRenderer> bulletPool = new Stack<SpriteRenderer>();
        private AudioSource audioSource;
        private AudioClip fireClip, reloadStartClip, reloadCompleteClip, deathClip, blastClip;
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
            muzzle = MakeSprite(19, 15, FlashPixel, 32f, new Vector2(0.2f, 0.5f));
            bulletSprite = MakeSprite(8, 8, BulletPixel, 8f, new Vector2(0.5f, 0.5f));
            blastSprite = MakeSprite(32, 32, BlastPixel, 16f, new Vector2(0.5f, 0.5f));
            ringSprite = MakeSprite(64, 64, RingPixel, 64f, new Vector2(0.5f, 0.5f));
            trackSprite = MakeSprite(12, 5, TrackPixel, 12f, new Vector2(0.5f, 0.5f));
            woodChip = MakeSprite(6, 3, WoodPixel, 6f, new Vector2(0.5f, 0.5f));
            springChip = MakeSprite(7, 5, SpringPixel, 7f, new Vector2(0.5f, 0.5f));
            clothChip = MakeSprite(6, 5, ClothPixel, 6f, new Vector2(0.5f, 0.5f));
            casingSprite = MakeSprite(5, 3, CasingPixel, 32f, new Vector2(0.5f, 0.5f));
            muzzleGlow = MakeSprite(32, 32, GlowPixel, 32f, new Vector2(0.5f, 0.5f));
            dustSprite = MakeSprite(10, 8, DustPixel, 32f, new Vector2(0.5f, 0.5f));
            weapon = NewRenderer("Player weapon");
            defaultParticleMaterial = weapon.sharedMaterial;
            rippleMaterial = Resources.Load<Material>("CombatGroundRipple");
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
        }

        public void PlayReload(bool completed)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(completed ? reloadCompleteClip : reloadStartClip, soundVolume);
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
                    size = new Vector2(1.42f, 1.65f);
                    tint = new Color32(255, 180, 83, 255);
                    duration = 0.095f;
                    motion = HitCameraShake.Motion.Kick;
                    for (int branch = -1; branch <= 1; branch += 2)
                        Emit(muzzle, muzzlePoint, Vector2.zero, new Vector2(1.14f, 0.67f), angle + branch * 24f,
                            tint, 0.075f, 0.058f, "Effects");
                    MuzzleSmoke(muzzlePoint, direction, 3, 1.8f);
                    EmitCasing(muzzlePoint, direction, true);
                    break;
                case WeaponKind.Bazooka:
                    size = new Vector2(2.2f, 2.05f);
                    tint = new Color32(255, 149, 69, 255);
                    duration = 0.12f;
                    motion = HitCameraShake.Motion.HeavyKick;
                    MuzzleSmoke(muzzlePoint, direction, 4, 2.05f);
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
                HitCameraShake.Motion.Kick => shotShakeDuration * 2.2f,
                HitCameraShake.Motion.HeavyKick => shotShakeDuration * 3f,
                _ => shotShakeDuration
            };
            PlayCameraShake(direction, shotShakeDistance * kick, shakeDuration, HitCameraShake.Priority.Shot, motion);
            Emit(muzzle, muzzlePoint, Vector2.zero, size, angle, tint, duration, duration * 0.72f, "Effects");
            Emit(muzzle, muzzlePoint, Vector2.zero, size * 0.55f, angle, Color.white, duration * 0.65f, duration * 0.5f, "Effects");
            tint.a = 150;
            Emit(muzzleGlow, muzzlePoint, Vector2.zero, size * 1.25f, 0f, tint, duration, duration, "Effects");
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

        internal void WallImpact(Vector2 point, Vector2 normal, bool heated = false)
        {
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
            audioSource.pitch = Random.Range(0.85f, 0.95f);
            audioSource.PlayOneShot(blastClip, soundVolume);
        }

        private void GroundWave(Vector2 foot, float radius, Color color, float seconds, float delay = 0f, bool refract = false)
        {
            var initialSize = new Vector2(1f, Direction8.GroundYScale) * (radius * 0.36f);
            Emit(ringSprite, foot, Vector2.zero, initialSize, 0f, color, seconds, seconds * 0.65f,
                "Decal", expandTo: 2f / 0.36f, delay: delay, material: refract ? rippleMaterial : null);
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
                Emit(trackSprite, contact, Vector2.zero, new Vector2(spacing * 1.03f, 0.22f),
                    angle, new Color32(116, 88, 93, 215), railTrackDuration, railTrackDuration * 0.55f, "Decal");
                Emit(dustSprite, contact, normal * side * 0.8f - direction * 0.45f + Vector2.up * 0.25f,
                    new Vector2(0.7f, 0.58f), angle, recoilDustColor, 0.35f, 0.27f, "Effects", expandTo: 1.8f);
            }
        }

        internal void RailShift(Vector2 foot, bool opening)
        {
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
                    Rotation(velocity).eulerAngles.z, recoilDustColor, 0.34f, 0.25f, "Effects", expandTo: 1.7f);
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

        internal void RoomClearWave(Vector2 foot) =>
            GroundWave(foot, 7.5f, new Color32(255, 224, 171, 185), 0.12f);

        internal void BossCrownFlash(Vector2 head) =>
            Emit(muzzleGlow, head, Vector2.zero, new Vector2(1.9f, 0.92f), 0f,
                new Color32(243, 192, 255, 235), 0.34f, 0.26f, "Effects", expandTo: 1.45f);

        internal void GateGlow(Vector2 gate) =>
            Emit(muzzleGlow, gate, Vector2.zero, new Vector2(4.5f, 1.8f), 0f,
                new Color32(255, 194, 113, 180), 1.8f, 0.95f, "Decal", expandTo: 1.6f);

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

        public void BossDefeatImpact()
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 2.6f, killShakeDuration * 2f, HitCameraShake.Priority.BossEvent);
            CameraZoomPunch.Play(0.1f, 0.66f);
        }

        internal void BossPhaseImpact(Vector2 foot, float radius)
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 1.5f, killShakeDuration * 1.7f, HitCameraShake.Priority.BossEvent);
            GroundWave(foot, radius, new Color32(166, 121, 255, 245), 0.53f, refract: true);
            GroundWave(foot, radius * 0.84f, new Color32(231, 194, 255, 190), 0.46f, 0.11f);
            Emit(blastSprite, foot, Vector2.zero, new Vector2(radius, radius * Direction8.GroundYScale), 0f,
                new Color32(125, 83, 237, 120), 0.51f, 0.42f, "Decal", expandTo: 1.6f);
            for (int i = 0; i < 14; i++)
            {
                float angle = i * Mathf.PI * 2f / 14f;
                Vector2 outward = Direction8.ToScreen(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                Vector2 velocity = outward * 4.5f + Vector2.up * 1.5f;
                Emit(pixel, foot + outward * 0.65f, velocity, new Vector2(0.21f, 0.055f),
                    Rotation(velocity).eulerAngles.z, new Color32(221, 164, 255, 230), 0.45f, 0.26f, "Effects");
            }
        }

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
            Emit(splatter, foot + offset, Vector2.zero, new Vector2(size, size * 0.7f), Random.Range(-30f, 30f),
                Random.value < 0.35f ? BloodDark : BloodRed, bloodTrailDuration + bloodTrailFade, bloodTrailFade, "Decal");
        }

        /// <summary>플레이어 사망 때 피격보다 진하고 긴 비네트.</summary>
        public void PlayerDeathVignette() => HitVignette.Play(deathVignetteIntensity, deathVignetteDuration);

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
            Emit(splatter, foot, Vector2.zero, new Vector2(size, size * 0.8f), Random.Range(-18f, 18f),
                BloodRed, stainDuration + stainFade, stainFade, "Decal");
            for (int i = 1; i < 4 * deathBurstMultiplier; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 1.05f;
                offset.y *= 0.5f;
                Emit(splatter, foot + offset, Vector2.zero, Vector2.one * Random.Range(0.35f, 0.95f),
                    Random.Range(-30f, 30f), i % 3 == 0 ? BloodRed : BloodDark,
                    stainDuration + stainFade, stainFade, "Decal");
            }

            int particles = (player ? 36 : 25) * deathBurstMultiplier;
            int heavyParticles = particles / 3;
            Vector2 burstOrigin = foot + Vector2.up * 0.25f;
            Spray(burstOrigin, Vector2.zero, particles - heavyParticles, 0.14f, 0.47f, 1.45f);
            Spray(burstOrigin, Vector2.up * 0.65f, heavyParticles, 0.25f, 0.58f, 1.15f);
            audioSource.pitch = player ? 0.75f : 1f;
            audioSource.PlayOneShot(deathClip, soundVolume * 0.85f);
        }

        /// <summary>
        /// 사격 반동으로 밀리는 동안 발밑에 흙먼지를 남긴다. 밀린 거리 recoilDustSpacing마다 한 무더기씩,
        /// 미끄러지는 반대쪽(앞)과 양옆으로 퍼지며 커졌다가 옅어진다. 매 프레임 PlayerController가 부른다.
        /// </summary>
        public void TickRecoilDust(Vector2 foot, Vector2 slideVelocity, bool canSlide, bool scrape = false)
        {
            float speed = slideVelocity.magnitude;
            if (!canSlide || speed < recoilDustMinSpeed)
            {
                dusting = false;
                return;
            }
            if (dusting && (foot - lastDustPoint).sqrMagnitude < recoilDustSpacing * recoilDustSpacing) return;
            dusting = true;
            lastDustPoint = foot;

            Vector2 slide = slideVelocity / speed;
            Vector2 side = new Vector2(-slide.y, slide.x);
            float strength = Mathf.Clamp01(speed / 12f);
            if (scrape)
            {
                float angle = Rotation(slide).eulerAngles.z;
                for (int i = -1; i <= 1; i += 2)
                    Emit(trackSprite, foot + side * (i * 0.18f), Vector2.zero, new Vector2(0.19f, 0.18f),
                        angle, new Color32(135, 110, 113, 170), 0.48f, 0.31f, "Decal");
            }
            for (int i = 0; i < recoilDustPerPuff; i++)
            {
                float sign = i % 2 == 0 ? 1f : -1f;
                Vector2 velocity = -slide * Random.Range(0.3f, 1.1f)
                    + side * (sign * Random.Range(0.6f, 1.6f) * (0.5f + strength))
                    + Vector2.up * Random.Range(0.15f, 0.5f);
                float size = Random.Range(0.7f, 1.1f) * (0.8f + strength * 0.6f);
                var color = recoilDustColor;
                color.a *= Random.Range(0.7f, 1f);
                Emit(dustSprite, foot + Random.insideUnitCircle * 0.06f, velocity, new Vector2(size, size),
                    0f, color, recoilDustLifetime * Random.Range(0.8f, 1.2f), recoilDustLifetime * 0.7f, "Effects",
                    recoilDustGrow);
            }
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

        private void Emit(Sprite sprite, Vector2 point, Vector2 velocity, Vector2 size,
            float angle, Color color, float lifetime, float fade, string layer, float grow = 0f,
            float expandTo = 0f, float delay = 0f, float floorY = float.NegativeInfinity, float lift = 0f, float spin = 0f,
            Material material = null)
        {
            var renderer = available.Count > 0 ? available.Pop() : NewRenderer("Combat particle");
            renderer.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            renderer.sortingLayerName = layer;
            renderer.sharedMaterial = material != null ? material : defaultParticleMaterial;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.enabled = delay <= 0f;
            active.Add(new Particle
            {
                Renderer = renderer, Velocity = velocity + Vector2.up * lift, Lifetime = lifetime, Fade = fade, Color = color, Grow = grow,
                Age = -delay, ExpandTo = expandTo, InitialScale = renderer.transform.localScale, FloorY = floorY, Spin = spin
            });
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
            barrelHeat = 0f;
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
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var particle = active[i];
                particle.Age += dt;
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
                float step = Mathf.Min(dt, particle.Age);
                MoveParticle(ref particle, step);
                if (particle.Grow > 0f) particle.Renderer.transform.localScale *= 1f + particle.Grow * dt;
                if (particle.ExpandTo > 0f)
                {
                    float t = particle.Age / particle.Lifetime;
                    particle.Renderer.transform.localScale = particle.InitialScale * Mathf.Lerp(1f, particle.ExpandTo, 1f - (1f - t) * (1f - t));
                }
                var color = particle.Color;
                color.a *= Mathf.Clamp01(remaining / particle.Fade);
                particle.Renderer.color = color;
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
        }

        private static void Release(Sprite sprite)
        {
            if (sprite == null) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}

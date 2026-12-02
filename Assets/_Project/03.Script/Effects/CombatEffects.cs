using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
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
            public Color Color;
        }

        private readonly List<Particle> active = new List<Particle>(240);
        private readonly Stack<SpriteRenderer> available = new Stack<SpriteRenderer>();
        private Transform effectRoot;
        private SpriteRenderer weapon, reloadPaw, reloadMagazine;
        private Sprite pixel, splatter, muzzle, bulletSprite, blastSprite, magazineSprite, pawSprite, dustSprite;
        private Vector2 lastDustPoint;
        private bool dusting;
        private NightmareTeddy.Player.PlayerHealth playerHealth;
        private Vector2 lastTrailPoint;
        private bool trailing;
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
            dustSprite = MakeSprite(10, 8, DustPixel, 32f, new Vector2(0.5f, 0.5f));
            weapon = NewRenderer("Player weapon");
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
            Emit(magazineSprite, point, velocity, Vector2.one, angle, Color.white, 0.55f, 0.25f, "Effects");
        }

        /// <summary>총구 섬광, 반동 화면 흔들림, 총성. kick은 무기별 세기 배율.</summary>
        public void Shot(Vector2 muzzlePoint, Vector2 direction, float kick)
        {
            PlayCameraShake(direction, shotShakeDistance * kick, shotShakeDuration * Mathf.Sqrt(kick),
                HitCameraShake.Priority.Shot);
            float angle = Rotation(direction).eulerAngles.z;
            float size = Mathf.Lerp(1f, kick, 0.5f);
            Emit(muzzle, muzzlePoint, Vector2.zero, Vector2.one * (1.3f * size), angle, Flash, 0.055f, 0.033f, "Effects");
            Emit(muzzle, muzzlePoint, Vector2.zero, Vector2.one * (0.75f * size), angle, Color.white, 0.038f, 0.025f, "Effects");
            audioSource.pitch = Random.Range(0.92f, 1.06f) / Mathf.Lerp(1f, kick, 0.25f);
            audioSource.PlayOneShot(fireClip, soundVolume);
        }

        /// <summary>탄이 적이나 벽에 닿은 지점의 불꽃. 적은 혈액 파티클이 따로 나오므로 작게.</summary>
        public void Impact(Vector2 point, Vector2 direction, bool wall)
        {
            float angle = Rotation(direction).eulerAngles.z;
            int sparks = wall ? 4 : 2;
            for (int i = 0; i < sparks; i++)
                Emit(pixel, point, -direction * Random.Range(0.5f, 2.7f) + Random.insideUnitCircle,
                    new Vector2(0.12f, 0.045f), angle, Flash, 0.12f, 0.09f, "Effects");
        }

        /// <summary>바주카 폭발. point는 탄 위치(화면), foot은 그 아래 바닥 지점, radius는 바닥 반지름.</summary>
        public void Explosion(Vector2 point, Vector2 foot, float radius)
        {
            PlayCameraShake(Vector2.up, killShakeDistance * 1.6f, killShakeDuration * 1.5f, HitCameraShake.Priority.Kill);
            var ring = new Vector2(radius, radius * Direction8.GroundYScale);
            Emit(blastSprite, foot, Vector2.zero, ring, 0f, new Color32(255, 140, 60, 200), 0.32f, 0.26f, "Effects");
            Emit(blastSprite, point, Vector2.zero, Vector2.one * (radius * 0.5f), 0f, Flash, 0.18f, 0.14f, "Effects");
            Emit(blastSprite, point, Vector2.zero, Vector2.one * (radius * 0.28f), 0f, Color.white, 0.1f, 0.08f, "Effects");
            for (int i = 0; i < 26; i++)
            {
                Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(2.5f, 9f) * radius * 0.5f;
                velocity.y *= 0.6f;
                Color color = i % 3 == 0 ? Color.white : i % 2 == 0 ? (Color)Flash : (Color)new Color32(255, 110, 50, 255);
                Emit(pixel, point, velocity, new Vector2(0.16f, 0.08f), Rotation(velocity).eulerAngles.z, color,
                    Random.Range(0.2f, 0.45f), 0.2f, "Effects");
            }
            Emit(splatter, foot, Vector2.zero, new Vector2(radius * 1.1f, radius * 0.7f), Random.Range(-18f, 18f),
                new Color32(38, 30, 34, 255), stainDuration + stainFade, stainFade, "Decal");
            audioSource.pitch = Random.Range(0.85f, 0.95f);
            audioSource.PlayOneShot(blastClip, soundVolume);
        }

        /// <summary>날아가는 탄 하나. diameter는 화면 유닛. 레이저는 1×1 픽셀을 BulletSimulator가 길이·두께로 늘린다.</summary>
        public SpriteRenderer AcquireBullet(float diameter, Color color, bool laser = false)
        {
            var renderer = bulletPool.Count > 0 ? bulletPool.Pop() : NewRenderer("Bullet");
            renderer.sprite = laser ? pixel : bulletSprite;
            renderer.sortingLayerName = "Effects";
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
            PlayCameraShake(Vector2.up, killShakeDistance * 2.6f, killShakeDuration * 2f, HitCameraShake.Priority.Kill);
            CameraZoomPunch.Play(0.1f, 0.66f);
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
            HitVignette.Play(hitVignetteIntensity, hitVignetteDuration);
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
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

        private void PlayCameraShake(Vector2 direction, float distance, float duration, HitCameraShake.Priority priority)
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
            cameraShake?.Play(direction, distance, duration, priority);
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
        public void TickRecoilDust(Vector2 foot, Vector2 slideVelocity, bool canSlide)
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
            float angle, Color color, float lifetime, float fade, string layer, float grow = 0f)
        {
            var renderer = available.Count > 0 ? available.Pop() : NewRenderer("Combat particle");
            renderer.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            renderer.sortingLayerName = layer;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.enabled = true;
            active.Add(new Particle
            {
                Renderer = renderer, Velocity = velocity, Lifetime = lifetime, Fade = fade, Color = color, Grow = grow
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
        }

        private void Update()
        {
            TickBloodTrail();
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var particle = active[i];
                particle.Age += dt;
                float remaining = particle.Lifetime - particle.Age;
                if (remaining <= 0f)
                {
                    particle.Renderer.enabled = false;
                    available.Push(particle.Renderer);
                    active[i] = active[active.Count - 1];
                    active.RemoveAt(active.Count - 1);
                    continue;
                }

                particle.Renderer.transform.position += (Vector3)(particle.Velocity * dt);
                particle.Velocity *= Mathf.Max(0f, 1f - dt * 4f);
                if (particle.Grow > 0f) particle.Renderer.transform.localScale *= 1f + particle.Grow * dt;
                var color = particle.Color;
                color.a *= Mathf.Clamp01(remaining / particle.Fade);
                particle.Renderer.color = color;
                active[i] = particle;
            }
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

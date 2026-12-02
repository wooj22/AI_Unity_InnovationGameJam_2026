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
            public Color Color;
        }

        private readonly List<Particle> active = new List<Particle>(240);
        private readonly Stack<SpriteRenderer> available = new Stack<SpriteRenderer>();
        private Transform effectRoot;
        private SpriteRenderer weapon;
        private Sprite pixel, splatter, muzzle, bulletSprite, blastSprite;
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
            weapon.sortingOrder = behindActor ? -1 : 1;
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

        /// <summary>날아가는 원형 탄 하나. diameter는 화면 유닛.</summary>
        public SpriteRenderer AcquireBullet(float diameter, Color color)
        {
            var renderer = bulletPool.Count > 0 ? bulletPool.Pop() : NewRenderer("Bullet");
            renderer.sprite = bulletSprite;
            renderer.sortingLayerName = "Effects";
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
            float angle, Color color, float lifetime, float fade, string layer)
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
                Renderer = renderer, Velocity = velocity, Lifetime = lifetime, Fade = fade, Color = color
            });
        }

        private void Update()
        {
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
            if (effectRoot != null) Destroy(effectRoot.gameObject);
            Release(pixel);
            Release(splatter);
            Release(muzzle);
            foreach (var sprite in weaponSprites) Release(sprite);
            Release(bulletSprite);
            Release(blastSprite);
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

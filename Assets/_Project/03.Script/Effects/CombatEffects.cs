using System.Collections.Generic;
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
        private static readonly Color32 Tracer = new Color32(255, 236, 175, 255);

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
        private Sprite pixel, splatter, muzzle, weaponSprite;
        private AudioSource audioSource;
        private AudioClip fireClip, reloadStartClip, reloadCompleteClip, deathClip;
        private HitCameraShake cameraShake;

        public Sprite WeaponSprite => weaponSprite;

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
            weapon = NewRenderer("Machine gun");
            weaponSprite = MakeSprite(23, 10, WeaponPixel, 32f, new Vector2(0.25f, 0.55f));
            weapon.sprite = weaponSprite;
            weapon.sortingLayerName = "Actors";
            weapon.enabled = false;
            fireClip = MakeSound("Gunshot", 0.12f, 81, 112f, 34f);
            reloadStartClip = MakeReloadSound("Reload start", 53, 0.18f, 310f, 36f, 0.45f);
            reloadCompleteClip = MakeReloadSound("Reload complete", 83, 0.10f, 940f, 65f, 0.76f);
            deathClip = MakeSound("Death impact", 0.2f, 42, 58f, 20f);
        }

        public void PlayReload(bool completed)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(completed ? reloadCompleteClip : reloadStartClip, soundVolume);
        }

        public void ShowWeapon(Vector2 point, Vector2 direction, bool visible, bool behindActor)
        {
            weapon.enabled = visible;
            if (!visible) return;
            weapon.transform.SetPositionAndRotation(point, Rotation(direction));
            weapon.flipY = direction.x < 0f;
            weapon.sortingOrder = behindActor ? -1 : 1;
        }

        public void Shot(Vector2 origin, Vector2 end, Vector2 direction, bool wallHit)
        {
            PlayCameraShake(direction, shotShakeDistance, shotShakeDuration, HitCameraShake.Priority.Shot);
            float angle = Rotation(direction).eulerAngles.z;
            Emit(muzzle, origin, Vector2.zero, new Vector2(1.3f, 1.3f), angle, Flash, 0.055f, 0.033f, "Effects");
            Emit(muzzle, origin, Vector2.zero, Vector2.one * 0.75f, angle, Color.white, 0.038f, 0.025f, "Effects");
            float distance = Vector2.Distance(origin, end);
            if (distance > 0.01f)
            {
                Emit(pixel, (origin + end) * 0.5f, Vector2.zero, new Vector2(distance, 0.035f), angle,
                    Tracer, 0.065f, 0.055f, "Effects");
            }

            if (wallHit)
            {
                for (int i = 0; i < 4; i++)
                    Emit(pixel, end, -direction * Random.Range(0.5f, 2.7f) + Random.insideUnitCircle,
                        new Vector2(0.12f, 0.045f), angle, Flash, 0.12f, 0.09f, "Effects");
            }
            audioSource.pitch = Random.Range(0.92f, 1.06f);
            audioSource.PlayOneShot(fireClip, soundVolume);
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

        private static Color WeaponPixel(int x, int y)
        {
            if (x >= 4 && x <= 21 && y >= 4 && y <= 6)
                return y == 6 ? new Color32(182, 178, 190, 255) : new Color32(65, 61, 82, 255);
            if (x >= 2 && x <= 12 && y >= 3 && y <= 8)
                return y == 8 ? new Color32(149, 139, 163, 255) : new Color32(49, 39, 56, 255);
            if (x >= 7 && x <= 10 && y >= 1 && y <= 3) return new Color32(32, 25, 35, 255);
            if (x == 22 && y >= 3 && y <= 7) return new Color32(40, 34, 49, 255);
            return Color.clear;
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
            Release(weaponSprite);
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

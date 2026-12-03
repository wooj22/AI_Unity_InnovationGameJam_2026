using UnityEngine;

namespace NightmareTeddy.Effects
{
    internal static class BossPatternEffects
    {
        private static Sprite puff;

        private static SpriteRenderer MakeRenderer(Transform parent, string name, Sprite sprite, string layer)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(parent, false);
            view.sprite = sprite;
            view.sortingLayerName = layer;
            return view;
        }

        private static Sprite Puff()
        {
            if (puff != null) return puff;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Boss pattern puff"
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = (new Vector2(x, y) + Vector2.one * 0.5f) / (size * 0.5f) - Vector2.one;
                float angle = Mathf.Atan2(p.y, p.x);
                float edge = 0.86f + 0.07f * Mathf.Cos(5f * angle) + 0.04f * Mathf.Sin(9f * angle);
                float d = p.magnitude / edge;
                float alpha = d < 0.76f ? 1f : d < 0.9f ? 0.78f : d < 1f ? 0.42f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply(false, true);
            puff = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return puff;
        }

        internal sealed class Smoke
        {
            private readonly GameObject root;
            private readonly SpriteRenderer[] clouds;
            private readonly Color dark;
            private readonly Color bright;
            private bool grounded;

            public Smoke(Transform owner, bool summoning = false)
            {
                dark = summoning ? new Color(0.065f, 0.035f, 0.085f) : new Color(0.12f, 0.08f, 0.18f);
                bright = summoning ? new Color(0.26f, 0.16f, 0.31f) : new Color(0.57f, 0.39f, 0.68f);
                root = new GameObject(summoning ? "Summon smoke" : "Teleport smoke");
                root.transform.SetParent(owner, false);
                clouds = new SpriteRenderer[summoning ? 8 : 26];
                home = new Vector2[clouds.Length];
                drift = new Vector2[clouds.Length];
                seed = new float[clouds.Length];
                size = new float[clouds.Length];
                for (int i = 0; i < clouds.Length; i++)
                {
                    var cloud = MakeRenderer(root.transform, "Smoke puff", Puff(), "Effects");
                    cloud.sortingOrder = i;
                    cloud.enabled = false;
                    clouds[i] = cloud;

                    // Stratified up the body so the whole silhouette is covered, narrower toward the crown.
                    float rise = (i + Hash(i, 1)) / clouds.Length;
                    float side = Hash(i, 2) - 0.5f;
                    home[i] = new Vector2(side * 1.4f * (1f - 0.35f * rise), 0.08f + 0.9f * rise);
                    drift[i] = new Vector2(side * 2f + (Hash(i, 3) - 0.5f) * 0.6f, 0.35f + 0.5f * Hash(i, 4));
                    seed[i] = Hash(i, 5);
                    size[i] = 0.75f + 0.5f * Hash(i, 6);
                }
            }

            private readonly Vector2[] home, drift;
            private readonly float[] seed, size;

            private static float Hash(int i, int k)
            {
                float v = Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f;
                return v - Mathf.Floor(v);
            }

            private static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));

            private Vector2 Gathered(int i, float height, float turn) =>
                new Vector2(0f, height * 0.45f) + new Vector2(Mathf.Cos(i * 2.4f + turn), Mathf.Sin(i * 2.4f + turn) * 0.7f) * 0.3f;

            private void SetPuff(int i, Vector2 local, float scale, float opacity, float spin)
            {
                var cloud = clouds[i];
                cloud.transform.localPosition = local;
                cloud.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f + spin * (i % 2 == 0 ? 1f : -1f));
                cloud.transform.localScale = Vector3.one * scale;
                Color color = Color.Lerp(dark, bright, seed[i] * 0.6f + home[i].y * 0.4f);
                color.a = Mathf.Clamp01(opacity);
                cloud.color = color;
                cloud.enabled = opacity > 0.01f;
            }

            /// <summary>Teleport step 1: the body bursts into puffs that billow out and up, then draw into one knot.</summary>
            public void Dissolve(Vector2 foot, float height, float t)
            {
                root.transform.position = foot;
                root.transform.localScale = Vector3.one;
                float gather = Smooth(0.68f, 1f, t);
                for (int i = 0; i < clouds.Length; i++)
                {
                    float u = Mathf.Clamp01((t - seed[i] * 0.3f) / 0.6f);
                    float g = 1f - (1f - u) * (1f - u) * (1f - u);
                    Vector2 spread = new Vector2(home[i].x, home[i].y * height) + drift[i] * (0.9f * g);
                    Vector2 local = Vector2.Lerp(spread, Gathered(i, height, t * 6f), gather);
                    float scale = size[i] * Mathf.Lerp(0.25f, 1.15f, g) * Mathf.Lerp(1f, 0.55f, gather);
                    SetPuff(i, local, scale, Smooth(0f, 0.25f, u) * 0.9f, t * 90f);
                }
            }

            /// <summary>Teleport step 2: the knot flies along an arc, its tail stretching mid-flight.</summary>
            public void Travel(Vector2 from, Vector2 to, float height, float t)
            {
                Vector2 Path(float p) => Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, p)) + Vector2.up * (Mathf.Sin(p * Mathf.PI) * 0.65f);
                Vector2 head = Path(t);
                root.transform.position = head;
                float stretch = Mathf.Sin(t * Mathf.PI);
                for (int i = 0; i < clouds.Length; i++)
                {
                    float lag = seed[i] * 0.38f * stretch;
                    Vector2 local = Path(Mathf.Clamp01(t - lag)) - head + Gathered(i, height, 6f + t * 8f);
                    SetPuff(i, local, size[i] * 0.55f * (1f - lag * 1.1f), 0.9f * (1f - lag), 90f + t * 140f);
                }
            }

            /// <summary>Teleport step 3: the knot unfolds into the body's shape, then blooms outward and fades.</summary>
            public void Reform(Vector2 foot, float height, float t)
            {
                root.transform.position = foot;
                float come = Smooth(0f, 0.45f, t);
                float burst = Smooth(0.3f, 1f, t);
                for (int i = 0; i < clouds.Length; i++)
                {
                    Vector2 body = new Vector2(home[i].x, home[i].y * height);
                    Vector2 local = Vector2.Lerp(Gathered(i, height, 14f + t * 4f), body, come) + drift[i] * (1.3f * burst);
                    float scale = size[i] * Mathf.Lerp(0.55f, 1.2f, come) * (1f + 0.4f * burst);
                    SetPuff(i, local, scale, 0.9f * (1f - Smooth(0.45f, 1f, t)), 230f + t * 60f);
                }
            }

            public void Draw(Vector2 position, float spread, float size, float opacity, float swirl, float flatten = 1f)
            {
                root.transform.position = position;
                root.transform.localScale = new Vector3(1f, flatten, 1f);
                bool onFloor = flatten < 0.46f;
                for (int i = 0; i < clouds.Length; i++)
                {
                    float angle = i * 2.399963f + swirl;
                    float radius = Mathf.Sqrt((i + 0.5f) / clouds.Length) * spread;
                    var cloud = clouds[i];
                    cloud.transform.localPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.74f) * radius;
                    cloud.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f + swirl * 25f);
                    cloud.transform.localScale = Vector3.one * (size * (0.72f + 0.13f * (i % 5)));
                    if (onFloor != grounded)
                    {
                        cloud.sortingLayerName = onFloor ? "Decal" : "Effects";
                        cloud.sortingOrder = onFloor ? 990 + i : i;
                    }
                    Color color = Color.Lerp(dark, bright, (i % 5) * 0.25f);
                    if (onFloor) color = Color.Lerp(color, Color.black, 0.65f);
                    color.a = opacity * 0.82f;
                    cloud.color = color;
                    cloud.enabled = opacity > 0f;
                }
                grounded = onFloor;
            }

            public void Finish()
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
        }
    }
}

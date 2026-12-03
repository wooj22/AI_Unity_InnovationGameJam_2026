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

            public Smoke(Transform owner, bool enraged = false, bool summoning = false)
            {
                dark = summoning ? new Color(0.065f, 0.035f, 0.085f) : new Color(0.12f, 0.08f, 0.18f);
                bright = summoning ? new Color(0.26f, 0.16f, 0.31f)
                    : enraged ? new Color(0.76f, 0.47f, 0.94f) : new Color(0.57f, 0.39f, 0.68f);
                root = new GameObject(summoning ? "Summon smoke" : "Teleport smoke");
                root.transform.SetParent(owner, false);
                clouds = new SpriteRenderer[summoning ? 8 : 16];
                for (int i = 0; i < clouds.Length; i++)
                {
                    var cloud = MakeRenderer(root.transform, "Smoke puff", Puff(), "Effects");
                    cloud.sortingOrder = i;
                    cloud.enabled = false;
                    clouds[i] = cloud;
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

using UnityEngine;
using UnityEngine.Rendering;

namespace NightmareTeddy.Effects
{
    internal static class BossPatternEffects
    {
        private static Sprite puff, mask, cracks;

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

        private static Sprite Cracks()
        {
            if (cracks != null) return cracks;
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Summon cracks",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = (new Vector2(x, y) + Vector2.one * 0.5f) / (size * 0.5f) - Vector2.one;
                float radius = point.magnitude;
                float angle = Mathf.Atan2(point.y, point.x);
                float branch = Mathf.Sin(angle * 9f + Mathf.Sin(radius * 26f) * 0.5f);
                float length = 0.8f + Mathf.Sin(angle * 4f + 0.7f) * 0.16f;
                float alpha = radius > 0.37f && radius < length && Mathf.Abs(branch) < 0.2f ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply(false, true);
            cracks = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return cracks;
        }

        internal sealed class Emergence
        {
            private readonly GameObject root;
            private readonly SpriteRenderer source, rising, pit, rim, cracksView;
            private readonly SpriteRenderer[] embers = new SpriteRenderer[6];
            private readonly Transform opening;
            private readonly float width;
            private readonly Color magic;

            public Emergence(Transform owner, SpriteRenderer source, float width, bool enraged)
            {
                this.source = source;
                this.width = width;
                root = new GameObject("Summon pit");
                root.transform.SetParent(owner, false);

                rim = MakeRenderer(root.transform, "Pit rim", Puff(), "Decal");
                pit = MakeRenderer(root.transform, "Pit interior", Puff(), "Decal");
                cracksView = MakeRenderer(root.transform, "Violet floor cracks", Cracks(), "Decal");
                cracksView.sortingOrder = 996;
                rim.sortingOrder = 997;
                pit.sortingOrder = 998;
                rim.color = enraged ? new Color(0.70f, 0.36f, 0.92f) : new Color(0.28f, 0.12f, 0.37f);
                pit.color = new Color(0.015f, 0.008f, 0.022f);
                magic = enraged ? new Color(0.9f, 0.56f, 1f) : new Color(0.66f, 0.33f, 0.88f);
                for (int i = 0; i < embers.Length; i++)
                    embers[i] = MakeRenderer(root.transform, "Summoning ember", Puff(), "Effects");

                // The mask belongs to this sorting group, so it only clips the emerging sprite.
                var group = new GameObject("Emerging silhouette").AddComponent<SortingGroup>();
                group.transform.SetParent(root.transform, false);
                group.sortingLayerID = source.sortingLayerID;
                group.sortingOrder = source.sortingOrder;
                if (mask == null)
                {
                    var white = Texture2D.whiteTexture;
                    mask = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                        new Vector2(0.5f, 0f), white.width, 0, SpriteMeshType.FullRect);
                }
                var spriteMask = new GameObject("Floor clip").AddComponent<SpriteMask>();
                spriteMask.transform.SetParent(group.transform, false);
                spriteMask.sprite = mask;
                opening = spriteMask.transform;
                rising = MakeRenderer(group.transform, "Rising monster", source.sprite, "Default");
                rising.sharedMaterial = source.sharedMaterial;
                rising.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                source.enabled = false;
                Draw(0f);
            }

            public void Draw(float progress)
            {
                float open = Mathf.SmoothStep(0f, 1f, progress / 0.22f);
                float close = Mathf.SmoothStep(1f, 0f, (progress - 0.78f) / 0.22f);
                float size = width * open * close;
                rim.transform.localScale = new Vector3(size, size * 0.46f, 1f);
                pit.transform.localScale = new Vector3(size * 0.88f, size * 0.36f, 1f);
                cracksView.transform.localScale = new Vector3(size * 1.75f, size * 0.82f, 1f);
                Color crackColor = magic;
                crackColor.a = open * close * 0.72f;
                cracksView.color = crackColor;
                for (int i = 0; i < embers.Length; i++)
                {
                    float flight = Mathf.Clamp01((progress - 0.07f - i * 0.038f) / 0.48f);
                    float angle = i * 2.399963f;
                    var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.45f) * (size * (0.43f + flight * 0.24f));
                    embers[i].transform.localPosition = offset + Vector2.up * (flight * 0.62f);
                    embers[i].transform.localScale = new Vector3(0.063f, 0.12f, 1f);
                    Color emberColor = magic;
                    emberColor.a = Mathf.Sin(flight * Mathf.PI) * 0.9f;
                    embers[i].color = emberColor;
                }

                rising.sprite = source.sprite;
                rising.flipX = source.flipX;
                rising.color = source.color;
                if (source.sprite == null) return;
                Vector3 scale = source.transform.lossyScale;
                Vector3 ownerScale = root.transform.lossyScale;
                rising.transform.localScale = new Vector3(scale.x / ownerScale.x, scale.y / ownerScale.y, 1f);
                Vector3 local = root.transform.InverseTransformPoint(source.transform.position);
                var bounds = source.sprite.bounds;
                float fullHeight = bounds.size.y * Mathf.Abs(rising.transform.localScale.y);
                float spriteBottom = local.y + bounds.min.y * rising.transform.localScale.y;
                // Clip at the front lip while rising. Uncover the sprite's lower pixels as the pit closes.
                float lip = -width * 0.12f;
                float surface = Mathf.Lerp(lip, Mathf.Min(lip, spriteBottom), 1f - close);
                opening.localPosition = new Vector3(local.x, surface, 0f);
                opening.localScale = Vector3.one * Mathf.Max(4f, fullHeight * 2f);
                float lift = Mathf.SmoothStep(0f, 1f, (progress - 0.18f) / 0.62f);
                local.y -= fullHeight * (1f - lift);
                rising.transform.localPosition = local;
                rising.enabled = progress > 0.18f;
            }

            public void Finish()
            {
                root.SetActive(false);
                source.enabled = true;
                Object.Destroy(root);
            }
        }

        internal sealed class Smoke
        {
            private readonly GameObject root;
            private readonly SpriteRenderer[] clouds = new SpriteRenderer[16];
            private readonly Color bright;

            public Smoke(Transform owner, bool enraged = false)
            {
                bright = enraged ? new Color(0.76f, 0.47f, 0.94f) : new Color(0.57f, 0.39f, 0.68f);
                root = new GameObject("Teleport smoke");
                root.transform.SetParent(owner, false);
                for (int i = 0; i < clouds.Length; i++)
                    clouds[i] = MakeRenderer(root.transform, "Smoke puff", Puff(), "Effects");
            }

            public void Draw(Vector2 position, float spread, float size, float opacity, float swirl)
            {
                root.transform.position = position;
                for (int i = 0; i < clouds.Length; i++)
                {
                    float angle = i * 2.399963f + swirl;
                    float radius = Mathf.Sqrt((i + 0.5f) / clouds.Length) * spread;
                    var cloud = clouds[i];
                    cloud.transform.localPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.74f) * radius;
                    cloud.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f + swirl * 25f);
                    cloud.transform.localScale = Vector3.one * (size * (0.72f + 0.13f * (i % 5)));
                    cloud.sortingOrder = i;
                    Color color = Color.Lerp(new Color(0.12f, 0.08f, 0.18f), bright, (i % 5) * 0.25f);
                    color.a = opacity * 0.82f;
                    cloud.color = color;
                }
            }

            public void Finish()
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
        }
    }
}

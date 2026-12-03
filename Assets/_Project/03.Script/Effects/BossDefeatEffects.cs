using NightmareTeddy.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    internal sealed class BossDefeatEffects
    {
        internal const float BurstAt = 0.56f;
        private const int ShardCount = 42;
        private static readonly Color Gold = new Color32(255, 189, 91, 255);
        private static readonly Color PaleGold = new Color32(255, 239, 189, 255);
        private static readonly Color Purple = new Color32(163, 83, 223, 255);
        private static Sprite ringSprite, glowSprite, shardSprite, crownSprite;

        private readonly Transform owner;
        private readonly GameObject root;
        private readonly SpriteRenderer actor, crown, glow;
        private readonly SpriteRenderer[] rings = new SpriteRenderer[2];
        private readonly SpriteRenderer[] shards = new SpriteRenderer[ShardCount];
        private readonly BossPatternEffects.Smoke smoke;
        private bool crownLanded;
        private readonly Vector3 actorPosition, actorScale;
        private readonly Quaternion actorRotation;
        private readonly Vector2 foot, head;
        private readonly Color actorColor;
        private readonly float fallSign;
        private readonly CinemachineCamera camera;
        private readonly Transform formerTarget, focus;
        private readonly Vector3 focusStart;

        public BossDefeatEffects(Transform owner, SpriteRenderer actor, Vector2 hitDirection)
        {
            this.owner = owner;
            this.actor = actor;
            foot = owner.position;
            head = new Vector2(actor.bounds.center.x, actor.bounds.max.y - 0.3f);
            actorPosition = actor.transform.localPosition;
            actorScale = actor.transform.localScale;
            actorRotation = actor.transform.localRotation;
            actorColor = actor.color;
            fallSign = hitDirection.x < 0f ? -1f : 1f;

            root = new GameObject("Nightmare collapse");
            root.transform.SetParent(owner, false);
            glow = Make("Fracture light", GlowSprite(), "Effects", 16);
            rings[0] = Make("Gold shockwave", RingSprite(), "Decal", 1010);
            rings[1] = Make("Violet shockwave", RingSprite(), "Decal", 1011);
            for (int i = 0; i < shards.Length; i++)
                shards[i] = Make("Nightmare shard", ShardSprite(), "Effects", i % 8 + 20);
            crown = Make("Fallen crown", CrownSprite(), "Effects", 32);
            smoke = new BossPatternEffects.Smoke(root.transform);

            var main = Camera.main;
            if (main != null && main.TryGetComponent<CinemachineBrain>(out var brain)
                && brain.ActiveVirtualCamera is CinemachineCamera liveCamera && liveCamera.Follow != null)
            {
                camera = liveCamera;
                formerTarget = camera.Follow;
                focusStart = formerTarget.position;
                focus = new GameObject("Boss defeat camera focus").transform;
                focus.SetParent(root.transform, true);
                focus.position = focusStart;
                camera.Follow = focus;
            }
            Draw(0f);
        }

        public void Draw(float progress)
        {
            if (focus != null)
            {
                Vector2 frameCenter = Vector2.Lerp(foot, head, 0.45f);
                focus.position = Vector3.Lerp(focusStart, frameCenter, Mathf.SmoothStep(0f, 1f, progress / 0.21f));
            }

            float fall = Mathf.SmoothStep(0f, 1f, (progress - 0.19f) / (BurstAt - 0.19f));
            float shake = Mathf.Sin(progress * 153f) * (1f - fall);
            actor.transform.localPosition = actorPosition + new Vector3(fallSign * fall * 0.34f + shake * 0.05f, fall * 0.08f);
            actor.transform.localRotation = actorRotation * Quaternion.Euler(0f, 0f, -fallSign * fall * 63f + shake * 2f);
            actor.transform.localScale = Vector3.Scale(actorScale, new Vector3(1f + fall * 0.15f, 1f - fall * 0.26f, 1f));
            actor.color = Color.Lerp(actorColor, Purple, Mathf.Max(fall * 0.7f, Mathf.Pow(0.5f + shake * 0.5f, 5f) * 0.72f));
            actor.enabled = progress < BurstAt;

            float burst = Mathf.Clamp01((progress - BurstAt) / (1f - BurstAt));
            Vector2 core = Vector2.Lerp(head, foot + Vector2.up * 0.48f, fall * 0.88f);
            float buildup = Mathf.Sin(Mathf.Clamp01(progress / BurstAt) * Mathf.PI * 0.5f);
            float opacity = progress < BurstAt ? buildup * 0.54f : 0.8f * (1f - burst);
            smoke.Draw(core, Mathf.Lerp(0.42f, 2.5f, burst), Mathf.Lerp(0.48f, 1.26f, burst), opacity, progress * 8f);
            float flare = progress < BurstAt ? buildup * buildup * 0.6f : Mathf.Pow(1f - burst, 4f);
            Place(glow, core, Vector2.one * (1.05f + 4.7f * burst + flare * 1.55f),
                progress < BurstAt ? Purple : PaleGold, flare * 0.9f);
            DrawRing(rings[0], burst, Gold);
            DrawRing(rings[1], Mathf.Clamp01((burst - 0.14f) / 0.86f), Purple);

            for (int i = 0; i < shards.Length; i++)
            {
                float angle = i * 2.399963f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = 1.35f + (i % 11) * 0.35f;
                float delay = 0.10f + (i % 9) * 0.051f;
                float flight = Mathf.SmoothStep(0f, 1f, burst);
                Color color = i % 5 == 0 ? PaleGold : i % 3 == 0 ? Purple : Gold;
                float alpha = progress < BurstAt
                    ? Mathf.Clamp01((progress - delay) * 12f) * (1f - fall * 0.6f) : Mathf.Pow(1f - burst, 1.35f);
                Vector2 point = progress < BurstAt
                    ? core + direction * (0.48f + (i % 6) * 0.19f) + Vector2.up * (progress - delay) * 1.5f
                    : core + direction * (0.16f + speed * flight) - Vector2.up * (burst * burst * 1.35f);
                float size = 0.08f + (i % 7) * 0.023f;
                Place(shards[i], point, new Vector2(size * 2.6f, size), color, alpha);
                shards[i].transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + flight * 65f);
            }

            float toss = Mathf.Clamp01((progress - BurstAt) / 0.4f);
            float flightProgress = Mathf.Clamp01(toss / 0.76f);
            float hop = Mathf.Clamp01((toss - 0.76f) / 0.24f);
            float height = Mathf.Sin(Mathf.PI * flightProgress) * 1.18f + Mathf.Sin(Mathf.PI * hop) * 0.22f;
            Vector2 rest = foot + new Vector2(fallSign * 1.57f, 0.05f);
            Vector2 crownPoint = new Vector2(Mathf.Lerp(head.x, rest.x, toss), Mathf.Lerp(head.y, rest.y, flightProgress));
            Place(crown, crownPoint + Vector2.up * height,
                new Vector2(0.88f, 0.46f), Color.white, progress >= BurstAt ? 1f : 0f);
            crown.transform.localRotation = Quaternion.Euler(0f, 0f, -fallSign * toss * 385f);
            if (toss >= 0.76f && !crownLanded)
            {
                // 왕관이 바닥에 처음 닿는 순간.
                crownLanded = true;
                GameAudio.Play(Sfx.CrownDrop);
            }
            if (toss >= 0.76f)
                Place(glow, rest + Vector2.up * 0.12f, Vector2.one * 0.72f, PaleGold, 0.5f * (1f - hop));
        }

        public void Finish(bool leaveCrown)
        {
            if (camera != null && camera.Follow == focus) camera.Follow = formerTarget;
            if (root == null) return;
            actor.transform.SetLocalPositionAndRotation(actorPosition, actorRotation);
            actor.transform.localScale = actorScale;
            actor.color = actorColor;
            if (leaveCrown)
            {
                crown.transform.SetParent(owner, true);
                crown.sortingLayerName = "Decal";
                crown.sortingOrder = 1005;
            }
            smoke.Finish();
            root.SetActive(false);
            Object.Destroy(root);
        }

        private SpriteRenderer Make(string name, Sprite sprite, string layer, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root.transform, false);
            renderer.sprite = sprite;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void DrawRing(SpriteRenderer renderer, float time, Color color)
        {
            float width = 1f + Mathf.Sqrt(time) * 8.5f;
            Place(renderer, foot, new Vector2(width, width * 0.49f), color,
                time > 0f ? (1f - time) * Mathf.Min(1f, time * 20f) : 0f);
        }

        private static void Place(SpriteRenderer renderer, Vector2 point, Vector2 scale, Color color, float alpha)
        {
            renderer.enabled = alpha > 0.01f;
            if (!renderer.enabled) return;
            renderer.transform.position = point;
            renderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            color.a = alpha;
            renderer.color = color;
        }

        private static Sprite RingSprite() => ringSprite != null ? ringSprite : ringSprite = Paint("Boss defeat ring", 64, (x, y) =>
        {
            float d = new Vector2(x - 31.5f, y - 31.5f).magnitude;
            return new Color(1f, 1f, 1f, d is > 27f and < 31f ? 1f : d is > 25f and < 32f ? 0.35f : 0f);
        });

        private static Sprite GlowSprite() => glowSprite != null ? glowSprite : glowSprite = Paint("Boss fracture glow", 40, (x, y) =>
        {
            float d = new Vector2(x - 19.5f, y - 19.5f).magnitude / 20f;
            return new Color(1f, 1f, 1f, Mathf.Floor(Mathf.Pow(1f - Mathf.Clamp01(d), 2f) * 10f) / 10f);
        });

        private static Sprite ShardSprite() => shardSprite != null ? shardSprite : shardSprite = Paint("Boss gold shard", 16, (x, y) =>
        {
            float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) * 1.45f;
            return new Color(1f, 1f, 1f, d < 6f ? 1f : d < 8f ? 0.52f : 0f);
        });

        private static Sprite CrownSprite() => crownSprite != null ? crownSprite : crownSprite = Paint("Toy king crown", 28, (x, y) =>
        {
            int tooth = x % 6;
            bool band = y is >= 8 and <= 14;
            bool spike = y >= 15 && y <= 23 - 2 * Mathf.Abs(tooth - 2);
            if (x < 1 || x > 26 || (!band && !spike)) return Color.clear;
            if (x is >= 12 and <= 15 && y is >= 9 and <= 12) return new Color32(195, 49, 74, 255);
            if (y < 10 || x is 1 or 26) return new Color32(139, 74, 36, 255);
            return y > 14 ? PaleGold : Gold;
        });

        private static Sprite Paint(string name, int size, System.Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, pixel(x, y));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

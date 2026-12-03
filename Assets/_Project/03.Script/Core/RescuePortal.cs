using System;
using System.Collections;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>The bedroom stays in place while the portal aperture reveals or occludes it.</summary>
    internal sealed class RescuePortal : IDisposable
    {
        private static readonly Color Gold = new Color32(255, 181, 104, 255);
        private static readonly Color Light = new Color32(255, 234, 187, 255);
        private const float PixelsPerUnit = 32f;

        private readonly GameObject root;
        private readonly int layer, order;
        private readonly SpriteMask aperture;
        private readonly SpriteRenderer light, bedroom, seam, core;
        private readonly SpriteRenderer[] motes = new SpriteRenderer[14];
        private readonly Sprite pixel;
        private SpriteRenderer sleeper;

        internal RescuePortal(Transform owner, Vector3 threshold, int order, Sprite doorway, Sprite bedroomArt)
        {
            this.order = order;
            layer = SortingLayer.NameToID("Actors");
            root = new GameObject("Passage to the bedroom");
            root.transform.SetParent(owner, false);
            root.transform.position = threshold;

            aperture = new GameObject("Opening aperture").AddComponent<SpriteMask>();
            aperture.transform.SetParent(root.transform, false);
            aperture.sprite = bedroomArt;
            aperture.alphaCutoff = 0.5f;
            aperture.isCustomRangeActive = true;
            aperture.backSortingLayerID = aperture.frontSortingLayerID = layer;
            aperture.backSortingOrder = order - 1;
            aperture.frontSortingOrder = order + 5;

            light = SpriteAt("Warm light in the opening", doorway, order);
            bedroom = SpriteAt("Bedroom beyond the doorway", bedroomArt, order + 1);
            light.maskInteraction = bedroom.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
            seam = SpriteAt("Lit edges of the opening", pixel, order + 6);
            core = SpriteAt("Light at the opening", pixel, order + 7);
            for (int i = 0; i < motes.Length; i++)
                motes[i] = SpriteAt("Portal light mote", pixel, order + 8);
            DrawOpening(0f);
        }

        internal SpriteRenderer AddSleeper(Vector3 position)
        {
            sleeper = SpriteAt("Child asleep beyond the doorway", null, order + 2);
            sleeper.transform.position = position;
            sleeper.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            SetAlpha(sleeper, 0f);
            return sleeper;
        }

        internal void Admit(SpriteRenderer child)
        {
            child.sortingLayerID = layer;
            child.sortingOrder = order + 3;
            child.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        internal IEnumerator Animate(bool opening, float duration)
        {
            for (float elapsed = 0f;; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.Clamp01(elapsed / duration);
                DrawOpening(opening ? progress : 1f - progress);
                if (progress >= 1f) break;
                yield return null;
            }
        }

        internal void DrawReturn(Vector3 from, Vector3 to, float progress)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                float flight = Mathf.Clamp01((progress - i * 0.022f) / 0.68f);
                float arc = Mathf.Sin(flight * Mathf.PI);
                float angle = i * 2.39996f + flight * 4f;
                Vector3 curl = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (0.28f * arc);
                Vector3 position = Vector3.Lerp(from, to, flight) + curl + Vector3.up * (0.24f * arc);
                float size = (i % 3 + 1f) / PixelsPerUnit;
                DrawPixel(motes[i], position, new Vector2(size, size), 45f, Light, arc * 0.95f);
            }
        }

        private void DrawOpening(float progress)
        {
            float height = Ease(0.03f, 0.48f, progress);
            float width = Ease(0.28f, 0.88f, progress);
            float interior = Ease(0.38f, 0.92f, progress);
            aperture.transform.localScale = new Vector3(Mathf.Lerp(0.035f, 1f, width), height, 1f);
            SetAlpha(light, 1f - interior);
            SetAlpha(bedroom, interior);
            if (sleeper != null) SetAlpha(sleeper, interior);

            Vector3 basePoint = root.transform.position;
            float spark = Ease(0f, 0.14f, progress) * (1f - Ease(0.40f, 0.82f, progress));
            Vector3 center = basePoint + Vector3.up * (1.3f * height);
            DrawPixel(seam, center, new Vector2(0.11f, 2.55f * height), -10f, Gold, spark * 0.58f);
            DrawPixel(core, center, new Vector2(0.035f, 2.55f * height), -10f, Light, spark);
            for (int i = 0; i < motes.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float drift = Ease(i * 0.022f, 0.94f, progress);
                float y = (i + 1f) / (motes.Length + 1f);
                Vector3 position = basePoint + new Vector3(side * drift * (0.55f + y * 0.62f),
                    height * (0.12f + y * 2.4f) + drift * 0.16f, 0f);
                float size = (i % 3 + 1f) / PixelsPerUnit;
                DrawPixel(motes[i], position, new Vector2(size, size), 45f, Gold, Mathf.Sin(drift * Mathf.PI) * 0.85f);
            }
        }

        private SpriteRenderer SpriteAt(string name, Sprite sprite, int sortOrder)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root.transform, false);
            renderer.sprite = sprite;
            renderer.sortingLayerID = layer;
            renderer.sortingOrder = sortOrder;
            return renderer;
        }

        private static void DrawPixel(SpriteRenderer renderer, Vector3 point, Vector2 scale, float angle, Color color, float alpha)
        {
            renderer.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            color.a = alpha;
            renderer.color = color;
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha) => renderer.color = new Color(1f, 1f, 1f, alpha);

        private static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        public void Dispose()
        {
            root.SetActive(false);
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(pixel);
        }
    }
}

using System;
using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NightmareTeddy.Player
{
    /// <summary>Folds the teddy's legs into a pair of animated track assemblies.</summary>
    internal sealed class RailModeVisual : IDisposable
    {
        private readonly struct BodyParts
        {
            public readonly Sprite Torso;
            public readonly Sprite Legs;
            public readonly float TorsoOffset;
            public readonly float LegsOffset;
            public readonly float Waist;

            public BodyParts(Sprite source)
            {
                Rect upper = source.rect;
                Rect lower = upper;
                lower.height = Mathf.Clamp(Mathf.Round(source.pivot.y + source.pixelsPerUnit * 0.38f), 1f, upper.height - 1f);
                upper.yMin += lower.height;
                Legs = Crop(source, lower);
                Torso = Crop(source, upper);
                Waist = (lower.height - source.pivot.y) / source.pixelsPerUnit;
                TorsoOffset = Waist + Torso.bounds.extents.y;
                LegsOffset = Waist - Legs.bounds.extents.y;
            }

            private static Sprite Crop(Sprite source, Rect rect) =>
                Sprite.Create(source.texture, rect, Vector2.one * 0.5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static readonly Color32 Outline = new Color32(30, 20, 29, 255);
        private static readonly Color32 Rubber = new Color32(58, 44, 53, 255);
        private static readonly Color32 Steel = new Color32(118, 96, 109, 255);
        private static readonly Color32 Silver = new Color32(193, 159, 153, 255);
        private static readonly Color32 Brass = new Color32(192, 126, 80, 255);
        private static readonly Color32 Light = new Color32(114, 231, 207, 255);

        private readonly Dictionary<Sprite, BodyParts> parts = new Dictionary<Sprite, BodyParts>();
        private readonly SpriteRenderer source;
        private readonly GameObject root;
        private readonly SpriteRenderer torso, legs, housing, firstTrack, secondTrack;
        private readonly Sprite[] tracks = new Sprite[4];
        private float beltPhase;

        public RailModeVisual(SpriteRenderer source)
        {
            this.source = source;
            root = new GameObject("Rail transformation", typeof(SortingGroup));
            root.transform.SetParent(source.transform, false);
            var group = root.GetComponent<SortingGroup>();
            group.sortingLayerID = source.sortingLayerID;
            group.sortingOrder = source.sortingOrder;
            firstTrack = AddPart("Left track", 0);
            secondTrack = AddPart("Right track", 0);
            legs = AddPart("Folding legs", 1);
            housing = AddPart("Track housing", 2);
            torso = AddPart("Torso", 3);
            housing.sprite = DrawHousing();
            for (int i = 0; i < tracks.Length; i++) tracks[i] = DrawTrack(i);
        }

        public void Show(Sprite idle, bool flip, Dir8 direction, float deployment, bool moving)
        {
            if (!parts.TryGetValue(idle, out var body))
            {
                body = new BodyParts(idle);
                parts.Add(idle, body);
            }

            root.SetActive(true);
            source.forceRenderingOff = true;
            float fold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(deployment / 0.65f));
            float unfold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, deployment));
            torso.sprite = body.Torso;
            torso.flipX = legs.flipX = flip;
            torso.transform.localPosition = Vector2.up * (body.TorsoOffset - 0.10f * fold);
            legs.sprite = body.Legs;
            legs.enabled = fold < 1f;
            legs.transform.localPosition = Vector2.up * Mathf.Lerp(body.LegsOffset, body.Waist - 0.10f, fold);
            legs.transform.localScale = new Vector3(1f - 0.45f * fold, 1f - fold, 1f);

            housing.enabled = unfold > 0f;
            housing.transform.localPosition = Vector2.up * Mathf.Lerp(body.Waist, 0.21f, unfold);
            housing.transform.localScale = new Vector3(Mathf.Lerp(0.28f, 1f, unfold), unfold, 1f);

            Vector2 forward = Direction8.ToGroundVector(direction);
            Vector2 side = Direction8.ToScreen(new Vector2(-forward.y, forward.x));
            Vector2 projected = Direction8.ToScreen(forward);
            float angle = Mathf.Atan2(projected.y, projected.x) * Mathf.Rad2Deg;
            // Keep the illuminated side facing up when the direction turns left.
            if (angle > 90f) angle -= 180f;
            else if (angle < -90f) angle += 180f;
            if (moving) beltPhase = Mathf.Repeat(beltPhase + Time.deltaTime * (forward.x < -0.01f ? -22f : 22f), tracks.Length);
            Sprite belt = tracks[Mathf.FloorToInt(beltPhase)];
            PlaceTrack(firstTrack, belt, side, angle, projected.magnitude, body.Waist, unfold);
            PlaceTrack(secondTrack, belt, -side, angle, projected.magnitude, body.Waist, unfold);
        }

        private static void PlaceTrack(SpriteRenderer track, Sprite sprite, Vector2 side, float angle,
            float length, float waist, float unfold)
        {
            track.sprite = sprite;
            track.enabled = unfold > 0f;
            track.sortingOrder = side.y < 0f ? 1 : 0;
            track.transform.localPosition = side * Mathf.Lerp(0.06f, 0.30f, unfold)
                + Vector2.up * Mathf.Lerp(waist, 0.07f, unfold);
            track.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(side.x < 0f ? 68f : -68f, angle, unfold));
            track.transform.localScale = new Vector3(Mathf.Lerp(0.18f, length, unfold), Mathf.Lerp(0.2f, 1f, unfold), 1f);
        }

        public void Hide()
        {
            source.forceRenderingOff = false;
            root.SetActive(false);
        }

        private SpriteRenderer AddPart(string name, int order)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.transform.SetParent(root.transform, false);
            part.sharedMaterial = source.sharedMaterial;
            part.sortingLayerID = source.sortingLayerID;
            part.sortingOrder = order;
            return part;
        }

        private static Sprite DrawTrack(int frame) => DrawPixels(27, 11, (x, y) =>
        {
            int end = Mathf.Min(x, 26 - x);
            int edge = Mathf.Min(y, 10 - y);
            if (end + edge < 3) return new Color32(0, 0, 0, 0);
            if (edge == 0 || end == 0 || end + edge == 3) return Outline;
            if (edge <= 2) return (x + frame) % 4 == 0 ? Silver : Rubber;
            int axle = Mathf.Min(Mathf.Abs(x - 6), Mathf.Abs(x - 13), Mathf.Abs(x - 20));
            if (axle <= 2) return axle == 0 && y == 5 ? Brass : Steel;
            return Rubber;
        });

        private static Sprite DrawHousing() => DrawPixels(18, 8, (x, y) =>
        {
            int end = Mathf.Min(x, 17 - x);
            if (end == 0 && (y == 0 || y == 7)) return new Color32(0, 0, 0, 0);
            if (end == 0 || y == 0 || y == 7) return Outline;
            if (y == 6) return Silver;
            if (y is 3 or 4 && x is >= 6 and <= 11) return Light;
            return end <= 3 ? Brass : Steel;
        });

        private static Sprite DrawPixels(int width, int height, Func<int, int, Color32> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel(x, y);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * 0.5f, 32f, 0, SpriteMeshType.FullRect);
        }

        public void Dispose()
        {
            foreach (var body in parts.Values)
            {
                Object.Destroy(body.Torso);
                Object.Destroy(body.Legs);
            }
            foreach (var track in tracks) DestroyGeneratedSprite(track);
            DestroyGeneratedSprite(housing.sprite);
            Object.Destroy(root);
        }

        private static void DestroyGeneratedSprite(Sprite sprite)
        {
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
    }
}

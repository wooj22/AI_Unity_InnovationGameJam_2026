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

        private const int BeltFrames = 8;

        private readonly Dictionary<Sprite, BodyParts> parts = new Dictionary<Sprite, BodyParts>();
        private readonly SpriteRenderer source;
        private readonly GameObject root;
        private readonly SpriteRenderer torso, legs, housing, firstTrack, secondTrack;
        private readonly Sprite[,] tracks = new Sprite[8, BeltFrames];
        private readonly Sprite[] housings = new Sprite[8];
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
            torso = AddPart("Torso", 4);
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
            torso.color = legs.color = housing.color = firstTrack.color = secondTrack.color = source.color;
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
            firstTrack.enabled = secondTrack.enabled = housing.enabled;
            if (!housing.enabled) return;

            int heading = (int)direction;
            housing.sprite = housings[heading] ??= RailSpriteBaker.DrawHousing(direction);
            housing.transform.localPosition = Vector2.up * Mathf.Lerp(body.Waist, 0.20f, unfold);
            housing.transform.localScale = new Vector3(Mathf.Lerp(0.28f, 1f, unfold), unfold, 1f);

            Vector2 forward = Direction8.ToGroundVector(direction);
            Vector2 side = Direction8.ToScreen(new Vector2(-forward.y, forward.x));
            if (moving) beltPhase = Mathf.Repeat(beltPhase + Time.deltaTime * 100f, BeltFrames);
            int frame = Mathf.FloorToInt(beltPhase);
            Sprite belt = tracks[heading, frame] ??= RailSpriteBaker.DrawTrack(direction, frame / (float)BeltFrames);
            bool firstIsNear = side.y < -0.0001f;
            PlaceTrack(firstTrack, belt, side, firstIsNear ? 3 : 0, body.Waist, unfold);
            PlaceTrack(secondTrack, belt, -side, firstIsNear ? 0 : 3, body.Waist, unfold);
        }

        private static void PlaceTrack(SpriteRenderer track, Sprite sprite, Vector2 side, int order, float waist, float unfold)
        {
            track.sprite = sprite;
            track.sortingOrder = order;
            track.transform.localPosition = side * Mathf.Lerp(0.06f, 0.30f, unfold)
                + Vector2.up * Mathf.Lerp(waist, 0.10f, unfold);
            track.transform.localScale = new Vector3(Mathf.Lerp(0.18f, 1f, unfold), Mathf.Lerp(0.2f, 1f, unfold), 1f);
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

        public void Dispose()
        {
            foreach (var body in parts.Values)
            {
                Object.Destroy(body.Torso);
                Object.Destroy(body.Legs);
            }
            foreach (var track in tracks) DestroyGeneratedSprite(track);
            foreach (var sprite in housings) DestroyGeneratedSprite(sprite);
            Object.Destroy(root);
        }

        private static void DestroyGeneratedSprite(Sprite sprite)
        {
            if (sprite == null) return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
    }

    /// <summary>Projects beveled track assemblies into point-filtered sprites at the game's camera angle.</summary>
    internal sealed class RailSpriteBaker
    {
        // Profiles run from the rear lower bevel around the belt in its forward travel direction.
        private static readonly Vector2[] BeltProfile =
        {
            new Vector2(-12.5f, -2f), new Vector2(-9f, -4.8f), new Vector2(9f, -4.8f), new Vector2(12.5f, -2f),
            new Vector2(12.5f, 2f), new Vector2(9f, 4.8f), new Vector2(-9f, 4.8f), new Vector2(-12.5f, 2f),
        };

        private static readonly Vector2[] BeltSideProfile = Array.ConvertAll(BeltProfile, point => point * 0.84f);

        private static readonly Vector2[] HousingProfile =
        {
            new Vector2(-6.5f, -1.7f), new Vector2(-4.5f, -3.2f), new Vector2(4.5f, -3.2f), new Vector2(6.5f, -1.7f),
            new Vector2(6.5f, 1.2f), new Vector2(4.5f, 3.2f), new Vector2(-4.5f, 3.2f), new Vector2(-6.5f, 1.2f),
        };

        private static readonly Color32 HubRecess = new Color32(73, 60, 69, 255);
        private static readonly Color32 Rubber = new Color32(70, 55, 65, 255);
        private static readonly Color32 Tread = new Color32(133, 110, 114, 255);
        private static readonly Color32 Steel = new Color32(151, 126, 130, 255);
        private static readonly Color32 Brass = new Color32(219, 151, 96, 255);
        private static readonly Color32 Blade = new Color32(222, 215, 209, 255);
        private static readonly Color32 BladeBevel = new Color32(140, 143, 150, 255);
        private static readonly Color32 Light = new Color32(114, 231, 207, 255);
        private static readonly Vector3 LightDirection = new Vector3(-0.65f, -0.55f, 1f).normalized;

        private const int PixelDensity = 2;
        private const int Size = 36 * PixelDensity;
        private const int SampleScale = 2;
        private const int RasterSize = Size * SampleScale;
        private const float PixelsPerUnit = 32f * PixelDensity;
        private readonly Color32[] samples = new Color32[RasterSize * RasterSize];
        private readonly Vector2 forward, side, screenForward, screenSide;
        private readonly Vector3 view;
        private readonly float verticalScale;

        private RailSpriteBaker(Dir8 direction)
        {
            forward = Direction8.ToGroundVector(direction);
            side = new Vector2(-forward.y, forward.x);
            screenForward = Direction8.ToScreen(forward);
            screenSide = Direction8.ToScreen(side);
            float groundScale = Mathf.Clamp01(Direction8.GroundYScale);
            verticalScale = Mathf.Sqrt(1f - groundScale * groundScale);
            view = new Vector3(-forward.y * verticalScale, -side.y * verticalScale, groundScale);
        }

        public static Sprite DrawTrack(Dir8 direction, float phase)
        {
            var canvas = new RailSpriteBaker(direction);
            const float halfWidth = 4.1f;
            const float treadWidth = 3f;
            float perimeter = 0f;
            for (int i = 0; i < BeltProfile.Length; i++)
                perimeter += Vector2.Distance(BeltProfile[i], BeltProfile[(i + 1) % BeltProfile.Length]);

            float pitch = perimeter / 20f;
            canvas.DrawSawTeeth(pitch, phase, front: false);
            float distance = 0f;
            for (int i = 0; i < BeltProfile.Length; i++)
            {
                Vector2 a = BeltProfile[i];
                int next = (i + 1) % BeltProfile.Length;
                Vector2 b = BeltProfile[next];
                Vector3 normal = EdgeNormal(a, b);
                float length = Vector2.Distance(a, b);
                canvas.BeltShoulder(a, b, BeltSideProfile[i], BeltSideProfile[next], normal, treadWidth, halfWidth);
                if (canvas.FacesCamera(normal))
                {
                    canvas.Band(a, b, treadWidth, canvas.Shade(Rubber, normal));
                    Color32 tread = canvas.Shade(Tread, normal);
                    // Shared distance along the whole loop keeps each cleat continuous around the bevels.
                    float first = (Mathf.Floor(distance / pitch - phase) + phase) * pitch;
                    for (float start = first; start < distance + length; start += pitch)
                    {
                        float from = Mathf.Max(start, distance);
                        float to = Mathf.Min(start + pitch * 0.43f, distance + length);
                        if (from < to)
                            canvas.Band(Vector2.Lerp(a, b, (from - distance) / length),
                                Vector2.Lerp(a, b, (to - distance) / length), treadWidth, tread);
                    }
                }
                distance += length;
            }

            if (Mathf.Abs(canvas.view.y) > 0.001f)
            {
                float sign = Mathf.Sign(canvas.view.y);
                float edge = halfWidth * sign;
                Vector3 normal = Vector3.up * sign;
                canvas.SidePlate(BeltSideProfile, edge, canvas.Shade(Rubber, normal));
                canvas.SidePlate(new[] { new Vector2(-10f, 0f), new Vector2(-8f, -3.4f), new Vector2(8f, -3.4f),
                    new Vector2(10f, 0f), new Vector2(8f, 3.4f), new Vector2(-8f, 3.4f) }, edge,
                    canvas.Shade(Steel, normal));
                canvas.Hub(-7f, 2.4f, edge, canvas.Shade(Steel, normal));
                canvas.Hub(0f, 2.0f, edge, canvas.Shade(Steel, normal));
                canvas.Hub(7f, 2.7f, edge, canvas.Shade(Brass, normal));
            }
            canvas.DrawSawTeeth(pitch, phase, front: true);
            return canvas.CreateSprite($"Rail track {direction}");
        }

        private void DrawSawTeeth(float pitch, float phase, bool front)
        {
            const float width = 1.45f;
            float distance = 0f;
            for (int i = 0; i < BeltProfile.Length; i++)
            {
                Vector2 a = BeltProfile[i];
                Vector2 b = BeltProfile[(i + 1) % BeltProfile.Length];
                float length = Vector2.Distance(a, b);
                Vector2 along = (b - a) / length;
                Vector3 normal = EdgeNormal(a, b);
                Vector2 outward = new Vector2(normal.x, normal.z);
                if (FacesCamera(normal) == front)
                {
                    float first = (Mathf.Ceil(distance / pitch - phase) + phase) * pitch;
                    Color32 toothColor = Shade(Blade, normal);
                    Color32 bevelColor = Shade(BladeBevel, normal);
                    for (float tooth = first; tooth < distance + length; tooth += pitch)
                    {
                        Vector2 root = a + along * (tooth - distance) - outward * 0.3f;
                        Vector2 heel = root - along * 0.75f;
                        Vector2 edge = root + along * 0.76f;
                        Vector2 tip = edge + along * 0.20f + outward * 1.9f;
                        Band(heel, tip, width, toothColor);
                        Band(tip, edge, width, bevelColor);
                        float sideWidth = view.y < 0f ? -width : width;
                        Fill(bevelColor, Project(heel, sideWidth), Project(tip, sideWidth), Project(edge, sideWidth));
                    }
                }
                distance += length;
            }
        }

        public static Sprite DrawHousing(Dir8 direction)
        {
            var canvas = new RailSpriteBaker(direction);
            const float halfWidth = 9.7f;
            for (int i = 0; i < HousingProfile.Length; i++)
            {
                Vector2 a = HousingProfile[i];
                Vector2 b = HousingProfile[(i + 1) % HousingProfile.Length];
                Vector3 normal = EdgeNormal(a, b);
                if (!canvas.FacesCamera(normal)) continue;
                canvas.Band(a, b, halfWidth, canvas.Shade(i is 4 or 6 ? Brass : Steel, normal));
                if (i == 3)
                    canvas.Band(Vector2.Lerp(a, b, 0.35f), Vector2.Lerp(a, b, 0.82f), 3.4f, Light);
                if (i == 7)
                    canvas.Band(Vector2.Lerp(a, b, 0.12f), Vector2.Lerp(a, b, 0.7f), 4.2f, canvas.Shade(Rubber, normal));
            }
            if (Mathf.Abs(canvas.view.y) > 0.001f)
            {
                float sign = Mathf.Sign(canvas.view.y);
                canvas.SidePlate(HousingProfile, halfWidth * sign, canvas.Shade(Steel, Vector3.up * sign));
            }
            return canvas.CreateSprite($"Rail housing {direction}");
        }

        private static Vector3 EdgeNormal(Vector2 a, Vector2 b) => new Vector3(b.y - a.y, 0f, a.x - b.x).normalized;

        private bool FacesCamera(Vector3 normal) => Vector3.Dot(normal, view) > 0.001f;

        private Color32 Shade(Color32 color, Vector3 normal)
        {
            Vector2 groundNormal = forward * normal.x + side * normal.y;
            float light = Vector3.Dot(new Vector3(groundNormal.x, groundNormal.y, normal.z), LightDirection);
            float brightness = 0.73f + 0.35f * light;
            return new Color32((byte)(color.r * brightness), (byte)(color.g * brightness), (byte)(color.b * brightness), 255);
        }

        private Vector2 Project(Vector2 profile, float width) => Vector2.one * (RasterSize * 0.5f)
            + (screenForward * profile.x + screenSide * width + Vector2.up * (profile.y * verticalScale)) * (PixelDensity * SampleScale);

        private void Band(Vector2 a, Vector2 b, float width, Color32 color) =>
            Fill(color, Project(a, -width), Project(b, -width), Project(b, width), Project(a, width));

        private void BeltShoulder(Vector2 a, Vector2 b, Vector2 innerA, Vector2 innerB,
            Vector3 normal, float treadWidth, float halfWidth)
        {
            float bevelDrop = Vector2.Dot(a - innerA, new Vector2(normal.x, normal.z));
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                Vector3 bevelNormal = (normal * (halfWidth - treadWidth) + Vector3.up * (bevelDrop * sideSign)).normalized;
                if (!FacesCamera(bevelNormal)) continue;
                Fill(Shade(Tread, bevelNormal), Project(a, treadWidth * sideSign), Project(b, treadWidth * sideSign),
                    Project(innerB, halfWidth * sideSign), Project(innerA, halfWidth * sideSign));
            }
        }

        private void SidePlate(Vector2[] profile, float width, Color32 color)
        {
            var points = new Vector2[profile.Length];
            for (int i = 0; i < points.Length; i++) points[i] = Project(profile[i], width);
            Fill(color, points);
        }

        private void Hub(float center, float radius, float width, Color32 cap)
        {
            var rim = new Vector2[8];
            var inset = new Vector2[8];
            for (int i = 0; i < rim.Length; i++)
            {
                float angle = Mathf.PI * i / 4f;
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                rim[i] = new Vector2(center, 0f) + radial * radius;
                inset[i] = new Vector2(center - 0.15f, 0.25f) + radial * (radius * 0.51f);
            }
            SidePlate(rim, width, HubRecess);
            SidePlate(inset, width, cap);
        }

        private void Fill(Color32 color, params Vector2[] points)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            int endY = Mathf.Min(RasterSize - 1, Mathf.FloorToInt(max.y));
            int endX = Mathf.Min(RasterSize - 1, Mathf.FloorToInt(max.x));
            for (int y = Mathf.Max(0, Mathf.FloorToInt(min.y)); y <= endY; y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(min.x)); x <= endX; x++)
            {
                bool positive = false, negative = false;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector2 edge = points[(i + 1) % points.Length] - points[i];
                    Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) - points[i];
                    float cross = edge.x * offset.y - edge.y * offset.x;
                    positive |= cross > 0.001f;
                    negative |= cross < -0.001f;
                    if (positive && negative) break;
                }
                if (!(positive && negative)) samples[y * RasterSize + x] = color;
            }
        }

        private Sprite CreateSprite(string name)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int red = 0, green = 0, blue = 0, covered = 0;
                for (int sy = 0; sy < SampleScale; sy++)
                for (int sx = 0; sx < SampleScale; sx++)
                {
                    Color32 sample = samples[(y * SampleScale + sy) * RasterSize + x * SampleScale + sx];
                    if (sample.a == 0) continue;
                    red += sample.r;
                    green += sample.g;
                    blue += sample.b;
                    covered++;
                }
                if (covered == 0) continue;
                // Average only covered samples for RGB so transparent pixels do not darken the edge.
                pixels[y * Size + x] = new Color32((byte)(red / covered), (byte)(green / covered), (byte)(blue / covered),
                    (byte)(covered * 255 / (SampleScale * SampleScale)));
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), Vector2.one * 0.5f, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}

using System;
using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    public static partial class EnemySpriteAnimBaker
    {
        private const string BossPrefabPath = "Assets/_Project/02.Prefab/Boss/Boss.prefab";
        private const float BossDensityScale = 1.75f;
        private const int BossCell = 160;
        private const int BossPivot = (int)(20 * BossDensityScale);
        private const string StaffTipsPath = "Assets/_Project/04.Data/Resources/ToyKingStaffTips.json";

        [Serializable]
        private sealed class BossStaffTips
        {
            public Vector2[] tips;
        }

        private static EnemyDef Boss => new EnemyDef
        {
            Model = "tripo_convert_e5c941e1-97b7-44d8-990b-6d6562cd71db",
            TexturePath = ModelDir + "/tripo_image_e5c941e1-97b7-44d8-990b-6d6562cd71db_0_0.jpg",
            OutputPrefix = "Assets/_Project/05.Art/Boss/ToyKing",
            SpriteSetPath = SetDir + "/Anim_Boss.asset",
            TargetHeightPx = 56f * BossDensityScale,
            SpritePixelsPerUnit = DefaultPixelsPerUnit * BossDensityScale,
            TrimFrames = true,
            GradePixel = GradeBossPixel,
            Clips = new[]
            {
                new ClipDef { Name = "idle", Frames = 8, Fps = 8f, Pose = BossIdle },
                new ClipDef { Name = "walk", Frames = 8, Fps = 10f, Pose = BossWalk },
                new ClipDef { Name = "summon", Frames = 12, Fps = 12f, Loop = false, Pose = BossSummon, StaffTipsPath = StaffTipsPath },
                new ClipDef { Name = "dead", Frames = 10, Fps = 10f, Loop = false, Pose = BossDown },
            },
        };

        [MenuItem("Nightmare Teddy/Art/Bake Boss Animations")]
        public static void BakeBoss() => BakeBossClips(Boss, updatePreview: true);

        [MenuItem("Nightmare Teddy/Art/Bake Boss Staff Cast")]
        public static void BakeBossStaffCast()
        {
            var boss = Boss;
            boss.Clips = Array.FindAll(boss.Clips, clip => clip.Name == "summon");
            BakeBossClips(boss, updatePreview: false);
        }

        private static void BakeBossClips(EnemyDef def, bool updatePreview)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("보스 스프라이트를 구우려면 플레이 모드를 종료하세요.");

            int previousCell = Cell;
            int previousPivot = PivotPx;
            Cell = BossCell;
            PivotPx = BossPivot;
            try
            {
                Bake(def);
                if (updatePreview) SetBossPreviewSprite();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Cell = previousCell;
                PivotPx = previousPivot;
            }
        }

        internal static void LinkBakedBoss()
        {
            var def = Boss;
            var allFrames = new Dictionary<string, Sprite[][]>();
            foreach (var clip in def.Clips)
                allFrames.Add(clip.Name, LoadSlicedFrames(SheetPath(def, clip), clip));
            UpdateSpriteSet(def, allFrames, keepTiming: true);
        }

        private static void SetBossPreviewSprite()
        {
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(Boss.SpriteSetPath);
            var serializedSet = new SerializedObject(set);
            serializedSet.FindProperty("eightDirectional").boolValue = true;
            serializedSet.ApplyModifiedPropertiesWithoutUndo();

            var root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                var controller = new SerializedObject(root.GetComponent<Enemies.BossController>());
                var renderer = (SpriteRenderer)controller.FindProperty("spriteRenderer").objectReferenceValue;
                renderer.sprite = set.Find("idle").Frames(Dir8.SE)[0];
                renderer.flipX = false;
                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BossIdle(Rig rig, float t)
        {
            float breath = Breath(t);
            rig.Rot("Chest", AxisX, -3f * breath);
            rig.Rot("Head", AxisX, 2f * breath);
            BossArms(rig, -4f, -4f, 5f);
        }

        private static Color32 GradeBossPixel(Color32 pixel)
        {
            const float valueSteps = 16f;
            Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
            // Compress deep shadows and group highlights into broader areas of color.
            value = Mathf.Lerp(0.08f, 0.96f, value);
            value = Mathf.Round(value * valueSteps) / valueSteps;
            return Color.HSVToRGB(hue, saturation * 0.87f, value);
        }

        private static void BossWalk(Rig rig, float t)
        {
            float step = Mathf.Sin(t * Tau);
            rig.Rot("Hips", AxisZ, 3f * step);
            rig.Rot("Left_UpperLeg", AxisX, -20f * step);
            rig.Rot("Right_UpperLeg", AxisX, 20f * step);
            rig.Rot("Left_LowerLeg", AxisX, 16f * Mathf.Max(0f, -step));
            rig.Rot("Right_LowerLeg", AxisX, 16f * Mathf.Max(0f, step));
            rig.Rot("Chest", AxisZ, -3f * step);
            rig.Rot("Head", AxisZ, -2f * step);
            BossArms(rig, 12f * step - 4f, -12f * step - 4f, 8f);
        }

        private static void BossSummon(Rig rig, float t)
        {
            float raise = Mathf.SmoothStep(0f, 1f, t / 0.38f);
            float release = Mathf.SmoothStep(0f, 1f, (t - 0.58f) / 0.32f);
            float swing = Mathf.Sin(t * Tau * 1.5f) * raise * (1f - release);
            rig.Rot("Chest", AxisY, swing * 9f);
            rig.Rot("Chest", AxisX, -5f * raise + 9f * release);
            rig.Rot("Head", AxisX, -7f * raise + 12f * release);
            PoseBossArm(rig, "Left", -8f - 12f * raise, 9f, 0.22f);
            PoseBossArm(rig, "Right", -24f - 54f * raise + 20f * release, 11f + raise * 17f, 0.32f + raise * 0.16f);
            Vector3 aim = new Vector3(0.12f + 0.48f * swing, 1f, -0.29f + 0.89f * release);
            rig.HoldStaff(aim.normalized);
        }

        private sealed partial class Rig
        {
            private bool staffVisible;
            private Vector3 staffBase;
            private Vector3 staffCrown;

            public void HoldStaff(Vector3 axis)
            {
                staffVisible = true;
                var hand = B("Right_Hand").position;
                Vector3 forearm = (hand - B("Right_LowerArm").position).normalized;
                Vector3 grip = hand + forearm * (modelHeight * 0.052f);
                staffBase = grip - axis * (modelHeight * 0.37f);
                staffCrown = grip + axis * (modelHeight * 0.49f);
            }

            public Vector2 StaffTipPixels(float yaw)
            {
                var tip = ViewRotation(yaw) * (staffCrown + Vector3.up * (Lift - groundY));
                return (Vector2)tip * ppu + Vector2.up * (modelHeight * ppu * 0.055f);
            }

            private void DrawStaff(Quaternion view, Vector3 lift, float scale, float ox, float oy, int size,
                float[] red, float[] green, float[] blue, float[] depth)
            {
                Vector3 lower = Project(staffBase);
                Vector3 upper = Project(staffCrown);
                float width = modelHeight * 0.033f;
                Stroke(lower, upper, width, new Color32(93, 53, 49, 255));
                Stroke(lower, Vector3.Lerp(lower, upper, 0.095f), width * 1.45f, new Color32(191, 132, 54, 255));
                Stroke(Vector3.Lerp(lower, upper, 0.83f), upper, width * 1.55f, new Color32(219, 163, 70, 255));
                Stroke(upper, upper, width * 3.25f, new Color32(222, 171, 79, 255));
                Vector3 gem = upper + new Vector3(0f, width * scale * 0.48f, -width * 1.3f);
                Stroke(gem, gem, width * 2.2f, new Color32(119, 49, 141, 255));

                Vector3 Project(Vector3 world)
                {
                    Vector3 point = view * (world + lift);
                    return new Vector3(point.x * scale + ox, point.y * scale + oy, point.z);
                }

                void Stroke(Vector3 start, Vector3 end, float thickness, Color32 color)
                {
                    float radius = thickness * 0.5f * scale;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(start.x, end.x) - radius));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(start.y, end.y) - radius));
                    int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(start.x, end.x) + radius));
                    int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(start.y, end.y) + radius));
                    Vector2 delta = (Vector2)(end - start);
                    float lengthSquared = Mathf.Max(0.001f, delta.sqrMagnitude);
                    for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var sample = new Vector2(x + 0.5f, y + 0.5f);
                        float along = Mathf.Clamp01(Vector2.Dot(sample - (Vector2)start, delta) / lengthSquared);
                        Vector3 center = Vector3.Lerp(start, end, along);
                        Vector2 offset = sample - (Vector2)center;
                        float normal = 1f - offset.sqrMagnitude / (radius * radius);
                        if (normal <= 0f) continue;
                        float z = center.z - Mathf.Sqrt(normal) * thickness * 0.5f;
                        int index = y * size + x;
                        if (z >= depth[index]) continue;
                        depth[index] = z;
                        float shade = Mathf.Clamp(0.64f + 0.42f * normal - 0.22f * offset.x / radius, 0.48f, 1.15f);
                        red[index] = color.r * shade;
                        green[index] = color.g * shade;
                        blue[index] = color.b * shade;
                    }
                }
            }
        }

        private static void BossDown(Rig rig, float t)
        {
            float collapse = Mathf.SmoothStep(0f, 1f, t);
            rig.Rot("Chest", AxisX, 22f * collapse);
            rig.Rot("Head", AxisX, 26f * collapse);
            rig.Rot("Left_UpperLeg", AxisX, -17f * collapse);
            rig.Rot("Right_UpperLeg", AxisX, 15f * collapse);
            rig.Rot("Left_LowerLeg", AxisX, 34f * collapse);
            rig.Rot("Right_LowerLeg", AxisX, 21f * collapse);
            BossArms(rig, -5f - 27f * collapse, -5f + 13f * collapse, 8f + 14f * collapse);
        }

        private static void BossArms(Rig rig, float leftPitch, float rightPitch, float bend, float spread = 0.2f)
        {
            PoseBossArm(rig, "Left", leftPitch, bend, spread);
            PoseBossArm(rig, "Right", rightPitch, bend, spread);
        }

        private static void PoseBossArm(Rig rig, string side, float pitch, float bend, float spread)
        {
            var upper = rig.B(side + "_UpperArm");
            var lower = rig.B(side + "_LowerArm");
            var hand = rig.B(side + "_Hand");
            float outward = Mathf.Sign(upper.position.x - rig.B("Chest").position.x) * spread;
            Vector3 restDirection = new Vector3(outward, -1f, 0f);
            Vector3 upperAim = Quaternion.AngleAxis(pitch, AxisX) * restDirection;
            Vector3 lowerAim = Quaternion.AngleAxis(pitch - bend, AxisX) * restDirection;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, upperAim) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, lowerAim) * lower.rotation;
        }
    }
}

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
                new ClipDef { Name = "summon", Frames = 12, Fps = 12f, Loop = false, Pose = BossSummon },
                new ClipDef { Name = "dead", Frames = 10, Fps = 10f, Loop = false, Pose = BossDown },
            },
        };

        [MenuItem("Nightmare Teddy/Art/Bake Boss Animations")]
        public static void BakeBoss()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("보스 스프라이트를 구우려면 플레이 모드를 종료하세요.");

            int previousCell = Cell;
            int previousPivot = PivotPx;
            Cell = BossCell;
            PivotPx = BossPivot;
            try
            {
                Bake(Boss);
                SetBossPreviewSprite();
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
            float raise = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            float cast = Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.3f);
            rig.Rot("Chest", AxisX, -9f * raise + 15f * cast);
            rig.Rot("Head", AxisX, -9f * raise + 14f * cast);
            float pitch = -5f - 113f * raise + 39f * cast;
            BossArms(rig, pitch, pitch, 5f + 30f * raise - 20f * cast, 0.2f + 0.35f * raise);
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

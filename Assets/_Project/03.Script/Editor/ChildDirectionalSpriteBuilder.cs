using System;
using System.IO;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    public static partial class EnemySpriteAnimBaker
    {
        private const string ChildArt = "Assets/_Project/05.Art/Child";
        private const string ChildSource = "Assets/_Project/05.Art/Child_3D";
        private const string ChildSet = SetDir + "/Anim_Child.asset";

        [MenuItem("Nightmare Teddy/Art/Bake Child Animations")]
        public static void BakeChild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("아이 스프라이트를 구우려면 플레이 모드를 종료하세요.");

            Directory.CreateDirectory(ChildArt);
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(ChildSet);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteAnimationSet>();
                AssetDatabase.CreateAsset(set, ChildSet);
            }
            var serialized = new SerializedObject(set);
            serialized.FindProperty("eightDirectional").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            int previousCell = Cell;
            int previousPivot = PivotPx;
            Cell = 80;
            PivotPx = 20;
            try
            {
                Bake(new EnemyDef
                {
                    Model = "tripo_convert_06e13b27-f1fe-46b7-83c6-9ef88cc8900d",
                    ModelFolder = ChildSource,
                    TexturePath = ChildSource + "/tripo_rgb_b0ba6dda-bb61-4d0b-9156-62a451f42706.jpg",
                    OutputPrefix = ChildArt + "/child",
                    SpriteSetPath = ChildSet,
                    TargetHeightPx = 52f,
                    SpritePixelsPerUnit = 48f,
                    TrimFrames = true,
                    Clips = new[]
                    {
                        new ClipDef { Name = "caged", Frames = 6, Fps = 7f, Pose = ChildCaged },
                        new ClipDef { Name = "stand", Frames = 6, Fps = 16f, Loop = false, Pose = ChildStand },
                        new ClipDef { Name = "idle", Frames = 6, Fps = 7f, Pose = ChildIdle },
                        new ClipDef { Name = "walk", Frames = 8, Fps = 14f, Pose = ChildWalk },
                        new ClipDef { Name = "reach", Frames = 7, Fps = 12f, Loop = false, Pose = ChildReach },
                        new ClipDef { Name = "wake", Frames = 10, Fps = 12f, Loop = false, Pose = ChildWake },
                    },
                });
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Cell = previousCell;
                PivotPx = previousPivot;
            }
        }

        private static void ChildIdle(Rig rig, float t)
        {
            float breath = Breath(t);
            rig.Rot("Chest", AxisX, 3f * breath);
            rig.Rot("Head", AxisX, -5f * breath);
            ChildArms(rig, -7f, -7f, 12f);
        }

        private static void ChildCaged(Rig rig, float t) => ChildCrouch(rig, 1f, Breath(t));

        private static void ChildStand(Rig rig, float t) =>
            ChildCrouch(rig, 1f - Mathf.SmoothStep(0f, 1f, t / 0.8f), 0f);

        private static void ChildCrouch(Rig rig, float crouch, float breath)
        {
            rig.Rot("Left_UpperLeg", AxisX, -57f * crouch);
            rig.Rot("Right_UpperLeg", AxisX, -62f * crouch);
            rig.Rot("Left_LowerLeg", AxisX, 83f * crouch);
            rig.Rot("Right_LowerLeg", AxisX, 87f * crouch);
            rig.Rot("Spine", AxisX, 17f * crouch);
            rig.Rot("Head", AxisX, (12f - 9f * breath) * crouch);
            ChildArms(rig, -7f - 24f * crouch, -7f - 28f * crouch, 12f + 16f * crouch);
        }

        private static void ChildWalk(Rig rig, float t)
        {
            float step = Mathf.Cos(t * Tau);
            float lift = Mathf.Sin(t * Tau);
            rig.Rot("Left_UpperLeg", AxisX, -25f * step);
            rig.Rot("Right_UpperLeg", AxisX, 25f * step);
            rig.Rot("Left_LowerLeg", AxisX, 28f * Mathf.Max(0f, -lift));
            rig.Rot("Right_LowerLeg", AxisX, 28f * Mathf.Max(0f, lift));
            rig.Rot("Hips", AxisY, 4f * step);
            rig.Rot("Chest", AxisY, -8f * step);
            rig.Rot("Head", AxisZ, 4f * step);
            ChildArms(rig, -8f + 17f * step, -8f - 17f * step, 17f);
        }

        private static void ChildReach(Rig rig, float t)
        {
            float reach = Mathf.SmoothStep(0f, 1f, t / 0.72f);
            rig.Rot("Spine", AxisX, 9f * reach);
            rig.Rot("Head", AxisX, 6f * reach);
            ChildArms(rig, -7f, Mathf.Lerp(-7f, -62f, reach), 12f);
        }

        private static void ChildWake(Rig rig, float t)
        {
            float sit = Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.73f);
            rig.Rot("Left_UpperLeg", AxisX, -83f);
            rig.Rot("Right_UpperLeg", AxisX, -80f);
            rig.Rot("Left_LowerLeg", AxisX, 9f + sit * 12f);
            rig.Rot("Right_LowerLeg", AxisX, 12f + sit * 12f);
            rig.Rot("Spine", AxisX, Mathf.Lerp(-79f, -4f, sit));
            rig.Rot("Head", AxisX, Mathf.Lerp(17f, -10f, sit));
            ChildArms(rig, Mathf.Lerp(-86f, 12f, sit), Mathf.Lerp(-77f, -33f, sit), 20f);
        }

        private static void ChildArms(Rig rig, float leftPitch, float rightPitch, float bend)
        {
            PoseBossArm(rig, "Left", leftPitch, bend, 0.16f);
            PoseBossArm(rig, "Right", rightPitch, bend, 0.16f);
        }
    }
}

using System;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 일반 방 씬을 두 번씩 배치한 뒤 보스 방을 Castle 씬 하나에 잇는다. Room1의 플레이어·카메라를 쓰고,
    /// 각 방의 그림·벽·문·RoomController를 Stage 루트로 묶어, 앞 방 문(북동쪽 벽)과 다음 방 남서쪽 가장자리
    /// 가운데가 맞닿게 놓는다. Stage 2~7 루트와 모든 RoomController 오브젝트는 꺼 둔다(StageSequence가 켠다).
    /// </summary>
    public static class CastleSceneBuilder
    {
        private const string SceneDir = "Assets/_Project/01.Scene/";
        private const string CastlePath = SceneDir + "Castle.unity";
        private static readonly string[] Rooms =
        {
            "Room1_Entrance", "Room1_Entrance",
            "Room2_Hall", "Room2_Hall",
            "Room3_Tower", "Room3_Tower",
            "Room4_Boss"
        };
        private static readonly string[] Shared = { "Main Camera", "Player", "CM Follow" };

        [MenuItem("NightmareTeddy/Build Castle Scene")]
        public static void Build()
        {
            var buildScenes = EditorBuildSettings.scenes;
            int castleIndex = Array.FindIndex(buildScenes, scene => scene.path == CastlePath);
            var firstRoom = EditorSceneManager.OpenScene(SceneDir + Rooms[0] + ".unity", OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(firstRoom, CastlePath, saveAsCopy: true))
                throw new InvalidOperationException("Castle 씬을 저장할 수 없습니다.");
            var castle = EditorSceneManager.OpenScene(CastlePath, OpenSceneMode.Single);

            var player = GameObject.Find("Player").GetComponent<PlayerHealth>();
            var follow = GameObject.Find("CM Follow");
            var stages = new GameObject[Rooms.Length];
            stages[0] = Group(castle, "Stage1");
            Vector3 exit = DoorPoint(stages[0]);

            for (int i = 1; i < Rooms.Length; i++)
            {
                var room = EditorSceneManager.OpenScene(SceneDir + Rooms[i] + ".unity", OpenSceneMode.Additive);
                var root = Group(room, "Stage" + (i + 1));
                SceneManager.MoveGameObjectToScene(root, castle);
                EditorSceneManager.CloseScene(room, true);

                var walls = root.transform.Find("Room_Diamond").GetComponent<EdgeCollider2D>();
                Vector2[] p = walls.points; // 닫힌 꺾은선, 마지막 선분이 남서쪽 가장자리
                Vector2 entry = (p[p.Length - 2] + p[p.Length - 1]) * 0.5f + walls.offset;
                root.transform.position = exit - (Vector3)entry;
                stages[i] = root;
                if (i < Rooms.Length - 1) exit = DoorPoint(root);
            }

            for (int i = 0; i < stages.Length; i++)
            {
                var stage = stages[i];
                var controller = stage.GetComponentInChildren<RoomController>(true);
                var room = new SerializedObject(controller);
                string name = controller.RoomName;
                room.FindProperty("roomName").stringValue = $"{i + 1}. {name.Substring(name.IndexOf('.') + 1).TrimStart()}";
                room.FindProperty("roomIndex").intValue = i + 1;
                room.FindProperty("player").objectReferenceValue = player;
                room.ApplyModifiedPropertiesWithoutUndo();
                foreach (var boss in stage.GetComponentsInChildren<BossController>(true))
                {
                    SetReference(boss, "room", controller);
                }
                controller.gameObject.SetActive(false);
                stage.SetActive(i == 0);
            }

            var bounds = follow.GetComponent<StageCameraBounds>();
            if (bounds == null) bounds = follow.AddComponent<StageCameraBounds>();

            var sequenceObject = new GameObject("StageSequence");
            var sequence = sequenceObject.AddComponent<StageSequence>();
            var so = new SerializedObject(sequence);
            var stagesProperty = so.FindProperty("stages");
            stagesProperty.arraySize = stages.Length;
            for (int i = 0; i < stages.Length; i++) stagesProperty.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
            so.FindProperty("cameraBounds").objectReferenceValue = bounds;
            so.FindProperty("player").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(castle);
            EditorSceneManager.SaveScene(castle);
            if (castleIndex < 0)
            {
                castleIndex = buildScenes.Length;
                Array.Resize(ref buildScenes, castleIndex + 1);
            }
            buildScenes[castleIndex] = new EditorBuildSettingsScene(CastlePath, true);
            EditorBuildSettings.scenes = buildScenes;
            Debug.Log("[CastleSceneBuilder] Castle 씬 생성 완료");
        }

        /// <summary>공용(플레이어·카메라)을 뺀 루트 오브젝트를 Stage 루트 아래로 묶는다. 공용은 지운다(Stage 1 제외).</summary>
        private static GameObject Group(Scene scene, string name)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            bool keepShared = name == "Stage1";
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go == root) continue;
                if (System.Array.IndexOf(Shared, go.name) >= 0)
                {
                    if (!keepShared) UnityEngine.Object.DestroyImmediate(go);
                    continue;
                }
                go.transform.SetParent(root.transform, true);
            }
            return root;
        }

        private static Vector3 DoorPoint(GameObject stage)
        {
            var door = stage.GetComponentInChildren<ExitDoor>(true).transform;
            var sprite = door.Find("Door");
            return (sprite != null ? sprite : door).position;
        }

        private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null) return;
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

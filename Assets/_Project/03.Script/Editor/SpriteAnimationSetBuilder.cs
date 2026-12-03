using System.Collections.Generic;
using System.IO;
using System.Linq;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 05.Art의 슬라이스된 스트립을 파일 이름(&lt;대상&gt;_&lt;애니&gt;[_SE|_NE])으로 묶어
    /// 04.Data/SpriteSets/Anim_&lt;세트&gt;.asset (SpriteAnimationSet) 8개를 만들거나 갱신한다. 형식은 MESSAGE_BUS m-005.
    /// - 이미 있는 에셋은 GUID를 유지한 채 스프라이트만 갱신하고, 손으로 바꾼 fps·loop는 그대로 둔다.
    /// - 혜빈 리소스로 교체한 뒤 다시 실행하면 된다.
    /// </summary>
    public static class SpriteAnimationSetBuilder
    {
        private const string ArtRoot = "Assets/_Project/05.Art";
        private const string OutDir = "Assets/_Project/04.Data/SpriteSets";
        private const float DefaultFps = 10f; // 문서 14에 fps 값 없음 → m-005 기본값

        // 파일 이름 접두어 → 세트 이름. 긴 접두어부터 검사한다.
        private static readonly (string prefix, string set, string folder)[] Sets =
        {
            ("teddy_", "Teddy", "Player"),
            ("soldier_red_", "SoldierRed", "Enemies"),
            ("soldier_blue_", "SoldierBlue", "Enemies"),
            ("jackbox_yellow_", "JackBoxYellow", "Enemies"),
            ("jackbox_purple_", "JackBoxPurple", "Enemies"),
            ("doll_white_", "DollWhite", "Enemies"),
            ("doll_gold_", "DollGold", "Enemies"),
            ("boss_", "Boss", "Boss"),
        };

        private static readonly HashSet<string> LoopClips =
            new HashSet<string> { "idle", "walk", "run", "aim", "rest", "hidden" };

        [MenuItem("Nightmare Teddy/Art/Build Animation Sets")]
        public static void BuildMenu() => Build();

        /// <summary>세트 8개를 만들거나 갱신한다. 반환: 경고 수 (MCP·배치용).</summary>
        public static int Build()
        {
            if (!AssetDatabase.IsValidFolder(OutDir))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(OutDir).Replace('\\', '/'), Path.GetFileName(OutDir));

            int warnings = 0;
            foreach (var (prefix, setName, folder) in Sets)
            {
                if (setName == "Boss")
                {
                    EnemySpriteAnimBaker.LinkBakedBoss();
                    continue;
                }
                // 애니 이름 → (se, ne)
                var clips = new SortedDictionary<string, (Sprite[] se, Sprite[] ne)>();
                string dir = $"{ArtRoot}/{folder}";
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetDirectoryName(path).Replace('\\', '/') != dir) continue; // _Incoming 등 하위 폴더 제외
                    string file = Path.GetFileNameWithoutExtension(path);
                    if (!file.StartsWith(prefix)) continue;

                    string rest = file.Substring(prefix.Length);
                    bool ne = rest.EndsWith("_NE");
                    if (ne || rest.EndsWith("_SE")) rest = rest.Substring(0, rest.Length - 3);
                    string anim = rest.ToLowerInvariant();

                    var sprites = LoadFrames(path);
                    if (sprites.Length == 0)
                    {
                        Debug.LogWarning($"[AnimSet] 스프라이트 없음(슬라이스 확인): {path}");
                        warnings++;
                        continue;
                    }

                    clips.TryGetValue(anim, out var pair);
                    if (ne) pair.ne = sprites; else pair.se = sprites;
                    clips[anim] = pair;
                }

                foreach (var kv in clips)
                {
                    if (kv.Value.se == null)
                    {
                        Debug.LogWarning($"[AnimSet] {setName}.{kv.Key}: SE가 없음 (NE만 있음)");
                        warnings++;
                    }
                    else if (kv.Value.ne != null && kv.Value.ne.Length != kv.Value.se.Length)
                    {
                        Debug.LogWarning($"[AnimSet] {setName}.{kv.Key}: SE {kv.Value.se.Length}프레임 ≠ NE {kv.Value.ne.Length}프레임");
                        warnings++;
                    }
                }

                WriteAsset(setName, clips);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AnimSet] 세트 {Sets.Length}개 갱신 → {OutDir} (경고 {warnings})");
            return warnings;
        }

        /// <summary>파일의 스프라이트를 이름 끝 번호(_0, _1, ...) 순서로. 단일 스프라이트면 그것 하나.</summary>
        private static Sprite[] LoadFrames(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s =>
                {
                    int i = s.name.LastIndexOf('_');
                    return i >= 0 && int.TryParse(s.name.Substring(i + 1), out int n) ? n : 0;
                })
                .ToArray();
        }

        private static void WriteAsset(string setName, SortedDictionary<string, (Sprite[] se, Sprite[] ne)> clips)
        {
            string assetPath = $"{OutDir}/Anim_{setName}.asset";
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(assetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteAnimationSet>();
                AssetDatabase.CreateAsset(set, assetPath);
            }

            var so = new SerializedObject(set);
            var arr = so.FindProperty("clips");

            // 기존 fps·loop 보존
            var keep = new Dictionary<string, (float fps, bool loop)>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                keep[e.FindPropertyRelative("name").stringValue] =
                    (e.FindPropertyRelative("fps").floatValue, e.FindPropertyRelative("loop").boolValue);
            }

            arr.arraySize = clips.Count;
            int idx = 0;
            foreach (var kv in clips)
            {
                var e = arr.GetArrayElementAtIndex(idx++);
                e.FindPropertyRelative("name").stringValue = kv.Key;
                bool had = keep.TryGetValue(kv.Key, out var old);
                e.FindPropertyRelative("fps").floatValue = had ? old.fps : DefaultFps;
                e.FindPropertyRelative("loop").boolValue = had ? old.loop : LoopClips.Contains(kv.Key);
                SetSprites(e.FindPropertyRelative("se"), kv.Value.se);
                SetSprites(e.FindPropertyRelative("ne"), kv.Value.ne);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
        }

        private static void SetSprites(SerializedProperty prop, Sprite[] sprites)
        {
            sprites ??= System.Array.Empty<Sprite>();
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 스테이지별 8방향 몬스터 모델(Anim_EnemyModelStage1~3)의 색을 바꾼 사본을 굽는다 (2026-12-03 몬스터 타입 색 구분).
    /// 원본이 이미 진한 빨강·분홍이라 SpriteRenderer.color(곱하기)로는 파랑·노랑을 낼 수 없어서, 픽셀 HSV를 바꾼 PNG를 만든다.
    /// - PNG는 원본 .meta를 복사해 같은 슬라이스(스프라이트 fileID)를 유지하고 guid만 새로 준다.
    /// - SpriteAnimationSet도 원본을 복사해 텍스처 guid만 바꾼다 → Anim_EnemyModel_<타입>.asset
    /// - 해당 EnemyData.spriteSet에 꽂는다. 다시 실행하면 같은 guid로 덮어쓴다.
    /// </summary>
    public static class EnemyColorVariantBaker
    {
        private const string SetDir = "Assets/_Project/04.Data/SpriteSets/";
        private const string DataDir = "Assets/_Project/04.Data/Enemies/";
        private const string OutDir = "Assets/_Project/05.Art/Enemies/Variants/";
        private const string SetScriptGuid = "c2d61f5c8e1e6e64ca2a36a73e94c25f";

        private struct Variant
        {
            public string name;      // 파일 접미사, EnemyData 이름의 Enemy_ 뒤
            public string sourceSet; // Anim_EnemyModelStageN
            public float hueShift;   // 0~1 회전
            public float satMul;
            public float valMul;

            public Variant(string name, string sourceSet, float hueShift, float satMul, float valMul)
            {
                this.name = name;
                this.sourceSet = sourceSet;
                this.hueShift = hueShift;
                this.satMul = satMul;
                this.valMul = valMul;
            }
        }

        // 빨강 병정은 원본 그대로. 나머지는 원본 색(병정 빨강, 상자 진홍, 인형 분홍)에서 돌린다.
        private static readonly Variant[] Variants =
        {
            new Variant("SoldierBlue", "Anim_EnemyModelStage1", 0.60f, 1.0f, 1.15f),
            new Variant("JackBoxYellow", "Anim_EnemyModelStage2", 0.19f, 1.0f, 1.45f),
            new Variant("JackBoxPurple", "Anim_EnemyModelStage2", -0.17f, 1.0f, 1.15f),
            new Variant("DollWhite", "Anim_EnemyModelStage3", 0f, 0.12f, 1.35f),
            new Variant("DollGold", "Anim_EnemyModelStage3", 0.22f, 1.15f, 1.2f),
        };

        [MenuItem("Nightmare Teddy/Bake Enemy Color Variants")]
        public static void BakeAll()
        {
            Directory.CreateDirectory(OutDir);
            var setPaths = new Dictionary<string, string>();
            foreach (var v in Variants) setPaths[v.name] = BakeVariant(v);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            foreach (var v in Variants)
            {
                var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(setPaths[v.name]);
                var data = AssetDatabase.LoadAssetAtPath<EnemyData>(DataDir + "Enemy_" + v.name + ".asset");
                if (set == null || data == null)
                {
                    Debug.LogError($"[EnemyColorVariantBaker] {v.name}: 세트 또는 EnemyData를 찾지 못함");
                    continue;
                }
                data.spriteSet = set;
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnemyColorVariantBaker] 색상 변형 {Variants.Length}종을 구웠습니다.");
        }

        private static string BakeVariant(Variant v)
        {
            string sourceSetPath = SetDir + v.sourceSet + ".asset";
            string setText = File.ReadAllText(sourceSetPath);
            var guidMap = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(setText, @"guid: ([0-9a-f]{32})"))
            {
                string guid = m.Groups[1].Value;
                if (guid == SetScriptGuid || guidMap.ContainsKey(guid)) continue;
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(texPath) || !texPath.EndsWith(".png")) continue;
                guidMap[guid] = BakeTexture(texPath, v);
            }

            foreach (var pair in guidMap) setText = setText.Replace(pair.Key, pair.Value);
            string setName = "Anim_EnemyModel_" + v.name;
            setText = Regex.Replace(setText, @"m_Name: .*", "m_Name: " + setName);
            string setPath = SetDir + setName + ".asset";
            WriteWithMeta(setPath, File.ReadAllText(sourceSetPath + ".meta"), () => File.WriteAllText(setPath, setText));
            return setPath;
        }

        private static string BakeTexture(string sourcePath, Variant v)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(sourcePath));
            var pixels = tex.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0) continue;
                Color.RGBToHSV(p, out float h, out float s, out float val);
                h = Mathf.Repeat(h + v.hueShift, 1f);
                s = Mathf.Clamp01(s * v.satMul);
                val = Mathf.Clamp01(val * v.valMul);
                Color32 c = Color.HSVToRGB(h, s, val);
                c.a = p.a;
                pixels[i] = c;
            }
            tex.SetPixels32(pixels);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string outPath = OutDir + Path.GetFileNameWithoutExtension(sourcePath) + "_" + v.name + ".png";
            return WriteWithMeta(outPath, File.ReadAllText(sourcePath + ".meta"), () => File.WriteAllBytes(outPath, png));
        }

        /// <summary>원본 .meta를 복사하되 guid는 새로 (이미 있으면 기존 guid 유지). 쓴 에셋의 guid를 돌려준다.</summary>
        private static string WriteWithMeta(string path, string sourceMeta, System.Action writeAsset)
        {
            string metaPath = path + ".meta";
            string guid = null;
            if (File.Exists(metaPath))
            {
                var existing = Regex.Match(File.ReadAllText(metaPath), @"guid: ([0-9a-f]{32})");
                if (existing.Success) guid = existing.Groups[1].Value;
            }
            guid ??= GUID.Generate().ToString();
            // 메타를 먼저 써야 PixelArtImporter가 새 에셋으로 보고 설정을 덮어쓰지 않는다
            File.WriteAllText(metaPath, Regex.Replace(sourceMeta, @"guid: [0-9a-f]{32}", "guid: " + guid, RegexOptions.None, System.TimeSpan.FromSeconds(1)));
            writeAsset();
            return guid;
        }
    }
}

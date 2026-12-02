using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 가로 스트립 스프라이트 시트(애니 1개 = 1줄)를 프레임 단위로 자른다. 피벗은 발밑 중앙(Bottom Center).
    /// 프레임 폭은 파일 이름 접두어로 정한다 (노션 개발 기획서 문서 14 캔버스 규격). 표에 없는 이름은 건너뛴다.
    /// 임시 리소스와 실제 아트(혜빈) 모두 같은 규칙으로 자른다. 이미 자른 시트도 다시 자르면 덮어쓴다.
    /// </summary>
    public static class SpriteStripSlicer
    {
        private const string ArtRoot = "Assets/_Project/Art";

        // 접두어 → 프레임 폭(px). 긴 접두어가 먼저 맞도록 순서 유지.
        private static readonly (string prefix, int width)[] FrameWidths =
        {
            ("teddy_", 48),
            ("soldier_", 32),
            ("jackbox_", 32),
            ("doll_", 32),
            ("boss_", 80),
            ("child_", 48),
            ("door_exit_open", 32),
        };

        [MenuItem("Nightmare Teddy/Art/Slice All Character Strips")]
        public static void SliceAll()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot + "/Player", ArtRoot + "/Enemies", ArtRoot + "/Boss", ArtRoot + "/Tiles" }))
            {
                if (Slice(AssetDatabase.GUIDToAssetPath(guid))) count++;
            }
            Debug.Log($"[SpriteStripSlicer] {count}개 시트를 잘랐습니다.");
        }

        [MenuItem("Assets/Nightmare Teddy/Slice Strip (Bottom Center)")]
        public static void SliceSelected()
        {
            foreach (var obj in Selection.objects)
            {
                Slice(AssetDatabase.GetAssetPath(obj));
            }
        }

        public static bool Slice(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return false;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return false;

            string name = Path.GetFileNameWithoutExtension(path);
            int frameWidth = 0;
            foreach (var (prefix, width) in FrameWidths)
            {
                if (name.StartsWith(prefix)) { frameWidth = width; break; }
            }
            // 타일 폴더는 표에 있는 스트립(문 열림)만 자르고, 나머지(바닥·벽·테두리)는 단일 스프라이트 + 중앙 피벗으로 맞춘다.
            if (frameWidth == 0)
            {
                if (path.Contains("/Tiles/"))
                {
                    if (importer.spriteImportMode == SpriteImportMode.Single) return false;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                    return true;
                }
                // 표에 없는 이름(다른 역할이 만든 파일 등)은 건드리지 않는다.
                return false;
            }
            if (tex.width % frameWidth != 0)
            {
                Debug.LogWarning($"[SpriteStripSlicer] {path}: 폭 {tex.width}이 프레임 폭 {frameWidth}의 배수가 아닙니다. 건너뜁니다.");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // 같은 이름의 기존 스프라이트 ID를 재사용해 애니메이션 클립 참조가 끊기지 않게 한다.
            var existing = new Dictionary<string, GUID>();
            foreach (var r in provider.GetSpriteRects()) existing[r.name] = r.spriteID;

            int frames = tex.width / frameWidth;
            var rects = new List<SpriteRect>();
            var pairs = new List<SpriteNameFileIdPair>();
            for (int i = 0; i < frames; i++)
            {
                string spriteName = $"{name}_{i}";
                var id = existing.TryGetValue(spriteName, out var old) ? old : GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = spriteName,
                    rect = new Rect(i * frameWidth, 0, frameWidth, tex.height),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f),
                    spriteID = id,
                });
                pairs.Add(new SpriteNameFileIdPair(spriteName, id));
            }

            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }
    }
}

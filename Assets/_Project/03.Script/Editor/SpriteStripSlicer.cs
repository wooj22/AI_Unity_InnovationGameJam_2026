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
        private const string ArtRoot = "Assets/_Project/05.Art";

        // 벽 타일·출구 문 피벗: 32x48 이미지의 아래 32x16 바닥 마름모 중심 (16, 8)px = (0.5, 8/48). 문은 이 점이 NE 벽 밑선 위의 문 가운데다.
        private const float WallPivotY = 8f / 48f;

        // 접두어 → 프레임 폭(px), 피벗 Y(0 = 발밑 중앙). 긴 접두어가 먼저 맞도록 순서 유지.
        private static readonly (string prefix, int width, float pivotY)[] FrameWidths =
        {
            ("teddy_", 48, 0f),
            ("soldier_", 32, 0f),
            ("jackbox_", 32, 0f),
            ("doll_", 32, 0f),
            ("boss_", 80, 0f),
            ("child_", 48, 0f),
            ("door_exit_open", 32, WallPivotY),
            ("door_exit_closed", 32, WallPivotY),
            // 아이템·이펙트 (문서 14 §5). 바닥에 놓이는 것은 발밑, 공중 이펙트는 중앙 피벗.
            ("item_battery_small", 16, 0f),
            ("item_battery_big", 24, 0f),
            ("fx_slash_", 64, 0.5f),
            ("fx_wing_spark", 16, 0.5f),
            ("fx_charge_glow", 16, 0.5f),
            ("fx_dash_dust", 16, 0f),
            ("fx_fluff_cloud", 32, 0f),
            ("fx_debris_", 8, 0.5f),
            ("fx_floor_", 16, 0.5f),
            ("ui_door_arrow", 16, 0.5f),
            // 바닥 장식 (문서 14 §4). 레일은 바닥에 깔리는 32x16 데칼이라 중앙 피벗.
            ("deco_rail", 32, 0.5f),
            ("deco_", 32, 0f),
        };

        [MenuItem("Nightmare Teddy/Art/Slice All Character Strips")]
        public static void SliceAll()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot + "/Player", ArtRoot + "/Enemies", ArtRoot + "/Boss", ArtRoot + "/Tiles", ArtRoot + "/Effects", ArtRoot + "/UI" }))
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

        /// <summary>슬라이서가 이 파일 이름을 몇 px 프레임으로 자르는지. 표에 없으면 0 (ArtSpecValidator가 교차 확인).</summary>
        public static int GetFrameWidth(string fileName)
        {
            foreach (var (prefix, width, _) in FrameWidths)
            {
                if (fileName.StartsWith(prefix)) return width;
            }
            return 0;
        }

        public static bool Slice(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return false;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return false;

            string name = Path.GetFileNameWithoutExtension(path);
            int frameWidth = 0;
            float pivotY = 0f;
            foreach (var (prefix, width, py) in FrameWidths)
            {
                if (name.StartsWith(prefix)) { frameWidth = width; pivotY = py; break; }
            }
            // 타일·UI 폴더에서 표에 없는 파일은 단일 스프라이트로 둔다. 바닥·테두리·UI는 중앙 피벗, 벽·모서리는 바닥 마름모 중심 피벗, 버튼은 9-슬라이스 테두리 4px.
            if (frameWidth == 0)
            {
                if (path.Contains("/Tiles/") || path.Contains("/UI/"))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    if (name.Contains("_wall"))
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = new Vector2(0.5f, WallPivotY);
                    }
                    else
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.Center;
                    }
                    if (name.StartsWith("ui_button_")) settings.spriteBorder = new Vector4(4, 4, 4, 4);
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
                    alignment = pivotY == 0f ? SpriteAlignment.BottomCenter : SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY),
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

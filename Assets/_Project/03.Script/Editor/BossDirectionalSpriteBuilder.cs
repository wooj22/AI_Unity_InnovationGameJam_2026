using System.Collections.Generic;
using System.Linq;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    public static class BossDirectionalSpriteBuilder
    {
        private const string AtlasPath = "Assets/_Project/05.Art/Boss/ToyKingDirectional.png";
        private const string SetPath = "Assets/_Project/04.Data/SpriteSets/Anim_Boss.asset";
        private const int Width = 80, Height = 96, FrameCount = 4;
        private static readonly Dir8[] Directions = { Dir8.E, Dir8.NE, Dir8.N, Dir8.NW, Dir8.W, Dir8.SW, Dir8.S, Dir8.SE };
        private static readonly string[] Clips = { "walk", "summon" };

        [MenuItem("Nightmare Teddy/Art/Build Boss Directional Set")]
        public static void Build()
        {
            if (!TryBuild()) Debug.LogError("[Boss sprites] 방향별 아틀라스 또는 Anim_Boss가 없습니다.");
        }

        internal static bool TryBuild()
        {
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(SetPath);
            if (importer == null || set == null || Clips.Any(name => set.Find(name) == null)) return false;

            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var ids = provider.GetSpriteRects().ToDictionary(sprite => sprite.name, sprite => sprite.spriteID);
            var rects = new List<SpriteRect>();
            var pairs = new List<SpriteNameFileIdPair>();
            for (int clip = 0; clip < Clips.Length; clip++)
            for (int frame = 0; frame < FrameCount; frame++)
            for (int column = 0; column < Directions.Length; column++)
            {
                string name = Name(Clips[clip], Directions[column], frame);
                var id = ids.TryGetValue(name, out var prior) ? prior : GUID.Generate();
                int row = (Clips.Length - clip) * FrameCount - frame - 1;
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(column * Width, row * Height, Width, Height),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f),
                    spriteID = id
                });
                pairs.Add(new SpriteNameFileIdPair(name, id));
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();

            var sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            var serialized = new SerializedObject(set);
            var clips = serialized.FindProperty("clips");
            serialized.FindProperty("eightDirectional").boolValue = true;
            for (int i = 0; i < clips.arraySize; i++)
            {
                var clip = clips.GetArrayElementAtIndex(i);
                string name = clip.FindPropertyRelative("name").stringValue;
                if (!Clips.Contains(name)) continue;
                foreach (Dir8 direction in Directions)
                {
                    var frames = clip.FindPropertyRelative(direction.ToString().ToLowerInvariant());
                    frames.arraySize = FrameCount;
                    for (int frame = 0; frame < FrameCount; frame++)
                        frames.GetArrayElementAtIndex(frame).objectReferenceValue = sprites[Name(name, direction, frame)];
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return true;
        }

        private static string Name(string clip, Dir8 direction, int frame) => $"toy_king_{clip}_{direction}_{frame}";
    }
}

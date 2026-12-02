using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// Assets/_Project/05.Art/ 아래로 들어오는 이미지에 픽셀 아트용 임포트 설정을 자동 적용한다.
    /// 처음 임포트될 때만 적용하므로, 이후 인스펙터에서 바꾼 값은 유지된다.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/05.Art/";
        private const float PixelsPerUnit = 32f;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            var importer = (TextureImporter)assetImporter;

            // 이미 한 번 임포트된 에셋은 건드리지 않는다 (수동 조정 보존).
            if (!importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }
    }
}

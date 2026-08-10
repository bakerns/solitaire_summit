using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    public sealed class SolitaireSummitTextureImportSettings : AssetPostprocessor
    {
        private const string ResourcePrefix = "Assets/Resources/SolitaireSummit/";
        private const string TilePrefix = "Assets/Resources/SolitaireSummit/tiles/";
        private const string TileBodyPrefix = "Assets/Resources/SolitaireSummit/tile_body/";
        private const int DefaultMaxTextureSize = 2048;
        private const int TileMaxTextureSize = 4096;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ResourcePrefix) || !assetPath.EndsWith(".png"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = assetPath.StartsWith(TileBodyPrefix) ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.mipMapsPreserveCoverage = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = IsTileAsset(assetPath) ? TileMaxTextureSize : DefaultMaxTextureSize;
            if (assetPath.StartsWith(TileBodyPrefix))
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
            }

            if (IsTileAsset(assetPath))
            {
                ApplyTilePlatformSettings(importer, "DefaultTexturePlatform");
                ApplyTilePlatformSettings(importer, "Standalone");
                ApplyTilePlatformSettings(importer, "WebGL");
                ApplyTilePlatformSettings(importer, "iPhone");
                ApplyTilePlatformSettings(importer, "Android");
            }
        }

        private static void ApplyTilePlatformSettings(TextureImporter importer, string buildTarget)
        {
            var settings = importer.GetPlatformTextureSettings(buildTarget);
            settings.name = buildTarget;
            settings.overridden = buildTarget != "DefaultTexturePlatform";
            settings.maxTextureSize = TileMaxTextureSize;
            settings.format = TextureImporterFormat.RGBA32;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.compressionQuality = 100;
            importer.SetPlatformTextureSettings(settings);
        }

        private static bool IsTileAsset(string path)
        {
            return path.StartsWith(TilePrefix) ||
                   path.StartsWith(TileBodyPrefix);
        }
    }
}

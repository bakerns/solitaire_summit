using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    public sealed class SolivereTextureImportSettings : AssetPostprocessor
    {
        private const string ResourcePrefix = "Assets/Resources/Solivere/";
        private const string TilePrefix = "Assets/Resources/Solivere/tiles/";
        private const string TileBodyPrefix = "Assets/Resources/Solivere/tile_body/";
        private const string LevelMapPrefix = "Assets/Resources/Solivere/ui/level_map/";
        private const string ButtonTemplatePrefix = "Assets/Resources/Solivere/ui/buttons/";
        private const int DefaultMaxTextureSize = 2048;
        private const int TileMaxTextureSize = 4096;
        private const int LevelMapMaxTextureSize = 4096;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ResourcePrefix) || !assetPath.EndsWith(".png"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = assetPath.StartsWith(TileBodyPrefix) || IsButtonTemplateAsset(assetPath)
                ? TextureImporterType.Sprite
                : TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = IsTileAsset(assetPath)
                ? TileMaxTextureSize
                : (IsLevelMapAsset(assetPath) ? LevelMapMaxTextureSize : DefaultMaxTextureSize);

            if (IsLevelMapNodeAsset(assetPath))
            {
                importer.mipmapEnabled = true;
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.5f;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 2;
            }
            else
            {
                importer.mipmapEnabled = false;
                importer.mipMapsPreserveCoverage = false;
                importer.filterMode = FilterMode.Bilinear;
            }
            if (assetPath.StartsWith(TileBodyPrefix))
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
            }

            if (IsButtonTemplateAsset(assetPath) || IsReadableKitAsset(assetPath))
            {
                importer.isReadable = true;
            }

            if (IsButtonTemplateAsset(assetPath))
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 200f;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
            }

            if (IsTileAsset(assetPath) || IsLevelMapAsset(assetPath))
            {
                ApplyLargeTexturePlatformSettings(importer, "DefaultTexturePlatform", IsTileAsset(assetPath) ? TileMaxTextureSize : LevelMapMaxTextureSize);
                ApplyLargeTexturePlatformSettings(importer, "Standalone", IsTileAsset(assetPath) ? TileMaxTextureSize : LevelMapMaxTextureSize);
                ApplyLargeTexturePlatformSettings(importer, "WebGL", IsTileAsset(assetPath) ? TileMaxTextureSize : LevelMapMaxTextureSize);
                ApplyLargeTexturePlatformSettings(importer, "iPhone", IsTileAsset(assetPath) ? TileMaxTextureSize : LevelMapMaxTextureSize);
                ApplyLargeTexturePlatformSettings(importer, "Android", IsTileAsset(assetPath) ? TileMaxTextureSize : LevelMapMaxTextureSize);
            }
        }

        private static void ApplyLargeTexturePlatformSettings(TextureImporter importer, string buildTarget, int maxTextureSize)
        {
            var settings = importer.GetPlatformTextureSettings(buildTarget);
            settings.name = buildTarget;
            settings.overridden = buildTarget != "DefaultTexturePlatform";
            settings.maxTextureSize = maxTextureSize;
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

        private static bool IsLevelMapAsset(string path)
        {
            return path.StartsWith(LevelMapPrefix);
        }

        private static bool IsLevelMapNodeAsset(string path)
        {
            return path.StartsWith(LevelMapPrefix + "nodes/");
        }

        private static bool IsButtonTemplateAsset(string path)
        {
            return path.StartsWith(ButtonTemplatePrefix);
        }

        private static bool IsReadableKitAsset(string path)
        {
            return path.StartsWith(TilePrefix) ||
                   path.StartsWith(TileBodyPrefix) ||
                   path.EndsWith("/ui/gameplay/progress_bar.png");
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    public static class SummitLevelMapAssetSync
    {
        public const string World1SourcePath = "/Users/nicholasbaker/summit-assets/ground-sheets/ground_sheet_001.png";
        public const string World1LegacySourcePath = "/Users/nicholasbaker/ComfyUI-Shared/output/map_assets/worlds/ground_sheet_001.png";
        public const string World1DestPath = "Assets/Resources/Solivere/ui/level_map/worlds/ground_sheet_001.png";
        public const string LevelNodesSourceDir = "/Users/nicholasbaker/summit-assets/level-nodes";
        public const string LevelNodesDestDir = "Assets/Resources/Solivere/ui/level_map/nodes";

        private static readonly string[] LevelNodeFileNames =
        {
            "level_node_current.png",
            "level_node_locked.png",
            "level_node_completed.png"
        };

        [MenuItem("Solivere/Import Level Map Assets")]
        public static void ImportLevelMapAssetsMenu()
        {
            var importedGround = SyncWorld1GroundSheetIfNeeded();
            var importedNodes = SyncLevelNodeSpritesIfNeeded();
            if (!importedGround && !importedNodes)
            {
                Debug.LogWarning(
                    "Level map assets were not imported. Expected sources in " +
                    "/Users/nicholasbaker/summit-assets and destinations under Assets/Resources/Solivere/ui/level_map.");
            }
        }

        public static bool SyncWorld1GroundSheetIfNeeded()
        {
            return CopyIfMissing(ResolveWorld1SourcePath(), World1DestPath, "World 1 ground sheet");
        }

        public static bool SyncLevelNodeSpritesIfNeeded()
        {
            var importedAny = false;
            foreach (var fileName in LevelNodeFileNames)
            {
                var source = Path.Combine(LevelNodesSourceDir, fileName);
                var dest = Path.Combine(LevelNodesDestDir, fileName).Replace('\\', '/');
                importedAny |= CopyIfMissing(source, dest, fileName);
            }

            return importedAny || AllLevelNodeDestinationsExist();
        }

        private static string ResolveWorld1SourcePath()
        {
            if (File.Exists(World1SourcePath))
            {
                return World1SourcePath;
            }

            return World1LegacySourcePath;
        }

        private static bool AllLevelNodeDestinationsExist()
        {
            foreach (var fileName in LevelNodeFileNames)
            {
                var dest = Path.GetFullPath(Path.Combine(LevelNodesDestDir, fileName));
                if (!File.Exists(dest))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CopyIfMissing(string sourcePath, string destPath, string label)
        {
            var destFullPath = Path.GetFullPath(destPath);
            Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));
            if (File.Exists(destFullPath))
            {
                return true;
            }

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                return false;
            }

            File.Copy(sourcePath, destFullPath, overwrite: false);
            AssetDatabase.ImportAsset(destPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("Imported " + label + " to " + destPath);
            return true;
        }
    }
}

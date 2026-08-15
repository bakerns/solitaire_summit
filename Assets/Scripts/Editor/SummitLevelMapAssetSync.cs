using System.IO;
using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    [InitializeOnLoad]
    public static class SummitLevelMapAssetSync
    {
        public const string World1SourcePath = "/Users/nicholasbaker/ComfyUI-Shared/output/map_assets/worlds/ground_sheet_001.png";
        public const string World1DestPath = "Assets/Resources/SolitaireSummit/ui/level_map/worlds/ground_sheet_001.png";

        static SummitLevelMapAssetSync()
        {
            EditorApplication.delayCall += SyncWorld1GroundSheetIfNeeded;
        }

        [MenuItem("Solitaire Summit/Import World 1 Ground Sheet")]
        public static void ImportWorld1GroundSheetMenu()
        {
            if (!SyncWorld1GroundSheetIfNeeded())
            {
                Debug.LogWarning(
                    "World 1 ground sheet was not imported. Expected source at " + World1SourcePath +
                    " or an existing asset at " + World1DestPath + ".");
            }
        }

        public static bool SyncWorld1GroundSheetIfNeeded()
        {
            var destFullPath = Path.GetFullPath(World1DestPath);
            Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));

            if (File.Exists(destFullPath))
            {
                return true;
            }

            if (!File.Exists(World1SourcePath))
            {
                return false;
            }

            File.Copy(World1SourcePath, destFullPath, overwrite: false);
            AssetDatabase.ImportAsset(World1DestPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("Imported World 1 ground sheet to " + World1DestPath);
            return true;
        }
    }
}

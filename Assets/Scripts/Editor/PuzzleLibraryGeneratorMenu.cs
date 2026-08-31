using System;
using System.IO;
using SolitaireSummit.Core;
using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    public static class PuzzleLibraryGeneratorMenu
    {
        public const string ResourcePath = "Assets/Resources/Solivere/data/puzzle_library.json";
        public const int DefaultScanStartSeed = 1;
        public const int DefaultScanCount = 8000;
        public const int PuzzlesPerLevel = PuzzleLibraryBuilder.DefaultPuzzlesPerLevel;

        [MenuItem("Solivere/Progression/Generate Puzzle Library")]
        public static void GenerateDefaultLibrary()
        {
            GenerateLibrary(ResourcePath, DefaultScanStartSeed, DefaultScanCount, SummitLevelCatalog.LevelCount, PuzzlesPerLevel);
        }

        public static void GenerateLibrary(string outputPath, int startSeed, int scanCount, int levelCount, int puzzlesPerLevel)
        {
            try
            {
                var analyzed = 0;
                var pool = PuzzleLibraryBuilder.ScanSeeds(startSeed, scanCount, seed =>
                {
                    analyzed++;
                    if (analyzed == 1 || analyzed % 25 == 0)
                    {
                        var cancel = EditorUtility.DisplayCancelableProgressBar(
                            "Generating Puzzle Library",
                            "Analyzing seed " + seed + " (" + analyzed + "/" + scanCount + ")",
                            analyzed / (float)scanCount);
                        if (cancel)
                        {
                            throw new OperationCanceledException();
                        }
                    }

                    return PuzzleDifficultyEvaluator.AnalyzeStandard(seed);
                });

                EditorUtility.DisplayProgressBar("Generating Puzzle Library", "Assigning seeds to levels", 1f);
                var library = PuzzleLibraryBuilder.Assign(pool, levelCount, puzzlesPerLevel);
                var directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(outputPath, library.ToJson());
                AssetDatabase.Refresh();
                SummitLevelCatalog.SetLibrary(library);
                Debug.Log(
                    "Generated SolitaireSummit puzzle library with " +
                    library.PuzzleCount + " puzzles across " +
                    library.LevelCount + " levels at " + outputPath);
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("Puzzle library generation canceled.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}

using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class PuzzleLibraryBootstrap
    {
        public const string ResourcePath = "Solivere/data/puzzle_library";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrEmpty(asset.text))
            {
                return;
            }

            var parsed = PuzzleLibrary.Parse(asset.text);
            SummitLevelCatalog.SetLibrary(
                parsed.PuzzleCount == 0
                    ? parsed
                    : PuzzleLibraryBuilder.Assign(parsed.AllPuzzles()));
        }
    }
}

using System;
using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public static class DeckBuilder
    {
        public static readonly string[] DefaultShapes =
        {
            "spade",
            "club",
            "diamond",
            "heart",
            "fleur",
            "star"
        };

        public static List<TileDef> BuildDeck(
            object seed,
            IReadOnlyList<string> shapes = null,
            int totalTileCount = 52,
            bool includeCompleteTiles = true,
            int completeTileCount = 4)
        {
            var rng = new LcgRng(seed);
            return BuildDeck(rng, shapes, totalTileCount, includeCompleteTiles, completeTileCount);
        }

        public static List<TileDef> BuildDeck(
            LcgRng rng,
            IReadOnlyList<string> shapes = null,
            int totalTileCount = 52,
            bool includeCompleteTiles = true,
            int completeTileCount = 4)
        {
            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }

            var sourceShapes = CopyShapes(shapes);
            var requestedCompleteCount = includeCompleteTiles ? completeTileCount : 0;
            var actualCompleteCount = Math.Max(0, Math.Min(requestedCompleteCount, totalTileCount));
            var pairTileCount = totalTileCount - actualCompleteCount;

            if (pairTileCount % 2 != 0)
            {
                throw new InvalidOperationException("Deck configuration requires an even number of non-complete tiles.");
            }

            var deck = new List<TileDef>(totalTileCount);
            var shapeIndex = 0;
            while (deck.Count < pairTileCount)
            {
                var shape = sourceShapes[shapeIndex];
                deck.Add(new TileDef(shape, TileState.Right));
                deck.Add(new TileDef(shape, TileState.Left));
                shapeIndex++;
                if (shapeIndex >= sourceShapes.Count)
                {
                    shapeIndex = 0;
                }
            }

            for (var i = 0; i < actualCompleteCount; i++)
            {
                var shape = sourceShapes[rng.NextInt(sourceShapes.Count) - 1];
                deck.Add(new TileDef(shape, TileState.Complete));
            }

            Shuffle(deck, rng);
            return deck;
        }

        private static List<string> CopyShapes(IReadOnlyList<string> shapes)
        {
            var source = shapes == null || shapes.Count == 0 ? DefaultShapes : shapes;
            var result = new List<string>(source.Count);
            for (var i = 0; i < source.Count; i++)
            {
                result.Add(string.IsNullOrWhiteSpace(source[i]) ? "spade" : source[i].ToLowerInvariant());
            }

            return result;
        }

        private static void Shuffle<T>(IList<T> values, LcgRng rng)
        {
            for (var i = values.Count - 1; i >= 1; i--)
            {
                var j = rng.NextInt(i + 1) - 1;
                (values[i], values[j]) = (values[j], values[i]);
            }
        }
    }
}

using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public sealed class GameRoundSnapshot
    {
        public int[] BoardTiles { get; set; }
        public List<int> StockPile { get; set; }
        public List<int> WastePile { get; set; }
        public int? HoldTileId { get; set; }
        public ScoringState Scoring { get; set; }
        public int PyramidRemovedCount { get; set; }
        public bool GameCompleted { get; set; }
        public bool GameFinalized { get; set; }
        public double RemainingSeconds { get; set; }
        public List<TileSnapshot> Tiles { get; set; }
    }

    public readonly struct TileSnapshot
    {
        public TileSnapshot(int id, bool isRemoved, int? boardSlot, bool inHold, bool inDrawPile)
        {
            Id = id;
            IsRemoved = isRemoved;
            BoardSlot = boardSlot;
            InHold = inHold;
            InDrawPile = inDrawPile;
        }

        public int Id { get; }
        public bool IsRemoved { get; }
        public int? BoardSlot { get; }
        public bool InHold { get; }
        public bool InDrawPile { get; }
    }
}

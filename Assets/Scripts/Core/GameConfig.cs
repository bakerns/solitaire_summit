namespace SolitaireSummit.Core
{
    public sealed class GameConfig
    {
        public BoardLayout Board { get; set; } = BoardLayout.Pyramid(1, 2, 3, 4, 5, 6, 7);
        public string[] Shapes { get; set; } = DeckBuilder.DefaultShapes;
        public int DrawPileCount { get; set; } = 24;
        public bool IncludeCompleteTiles { get; set; } = true;
        public int CompleteTileCount { get; set; } = 4;
        public int TimerLengthSeconds { get; set; } = 4 * 60;
        public int DrawCount { get; set; } = 3;
        public bool HoldEnabled { get; set; } = true;
        public bool UndoEnabled { get; set; } = true;
        public ScoringRules Scoring { get; set; } = ScoringRules.Default;

        public int TotalTileCount => Board.TotalTiles + DrawPileCount;

        public static GameConfig Standard()
        {
            return new GameConfig();
        }
    }
}

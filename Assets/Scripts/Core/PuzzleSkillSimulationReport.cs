namespace SolitaireSummit.Core
{
    public readonly struct PuzzleSkillSimulationReport
    {
        public PuzzleSkillSimulationReport(
            PlayerSkillProfile profile,
            bool solved,
            int moves,
            int draws,
            int redraws,
            int pyramidRemoved,
            int totalPyramidTiles,
            int scoreBeforeFinal,
            int estimatedFinalScore,
            int terminalAvailableActions,
            int maxStreak,
            int scarceDecisionCount,
            int stallCount)
        {
            Profile = profile;
            Solved = solved;
            Moves = moves;
            Draws = draws;
            Redraws = redraws;
            PyramidRemoved = pyramidRemoved;
            TotalPyramidTiles = totalPyramidTiles;
            ScoreBeforeFinal = scoreBeforeFinal;
            EstimatedFinalScore = estimatedFinalScore;
            TerminalAvailableActions = terminalAvailableActions;
            MaxStreak = maxStreak;
            ScarceDecisionCount = scarceDecisionCount;
            StallCount = stallCount;
        }

        public PlayerSkillProfile Profile { get; }
        public bool Solved { get; }
        public int Moves { get; }
        public int Draws { get; }
        public int Redraws { get; }
        public int PyramidRemoved { get; }
        public int TotalPyramidTiles { get; }
        public double PyramidClearRate => TotalPyramidTiles <= 0 ? 0 : PyramidRemoved / (double)TotalPyramidTiles;
        public int ScoreBeforeFinal { get; }
        public int EstimatedFinalScore { get; }
        public int TerminalAvailableActions { get; }
        public int MaxStreak { get; }
        public int ScarceDecisionCount { get; }
        public int StallCount { get; }
    }
}

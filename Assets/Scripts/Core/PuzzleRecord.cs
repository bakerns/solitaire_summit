namespace SolitaireSummit.Core
{
    public readonly struct PuzzleRecord
    {
        public PuzzleRecord(int seed, double difficultyScore, PuzzleDifficultyTier tier, int estimatedTargetScore, int scoreCeiling)
            : this(seed, difficultyScore, tier, estimatedTargetScore, scoreCeiling, difficultyScore)
        {
        }

        public PuzzleRecord(
            int seed,
            double difficultyScore,
            PuzzleDifficultyTier tier,
            int estimatedTargetScore,
            int scoreCeiling,
            double peakDifficultyScore)
        {
            Seed = seed;
            DifficultyScore = difficultyScore;
            Tier = tier;
            EstimatedTargetScore = estimatedTargetScore;
            ScoreCeiling = scoreCeiling;
            PeakDifficultyScore = peakDifficultyScore;
        }

        public int Seed { get; }
        public double DifficultyScore { get; }
        public PuzzleDifficultyTier Tier { get; }
        public int EstimatedTargetScore { get; }
        public int ScoreCeiling { get; }
        public double PeakDifficultyScore { get; }

        public double RankingScore(bool peakTimer)
        {
            return peakTimer ? PeakDifficultyScore : DifficultyScore;
        }

        public static PuzzleRecord FromReport(PuzzleDifficultyReport report)
        {
            var seed = report.Seed is int intSeed ? intSeed : LcgRng.NormalizeSeed(report.Seed);
            if (seed > int.MaxValue)
            {
                seed = seed % int.MaxValue;
            }

            return new PuzzleRecord(
                (int)seed,
                report.DifficultyScore,
                report.Tier,
                report.EstimatedTargetScore,
                report.ScoreCeilingEstimate,
                report.PeakDifficultyScore);
        }
    }
}

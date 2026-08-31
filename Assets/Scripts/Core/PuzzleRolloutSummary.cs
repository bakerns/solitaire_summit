namespace SolitaireSummit.Core
{
    public readonly struct PuzzleRolloutSummary
    {
        public PuzzleRolloutSummary(
            int count,
            int clearedCount,
            int timedOutCount,
            int medianScore,
            int percentile10Score)
        {
            Count = count;
            ClearedCount = clearedCount;
            TimedOutCount = timedOutCount;
            MedianScore = medianScore;
            Percentile10Score = percentile10Score;
        }

        public static PuzzleRolloutSummary Empty { get; } = new PuzzleRolloutSummary(0, 0, 0, 0, 0);

        public int Count { get; }
        public int ClearedCount { get; }
        public int TimedOutCount { get; }
        public int MedianScore { get; }
        public int Percentile10Score { get; }
        public double ClearRate => Count <= 0 ? 0 : ClearedCount / (double)Count;
        public double TimeoutRate => Count <= 0 ? 0 : TimedOutCount / (double)Count;
        public double FailRate => 1.0 - ClearRate;
    }
}

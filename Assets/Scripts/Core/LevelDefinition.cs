namespace SolitaireSummit.Core
{
    public readonly struct LevelDefinition
    {
        public LevelDefinition(int id, object seed, int timeLimitSeconds, int oneStarScore, int twoStarScore, int threeStarScore, double difficultyScore)
        {
            Id = id;
            Seed = seed;
            TimeLimitSeconds = timeLimitSeconds;
            OneStarScore = oneStarScore;
            TwoStarScore = twoStarScore;
            ThreeStarScore = threeStarScore;
            DifficultyScore = difficultyScore;
        }

        public int Id { get; }
        public object Seed { get; }
        public int TimeLimitSeconds { get; }
        public int OneStarScore { get; }
        public int TwoStarScore { get; }
        public int ThreeStarScore { get; }
        public double DifficultyScore { get; }

        public static LevelDefinition PrototypeStandard()
        {
            return new LevelDefinition(
                id: 1,
                seed: 598470533,
                timeLimitSeconds: 240,
                oneStarScore: 2500,
                twoStarScore: 4500,
                threeStarScore: 7000,
                difficultyScore: 1.0);
        }
    }
}

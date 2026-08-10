namespace SolitaireSummit.Core
{
    public readonly struct ScoringRules
    {
        public ScoringRules(
            int matchPoints,
            int streakStep,
            int streakCap,
            int redrawPenalty,
            int stoneRemainingBonus,
            int completionBonus,
            int timeBonusMultiplier)
        {
            MatchPoints = matchPoints;
            StreakStep = streakStep;
            StreakCap = streakCap;
            RedrawPenalty = redrawPenalty;
            StoneRemainingBonus = stoneRemainingBonus;
            CompletionBonus = completionBonus;
            TimeBonusMultiplier = timeBonusMultiplier;
        }

        public int MatchPoints { get; }
        public int StreakStep { get; }
        public int StreakCap { get; }
        public int RedrawPenalty { get; }
        public int StoneRemainingBonus { get; }
        public int CompletionBonus { get; }
        public int TimeBonusMultiplier { get; }

        public static ScoringRules Default => new ScoringRules(
            matchPoints: 50,
            streakStep: 50,
            streakCap: 250,
            redrawPenalty: 50,
            stoneRemainingBonus: 50,
            completionBonus: 1000,
            timeBonusMultiplier: 10);
    }
}

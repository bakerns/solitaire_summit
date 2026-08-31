namespace SolitaireSummit.Core
{
    public readonly struct CampaignProgressUpdate
    {
        public CampaignProgressUpdate(int highestUnlocked, int selectedLevelId, int bestScore, bool unlockedNext)
        {
            HighestUnlocked = highestUnlocked;
            SelectedLevelId = selectedLevelId;
            BestScore = bestScore;
            UnlockedNext = unlockedNext;
        }

        public int HighestUnlocked { get; }
        public int SelectedLevelId { get; }
        public int BestScore { get; }
        public bool UnlockedNext { get; }
    }

    public static class CampaignProgress
    {
        public static int StarsFor(LevelDefinition level, int score)
        {
            if (score >= level.ThreeStarScore && level.ThreeStarScore > 0)
            {
                return 3;
            }

            if (score >= level.TwoStarScore && level.TwoStarScore > 0)
            {
                return 2;
            }

            if (score >= level.OneStarScore && level.OneStarScore > 0)
            {
                return 1;
            }

            return 0;
        }

        public static CampaignProgressUpdate ApplyResult(
            int levelId,
            int score,
            int oneStarScore,
            int previousBest,
            int highestUnlocked,
            int catalogCount)
        {
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            highestUnlocked = SummitLevelCatalog.ClampLevelId(highestUnlocked);
            catalogCount = SummitLevelCatalog.ClampLevelId(catalogCount);
            var bestScore = score > previousBest ? score : previousBest;
            var unlockedNext = score >= oneStarScore &&
                oneStarScore > 0 &&
                levelId >= highestUnlocked &&
                levelId < catalogCount;
            var nextHighest = unlockedNext ? levelId + 1 : highestUnlocked;
            return new CampaignProgressUpdate(nextHighest, nextHighest, bestScore, unlockedNext);
        }
    }
}

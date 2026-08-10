using System;

namespace SolitaireSummit.Core
{
    public static class StarCalculator
    {
        public static int CalculateStars(int score, int targetScore, int approximateScore)
        {
            if (targetScore <= 0 || score < targetScore)
            {
                return 0;
            }

            if (approximateScore <= targetScore)
            {
                return 1;
            }

            var twoStarScore = targetScore + ((approximateScore - targetScore) * 0.5);
            if (score >= approximateScore)
            {
                return 3;
            }

            return score >= twoStarScore ? 2 : 1;
        }

        public static StarThresholds GetThresholds(int targetScore, int approximateScore)
        {
            if (targetScore <= 0)
            {
                return new StarThresholds(null, null, null);
            }

            if (approximateScore <= targetScore)
            {
                return new StarThresholds(targetScore, null, null);
            }

            var twoStar = (int)Math.Floor(targetScore + ((approximateScore - targetScore) * 0.5) + 0.5);
            return new StarThresholds(targetScore, twoStar, approximateScore);
        }
    }

    public readonly struct StarThresholds
    {
        public StarThresholds(int? oneStar, int? twoStar, int? threeStar)
        {
            OneStar = oneStar;
            TwoStar = twoStar;
            ThreeStar = threeStar;
        }

        public int? OneStar { get; }
        public int? TwoStar { get; }
        public int? ThreeStar { get; }
    }
}

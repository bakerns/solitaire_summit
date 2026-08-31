using System;

namespace SolitaireSummit.Core
{
    public static class CoinRewards
    {
        public static int ForBeatingTarget(int score, int targetScore, EconomyConfig config)
        {
            config ??= EconomyConfig.Default();
            if (targetScore <= 0 || score <= targetScore)
            {
                return 0;
            }

            var overage = score - targetScore;
            var per = Math.Max(1, config.ScoreOveragePerCoin);
            return config.CoinsForBeatingTarget + overage / per;
        }
    }
}

using System;

namespace SolitaireSummit.Core
{
    public readonly struct MissionReward
    {
        public MissionReward(int coins, int lives, BoosterKind booster, int boosterCount)
        {
            Coins = Math.Max(0, coins);
            Lives = Math.Max(0, lives);
            Booster = booster;
            BoosterCount = Math.Max(0, boosterCount);
        }

        public int Coins { get; }
        public int Lives { get; }
        public BoosterKind Booster { get; }
        public int BoosterCount { get; }
        public bool HasBooster => BoosterCount > 0;
    }

    public readonly struct MissionDefinition
    {
        public MissionDefinition(MissionKind kind, int threshold, MissionReward reward)
        {
            Kind = kind;
            Threshold = Math.Max(1, threshold);
            Reward = reward;
        }

        public MissionKind Kind { get; }
        public int Threshold { get; }
        public MissionReward Reward { get; }
    }

    public static class MissionCatalog
    {
        public const int TierCount = 4;

        private static readonly MissionKind[] Pool =
        {
            MissionKind.ScoreInRound,
            MissionKind.ClearInSeconds,
            MissionKind.ClearCount,
            MissionKind.PeakStreak,
            MissionKind.BeatTargetPercent,
            MissionKind.ClearWithSecondsLeft,
            MissionKind.ClearWithoutRedraw,
            MissionKind.MatchesInRound
        };

        public static int SkillBand(int highestUnlockedLevel)
        {
            var level = Math.Max(1, highestUnlockedLevel);
            if (level <= 5)
            {
                return 0;
            }

            if (level <= 15)
            {
                return 1;
            }

            if (level <= 30)
            {
                return 2;
            }

            return 3;
        }

        public static MissionDefinition[] Create(long windowId, int highestUnlockedLevel)
        {
            var band = SkillBand(highestUnlockedLevel);
            var kinds = ShuffleKinds(windowId);
            var tiers = new MissionDefinition[TierCount];
            for (var i = 0; i < TierCount; i++)
            {
                tiers[i] = new MissionDefinition(
                    kinds[i],
                    ThresholdFor(kinds[i], i, band),
                    RewardFor(windowId, i, band));
            }

            return tiers;
        }

        public static string FormatObjective(MissionKind kind, int threshold)
        {
            switch (kind)
            {
                case MissionKind.ScoreInRound:
                    return "SCORE " + threshold;
                case MissionKind.ClearInSeconds:
                    return "CLEAR IN " + threshold + "S";
                case MissionKind.ClearCount:
                    return threshold == 1 ? "CLEAR 1 PUZZLE" : "CLEAR " + threshold + " PUZZLES";
                case MissionKind.PeakStreak:
                    return "STREAK OF " + threshold;
                case MissionKind.BeatTargetPercent:
                    return threshold + "% OF TARGET";
                case MissionKind.ClearWithSecondsLeft:
                    return "CLEAR WITH " + threshold + "S LEFT";
                case MissionKind.ClearWithoutRedraw:
                    return "CLEAR WITH NO REDRAW";
                case MissionKind.MatchesInRound:
                    return threshold == 1 ? "1 MATCH" : threshold + " MATCHES";
                default:
                    return "MISSION";
            }
        }

        public static string FormatRewardAmount(MissionReward reward)
        {
            if (reward.Lives > 0)
            {
                return reward.Lives.ToString();
            }

            if (reward.HasBooster)
            {
                return "x" + reward.BoosterCount;
            }

            return reward.Coins.ToString();
        }

        private static MissionKind[] ShuffleKinds(long windowId)
        {
            var kinds = new MissionKind[Pool.Length];
            Array.Copy(Pool, kinds, Pool.Length);
            var rng = new LcgRng(windowId);
            for (var i = kinds.Length - 1; i > 0; i--)
            {
                var j = (int)Math.Floor(rng.NextFloat() * (i + 1));
                var swap = kinds[i];
                kinds[i] = kinds[j];
                kinds[j] = swap;
            }

            var picked = new MissionKind[TierCount];
            Array.Copy(kinds, picked, TierCount);
            return picked;
        }

        private static int ThresholdFor(MissionKind kind, int tier, int band)
        {
            var heat = Math.Min(3, Math.Max(0, tier));
            var step = Math.Min(3, Math.Max(0, band));
            switch (kind)
            {
                case MissionKind.ScoreInRound:
                    return 1500 + heat * 800 + step * 400;
                case MissionKind.ClearInSeconds:
                    return Math.Max(35, 95 - heat * 12 - step * 6);
                case MissionKind.ClearCount:
                    return heat + 1;
                case MissionKind.PeakStreak:
                    return 3 + heat + (step > 1 ? 1 : 0);
                case MissionKind.BeatTargetPercent:
                    return 100 + heat * 10 + step * 5;
                case MissionKind.ClearWithSecondsLeft:
                    return 15 + heat * 10 + step * 5;
                case MissionKind.ClearWithoutRedraw:
                    return 1;
                case MissionKind.MatchesInRound:
                    return 6 + heat * 2 + step;
                default:
                    return 1;
            }
        }

        private static MissionReward RewardFor(long windowId, int tier, int band)
        {
            var coins = (100 + band * 40 + tier * 90) * (tier == 3 ? 2 : 1);
            var lives = tier == 2 ? 1 : 0;
            var boosterCount = tier == 1 ? 1 : (tier == 3 ? 2 : 0);
            var booster = PlayerEconomy.AllBoosters[(int)((windowId + tier) % PlayerEconomy.AllBoosters.Length)];
            if (boosterCount <= 0)
            {
                booster = BoosterKind.AutoComplete;
            }

            return new MissionReward(coins, lives, booster, boosterCount);
        }
    }
}

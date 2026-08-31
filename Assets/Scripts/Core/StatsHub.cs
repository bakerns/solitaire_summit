using System;

namespace SolitaireSummit.Core
{
    public enum StatsHubSection
    {
        Career,
        Scores,
        Campaign,
        Daily
    }

    public readonly struct StatsHubSnapshot
    {
        public StatsHubSnapshot(LifetimeStatsSnapshot stats)
        {
            Stats = stats;
        }

        public LifetimeStatsSnapshot Stats { get; }
        public StatsHubSection[] Sections => StatsHub.Layout;
        public bool HasPlayed => Stats.GamesPlayed > 0;
        public bool HasScored => Stats.GamesScored > 0;

        public string GamesValue => StatsHub.FormatCount(Stats.GamesPlayed);
        public string ClearsValue => StatsHub.FormatCount(Stats.Clears);
        public string WinRateValue => StatsHub.FormatWinRate(Stats.WinRate, Stats.GamesPlayed);
        public string BestScoreValue => StatsHub.FormatScore(Stats.BestScore, Stats.GamesScored);
        public string AverageScoreValue => StatsHub.FormatScore(Stats.AverageScore, Stats.GamesScored);
        public string FastestValue => StatsHub.FormatFastest(Stats.HasFastestClear, Stats.FastestClearSeconds);
        public string CampaignLevelValue => StatsHub.FormatCount(Math.Max(1, Stats.HighestCampaignLevel));
        public string CampaignBestValue => StatsHub.FormatScore(Stats.BestCampaignScore, Stats.CampaignGames);
        public string CampaignClearsValue => StatsHub.FormatCount(Stats.CampaignClears);
        public string DailyClearsValue => StatsHub.FormatCount(Stats.DailyClears);
        public string DailyBestValue => StatsHub.FormatScore(Stats.BestDailyScore, Stats.DailyGames);
        public string DailyStreakValue => StatsHub.FormatStreak(Stats.CurrentDailyStreak, Stats.LongestDailyStreak);
    }

    public static class StatsHub
    {
        public const string EmptyMark = "—";
        public static readonly StatsHubSection[] Layout =
        {
            StatsHubSection.Career,
            StatsHubSection.Scores,
            StatsHubSection.Campaign,
            StatsHubSection.Daily
        };

        public static StatsHubSnapshot Snapshot(PlayerProfile profile)
        {
            return new StatsHubSnapshot(LifetimeStats.Snapshot(profile));
        }

        public static string FormatCount(int value)
        {
            return Math.Max(0, value).ToString();
        }

        public static string FormatWinRate(double winRate, int gamesPlayed)
        {
            if (gamesPlayed <= 0)
            {
                return EmptyMark;
            }

            var percent = (int)Math.Round(Math.Max(0d, winRate) * 100d, MidpointRounding.AwayFromZero);
            return Math.Min(100, percent) + "%";
        }

        public static string FormatScore(int value, int gamesCounted)
        {
            if (gamesCounted <= 0)
            {
                return EmptyMark;
            }

            return Math.Max(0, value).ToString();
        }

        public static string FormatFastest(bool hasFastest, int seconds)
        {
            if (!hasFastest)
            {
                return EmptyMark;
            }

            return FormatClock(seconds);
        }

        public static string FormatClock(int seconds)
        {
            var clamped = Math.Max(0, seconds);
            var minutes = clamped / 60;
            var remainder = clamped % 60;
            return minutes + ":" + remainder.ToString("00");
        }

        public static string FormatStreak(int current, int longest)
        {
            var now = Math.Max(0, current);
            var best = Math.Max(now, Math.Max(0, longest));
            if (best > now)
            {
                return now + " / " + best;
            }

            return now.ToString();
        }
    }
}

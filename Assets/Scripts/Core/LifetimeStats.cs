using System;

namespace SolitaireSummit.Core
{
    public readonly struct LifetimeStatsSnapshot
    {
        public LifetimeStatsSnapshot(
            int gamesPlayed,
            int gamesScored,
            int clears,
            int fails,
            double winRate,
            int bestScore,
            int averageScore,
            bool hasFastestClear,
            int fastestClearSeconds,
            int campaignGames,
            int campaignClears,
            int bestCampaignScore,
            int dailyGames,
            int dailyClears,
            int bestDailyScore,
            int longestDailyStreak,
            int currentDailyStreak,
            int highestCampaignLevel)
        {
            GamesPlayed = gamesPlayed;
            GamesScored = gamesScored;
            Clears = clears;
            Fails = fails;
            WinRate = winRate;
            BestScore = bestScore;
            AverageScore = averageScore;
            HasFastestClear = hasFastestClear;
            FastestClearSeconds = fastestClearSeconds;
            CampaignGames = campaignGames;
            CampaignClears = campaignClears;
            BestCampaignScore = bestCampaignScore;
            DailyGames = dailyGames;
            DailyClears = dailyClears;
            BestDailyScore = bestDailyScore;
            LongestDailyStreak = longestDailyStreak;
            CurrentDailyStreak = currentDailyStreak;
            HighestCampaignLevel = highestCampaignLevel;
        }

        public int GamesPlayed { get; }
        public int GamesScored { get; }
        public int Clears { get; }
        public int Fails { get; }
        public double WinRate { get; }
        public int BestScore { get; }
        public int AverageScore { get; }
        public bool HasFastestClear { get; }
        public int FastestClearSeconds { get; }
        public int CampaignGames { get; }
        public int CampaignClears { get; }
        public int BestCampaignScore { get; }
        public int DailyGames { get; }
        public int DailyClears { get; }
        public int BestDailyScore { get; }
        public int LongestDailyStreak { get; }
        public int CurrentDailyStreak { get; }
        public int HighestCampaignLevel { get; }
    }

    public static class LifetimeStats
    {
        public static void Clamp(LifetimeStatsData stats)
        {
            if (stats == null)
            {
                return;
            }

            stats.gamesPlayed = Math.Max(0, stats.gamesPlayed);
            stats.gamesScored = Math.Max(0, stats.gamesScored);
            stats.clears = Math.Max(0, stats.clears);
            stats.fails = Math.Max(0, stats.fails);
            stats.bestScore = Math.Max(0, stats.bestScore);
            stats.scoreSum = Math.Max(0, stats.scoreSum);
            stats.fastestClearSeconds = Math.Max(0, stats.fastestClearSeconds);
            stats.campaignGames = Math.Max(0, stats.campaignGames);
            stats.campaignClears = Math.Max(0, stats.campaignClears);
            stats.bestCampaignScore = Math.Max(0, stats.bestCampaignScore);
            stats.dailyGames = Math.Max(0, stats.dailyGames);
            stats.dailyClears = Math.Max(0, stats.dailyClears);
            stats.bestDailyScore = Math.Max(0, stats.bestDailyScore);
            stats.longestDailyStreak = Math.Max(0, stats.longestDailyStreak);
            if (stats.gamesScored > stats.gamesPlayed)
            {
                stats.gamesScored = stats.gamesPlayed;
            }

            if (!stats.hasFastestClear || stats.clears <= 0)
            {
                stats.hasFastestClear = false;
                stats.fastestClearSeconds = 0;
            }
        }

        public static int ElapsedSeconds(int timerLengthSeconds, double remainingSeconds)
        {
            if (timerLengthSeconds <= 0)
            {
                return 0;
            }

            var elapsed = timerLengthSeconds - remainingSeconds;
            if (elapsed <= 0)
            {
                return 0;
            }

            return (int)Math.Ceiling(elapsed);
        }

        public static void ApplyRound(
            PlayerProfile profile,
            RoundMode mode,
            RoundEndReason reason,
            int score,
            int timerLengthSeconds,
            double remainingSeconds)
        {
            if (profile == null)
            {
                return;
            }

            profile.lifetime ??= new LifetimeStatsData();
            Clamp(profile.lifetime);
            var stats = profile.lifetime;
            var scored = Math.Max(0, score);
            stats.gamesPlayed++;
            stats.gamesScored++;
            stats.scoreSum += scored;
            if (scored > stats.bestScore)
            {
                stats.bestScore = scored;
            }

            var isClear = reason == RoundEndReason.Complete;
            if (isClear)
            {
                stats.clears++;
                if (timerLengthSeconds > 0)
                {
                    var elapsed = ElapsedSeconds(timerLengthSeconds, remainingSeconds);
                    if (!stats.hasFastestClear || elapsed < stats.fastestClearSeconds)
                    {
                        stats.hasFastestClear = true;
                        stats.fastestClearSeconds = elapsed;
                    }
                }
            }
            else
            {
                stats.fails++;
            }

            if (mode == RoundMode.Campaign)
            {
                stats.campaignGames++;
                if (isClear)
                {
                    stats.campaignClears++;
                }

                if (scored > stats.bestCampaignScore)
                {
                    stats.bestCampaignScore = scored;
                }
            }
            else if (mode == RoundMode.Daily)
            {
                stats.dailyGames++;
                if (isClear)
                {
                    stats.dailyClears++;
                }

                if (scored > stats.bestDailyScore)
                {
                    stats.bestDailyScore = scored;
                }

                stats.longestDailyStreak = Math.Max(
                    stats.longestDailyStreak,
                    Math.Max(0, profile.daily.streakCount));
            }
        }

        public static void ApplyAbandonedCampaign(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            profile.lifetime ??= new LifetimeStatsData();
            Clamp(profile.lifetime);
            var stats = profile.lifetime;
            stats.gamesPlayed++;
            stats.fails++;
            stats.campaignGames++;
        }

        public static LifetimeStatsSnapshot Snapshot(PlayerProfile profile)
        {
            if (profile == null)
            {
                return default;
            }

            var stats = profile.lifetime ?? new LifetimeStatsData();
            profile.lifetime = stats;
            Clamp(stats);
            var average = stats.gamesScored <= 0
                ? 0
                : (int)Math.Round(stats.scoreSum / (double)stats.gamesScored, MidpointRounding.AwayFromZero);
            var winRate = stats.gamesPlayed <= 0
                ? 0d
                : stats.clears / (double)stats.gamesPlayed;
            return new LifetimeStatsSnapshot(
                stats.gamesPlayed,
                stats.gamesScored,
                stats.clears,
                stats.fails,
                winRate,
                stats.bestScore,
                average,
                stats.hasFastestClear && stats.clears > 0,
                stats.hasFastestClear ? stats.fastestClearSeconds : 0,
                stats.campaignGames,
                stats.campaignClears,
                stats.bestCampaignScore,
                stats.dailyGames,
                stats.dailyClears,
                stats.bestDailyScore,
                stats.longestDailyStreak,
                Math.Max(0, profile.daily?.streakCount ?? 0),
                Math.Max(0, profile.campaign?.highestUnlocked ?? 0));
        }
    }
}

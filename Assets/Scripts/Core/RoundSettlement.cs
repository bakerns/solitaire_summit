using System;

namespace SolitaireSummit.Core
{
    public readonly struct RoundSettlementResult
    {
        public RoundSettlementResult(
            bool unlockedNext,
            int coinsGranted,
            bool spentLife,
            bool dailyRecorded,
            int streakCount)
        {
            UnlockedNext = unlockedNext;
            CoinsGranted = coinsGranted;
            SpentLife = spentLife;
            DailyRecorded = dailyRecorded;
            StreakCount = streakCount;
        }

        public bool UnlockedNext { get; }
        public int CoinsGranted { get; }
        public bool SpentLife { get; }
        public bool DailyRecorded { get; }
        public int StreakCount { get; }
    }

    public static class RoundSettlement
    {
        public static RoundSettlementResult Apply(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundModePolicy policy,
            RoundEndReason reason,
            int levelId,
            int score,
            int oneStarScore,
            DateTime utcNow,
            string dailyDateKey = null,
            double remainingSeconds = 0,
            int timerLengthSeconds = 0,
            MissionRoundStats missionStats = default)
        {
            policy ??= RoundModePolicy.Test;
            PlayerProfiles.Clamp(profile);
            economy?.Tick(utcNow);
            var dateKey = string.IsNullOrEmpty(dailyDateKey)
                ? DailyPuzzleSchedule.FormatDateKey(utcNow)
                : dailyDateKey;

            var unlockedNext = false;
            var coinsGranted = 0;
            var spentLife = false;

            if (policy.MarksRoundInProgress)
            {
                PlayerProfiles.SetCampaignRoundInProgress(profile, false);
            }

            if (policy.PersistsCampaignProgress)
            {
                var update = PlayerProfiles.ApplyCampaignResult(profile, levelId, score, oneStarScore);
                unlockedNext = update.UnlockedNext;
            }

            if (policy.SpendsLifeOn(reason) && economy != null)
            {
                spentLife = economy.TrySpendLife(utcNow);
            }

            if (policy.GrantsTargetCoins && economy != null)
            {
                coinsGranted = PlayerProfiles.ClaimTargetCoins(
                    profile,
                    economy,
                    levelId,
                    score,
                    oneStarScore);
            }

            if (policy.RecordsDailyPlayedOnEnd)
            {
                PlayerProfiles.RecordDailyPlayed(profile, utcNow, dateKey);
            }

            if (policy.AdvancesDailyStreak)
            {
                PlayerProfiles.AdvanceStreak(profile, utcNow, dateKey);
            }

            if (policy.RecordsLifetimeStats)
            {
                LifetimeStats.ApplyRound(
                    profile,
                    policy.Mode,
                    reason,
                    score,
                    timerLengthSeconds,
                    remainingSeconds);
            }

            if (missionStats.Counts)
            {
                Missions.ApplyRound(
                    profile,
                    utcNow,
                    missionStats,
                    profile.campaign != null ? profile.campaign.highestUnlocked : 1);
            }

            PlayerProfiles.CaptureEconomy(profile, economy);
            return new RoundSettlementResult(
                unlockedNext,
                coinsGranted,
                spentLife,
                policy.RecordsDailyPlayedOnEnd,
                profile.daily.streakCount);
        }
    }
}

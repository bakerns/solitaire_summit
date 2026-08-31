using System;

namespace SolitaireSummit.Core
{
    public readonly struct MissionRoundStats
    {
        public MissionRoundStats(
            RoundMode mode,
            RoundEndReason reason,
            int score,
            int targetScore,
            int elapsedSeconds,
            double remainingSeconds,
            int peakStreak,
            int matchCount,
            int redrawCount)
        {
            Mode = mode;
            Reason = reason;
            Score = Math.Max(0, score);
            TargetScore = Math.Max(0, targetScore);
            ElapsedSeconds = Math.Max(0, elapsedSeconds);
            RemainingSeconds = Math.Max(0, remainingSeconds);
            PeakStreak = Math.Max(0, peakStreak);
            MatchCount = Math.Max(0, matchCount);
            RedrawCount = Math.Max(0, redrawCount);
        }

        public RoundMode Mode { get; }
        public RoundEndReason Reason { get; }
        public int Score { get; }
        public int TargetScore { get; }
        public int ElapsedSeconds { get; }
        public double RemainingSeconds { get; }
        public int PeakStreak { get; }
        public int MatchCount { get; }
        public int RedrawCount { get; }
        public bool Cleared => Reason == RoundEndReason.Complete;
        public bool Counts => Mode == RoundMode.Campaign || Mode == RoundMode.Daily;

        public static MissionRoundStats FromScoring(
            RoundMode mode,
            RoundEndReason reason,
            ScoringState scoring,
            int targetScore,
            int timerLengthSeconds,
            double remainingSeconds)
        {
            return new MissionRoundStats(
                mode,
                reason,
                scoring.Score,
                targetScore,
                LifetimeStats.ElapsedSeconds(timerLengthSeconds, remainingSeconds),
                remainingSeconds,
                scoring.PeakStreak,
                scoring.MatchCount,
                scoring.RedrawCount);
        }
    }

    public readonly struct MissionTierView
    {
        public MissionTierView(
            int index,
            MissionKind kind,
            int threshold,
            int progress,
            bool locked,
            bool complete,
            bool claimed,
            MissionReward reward)
        {
            Index = index;
            Kind = kind;
            Threshold = threshold;
            Progress = progress;
            Locked = locked;
            Complete = complete;
            Claimed = claimed;
            Reward = reward;
        }

        public int Index { get; }
        public MissionKind Kind { get; }
        public int Threshold { get; }
        public int Progress { get; }
        public bool Locked { get; }
        public bool Complete { get; }
        public bool Claimed { get; }
        public MissionReward Reward { get; }
        public bool Claimable => Complete && !Claimed && !Locked;
        public string Objective => MissionCatalog.FormatObjective(Kind, Threshold);
        public float ProgressFraction
        {
            get
            {
                if (Locked || Threshold <= 0)
                {
                    return 0f;
                }

                return Math.Min(1f, Progress / (float)Threshold);
            }
        }
        public string ProgressLabel
        {
            get
            {
                if (Locked)
                {
                    return "LOCKED";
                }

                if (Claimed)
                {
                    return "CLAIMED";
                }

                if (Complete)
                {
                    return "COMPLETE";
                }

                var shown = Math.Min(Progress, Threshold);
                return shown + " / " + Threshold;
            }
        }
    }

    public readonly struct MissionBoardView
    {
        public MissionBoardView(MissionWindow window, MissionTierView[] tiers, int claimableCount)
        {
            Window = window;
            Tiers = tiers ?? Array.Empty<MissionTierView>();
            ClaimableCount = Math.Max(0, claimableCount);
        }

        public MissionWindow Window { get; }
        public MissionTierView[] Tiers { get; }
        public int ClaimableCount { get; }
    }

    public enum MissionClaimFailure
    {
        None = 0,
        Invalid = 1,
        Locked = 2,
        Incomplete = 3,
        AlreadyClaimed = 4
    }

    public readonly struct MissionClaimResult
    {
        public MissionClaimResult(bool success, MissionClaimFailure failure, int coins, int lives, int boosterCount)
        {
            Success = success;
            Failure = failure;
            Coins = coins;
            Lives = lives;
            BoosterCount = boosterCount;
        }

        public bool Success { get; }
        public MissionClaimFailure Failure { get; }
        public int Coins { get; }
        public int Lives { get; }
        public int BoosterCount { get; }

        public static MissionClaimResult Ok(int coins, int lives, int boosterCount)
        {
            return new MissionClaimResult(true, MissionClaimFailure.None, coins, lives, boosterCount);
        }

        public static MissionClaimResult Fail(MissionClaimFailure failure)
        {
            return new MissionClaimResult(false, failure, 0, 0, 0);
        }
    }

    public static class Missions
    {
        public static MissionBoardView ReadBoard(PlayerProfile profile, DateTime utcNow, int highestUnlockedLevel)
        {
            EnsureWindow(profile, utcNow, highestUnlockedLevel);
            var window = MissionWindowSchedule.WindowAt(utcNow);
            var tiers = profile.missions.tiers;
            var views = new MissionTierView[MissionCatalog.TierCount];
            var claimable = 0;
            var previousComplete = true;
            for (var i = 0; i < views.Length; i++)
            {
                var tier = i < tiers.Length ? tiers[i] : new MissionTierSaveData();
                var locked = !previousComplete;
                var complete = tier.complete;
                views[i] = new MissionTierView(
                    i,
                    (MissionKind)tier.kind,
                    Math.Max(1, tier.threshold),
                    Math.Max(0, tier.progress),
                    locked,
                    complete,
                    tier.claimed,
                    new MissionReward(tier.coins, tier.lives, (BoosterKind)tier.boosterKind, tier.boosterCount));
                if (!locked && complete && !tier.claimed)
                {
                    claimable++;
                }

                previousComplete = complete;
            }

            return new MissionBoardView(window, views, claimable);
        }

        public static void EnsureWindow(PlayerProfile profile, DateTime utcNow, int highestUnlockedLevel)
        {
            if (profile == null)
            {
                return;
            }

            profile.missions ??= new MissionSaveData();
            var windowId = MissionWindowSchedule.WindowId(utcNow);
            if (profile.missions.windowId == windowId &&
                profile.missions.tiers != null &&
                profile.missions.tiers.Length == MissionCatalog.TierCount)
            {
                return;
            }

            var catalog = MissionCatalog.Create(windowId, highestUnlockedLevel);
            var tiers = new MissionTierSaveData[MissionCatalog.TierCount];
            for (var i = 0; i < catalog.Length; i++)
            {
                var definition = catalog[i];
                tiers[i] = new MissionTierSaveData
                {
                    kind = (int)definition.Kind,
                    threshold = definition.Threshold,
                    progress = 0,
                    coins = definition.Reward.Coins,
                    lives = definition.Reward.Lives,
                    boosterKind = (int)definition.Reward.Booster,
                    boosterCount = definition.Reward.BoosterCount,
                    complete = false,
                    claimed = false
                };
            }

            profile.missions.windowId = windowId;
            profile.missions.tiers = tiers;
        }

        public static void ApplyRound(PlayerProfile profile, DateTime utcNow, MissionRoundStats stats, int highestUnlockedLevel)
        {
            if (profile == null || !stats.Counts)
            {
                return;
            }

            EnsureWindow(profile, utcNow, highestUnlockedLevel);
            var tiers = profile.missions.tiers;
            for (var i = 0; i < tiers.Length; i++)
            {
                var tier = tiers[i];
                if (tier.complete)
                {
                    continue;
                }

                if (i > 0 && !tiers[i - 1].complete)
                {
                    break;
                }

                var next = ProgressToward(tier, stats);
                if (next < tier.progress)
                {
                    next = tier.progress;
                }

                if ((MissionKind)tier.kind == MissionKind.ClearCount && stats.Cleared)
                {
                    next = tier.progress + 1;
                }

                var threshold = Math.Max(1, tier.threshold);
                tier.progress = Math.Min(threshold, Math.Max(0, next));
                if (tier.progress >= threshold)
                {
                    tier.progress = threshold;
                    tier.complete = true;
                }

                if (!tier.complete)
                {
                    break;
                }
            }
        }

        public static MissionClaimResult TryClaim(
            PlayerProfile profile,
            PlayerEconomy economy,
            int tierIndex,
            DateTime utcNow,
            int highestUnlockedLevel)
        {
            if (profile == null || economy == null || tierIndex < 0 || tierIndex >= MissionCatalog.TierCount)
            {
                return MissionClaimResult.Fail(MissionClaimFailure.Invalid);
            }

            EnsureWindow(profile, utcNow, highestUnlockedLevel);
            var board = ReadBoard(profile, utcNow, highestUnlockedLevel);
            var view = board.Tiers[tierIndex];
            if (view.Locked)
            {
                return MissionClaimResult.Fail(MissionClaimFailure.Locked);
            }

            if (view.Claimed)
            {
                return MissionClaimResult.Fail(MissionClaimFailure.AlreadyClaimed);
            }

            if (!view.Complete)
            {
                return MissionClaimResult.Fail(MissionClaimFailure.Incomplete);
            }

            var tier = profile.missions.tiers[tierIndex];
            economy.GrantCoins(tier.coins);
            economy.GrantLives(tier.lives);
            if (tier.boosterCount > 0)
            {
                economy.GrantBooster((BoosterKind)tier.boosterKind, tier.boosterCount);
            }

            tier.claimed = true;
            profile.missions.tiers[tierIndex] = tier;
            PlayerProfiles.CaptureEconomy(profile, economy);
            return MissionClaimResult.Ok(tier.coins, tier.lives, tier.boosterCount);
        }

        private static int ProgressToward(MissionTierSaveData tier, MissionRoundStats stats)
        {
            var kind = (MissionKind)tier.kind;
            var threshold = Math.Max(1, tier.threshold);
            switch (kind)
            {
                case MissionKind.ScoreInRound:
                    return stats.Score;
                case MissionKind.ClearInSeconds:
                    return stats.Cleared && stats.ElapsedSeconds > 0 && stats.ElapsedSeconds <= threshold
                        ? threshold
                        : 0;
                case MissionKind.PeakStreak:
                    return stats.PeakStreak;
                case MissionKind.BeatTargetPercent:
                    if (stats.TargetScore <= 0)
                    {
                        return 0;
                    }

                    return (int)Math.Floor(stats.Score * 100.0 / stats.TargetScore);
                case MissionKind.ClearWithSecondsLeft:
                    return stats.Cleared && stats.RemainingSeconds >= threshold ? threshold : 0;
                case MissionKind.ClearWithoutRedraw:
                    return stats.Cleared && stats.RedrawCount <= 0 ? 1 : 0;
                case MissionKind.MatchesInRound:
                    return stats.MatchCount;
                default:
                    return 0;
            }
        }
    }
}

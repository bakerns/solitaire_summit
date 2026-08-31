using System;

namespace SolitaireSummit.Core
{
    public enum RoundStartFailure
    {
        None = 0,
        Invalid = 1,
        NoLives = 2,
        LevelLocked = 3,
        DailyAlreadyPlayed = 4,
        RoundAlreadyOpen = 5
    }

    public readonly struct RoundStartResult
    {
        public RoundStartResult(
            bool allowed,
            RoundStartFailure failure,
            RoundMode mode,
            int levelId,
            bool spentLife,
            RoundSession session)
        {
            Allowed = allowed;
            Failure = failure;
            Mode = mode;
            LevelId = levelId;
            SpentLife = spentLife;
            Session = session;
        }

        public bool Allowed { get; }
        public RoundStartFailure Failure { get; }
        public RoundMode Mode { get; }
        public int LevelId { get; }
        public bool SpentLife { get; }
        public RoundSession Session { get; }

        public static RoundStartResult Ok(
            RoundMode mode,
            int levelId,
            RoundSession session,
            bool spentLife = false)
        {
            return new RoundStartResult(
                true,
                RoundStartFailure.None,
                mode,
                levelId,
                spentLife,
                session);
        }

        public static RoundStartResult Denied(RoundStartFailure failure, RoundMode mode, int levelId)
        {
            return new RoundStartResult(false, failure, mode, levelId, false, null);
        }
    }

    public static class RoundStart
    {
        public static RoundMode RecommendedPlayMode(PlayerProfile profile)
        {
            return TutorialFlow.ShouldOffer(profile) ? RoundMode.Tutorial : RoundMode.Campaign;
        }

        public static bool CanStart(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundMode mode,
            int levelId,
            DateTime utcNow)
        {
            return WhyCannotStart(profile, economy, mode, levelId, utcNow) == RoundStartFailure.None;
        }

        public static RoundStartFailure WhyCannotStart(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundMode mode,
            int levelId,
            DateTime utcNow)
        {
            var policy = RoundModePolicy.For(mode);
            if (mode != RoundMode.Test && profile == null)
            {
                return RoundStartFailure.Invalid;
            }

            economy?.Tick(utcNow);
            if (mode == RoundMode.Test || mode == RoundMode.Tutorial)
            {
                return RoundStartFailure.None;
            }

            PlayerProfiles.Clamp(profile);
            if (policy.MarksRoundInProgress && profile.flags.campaignRoundInProgress)
            {
                return RoundStartFailure.RoundAlreadyOpen;
            }

            if (mode == RoundMode.Daily)
            {
                return DailyPuzzleSchedule.HasPlayedOn(profile.daily.playedDateKey, utcNow)
                    ? RoundStartFailure.DailyAlreadyPlayed
                    : RoundStartFailure.None;
            }

            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            var node = LevelMapNodeProgress.GetState(levelId, profile.campaign.highestUnlocked);
            if (!LevelMapNodeProgress.IsPlayable(node))
            {
                return RoundStartFailure.LevelLocked;
            }

            if (policy.RequiresLifeToStart && (economy == null || economy.Lives <= 0))
            {
                return RoundStartFailure.NoLives;
            }

            return RoundStartFailure.None;
        }

        public static RoundStartResult TryBegin(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundMode mode,
            int levelId,
            DateTime utcNow,
            EconomyCatalog catalog = null)
        {
            var failure = WhyCannotStart(profile, economy, mode, levelId, utcNow);
            if (failure != RoundStartFailure.None)
            {
                return RoundStartResult.Denied(failure, mode, levelId);
            }

            var policy = RoundModePolicy.For(mode);
            var spentLife = false;
            if (policy.SpendsLifeOnStart && economy != null)
            {
                spentLife = economy.TrySpendLife(utcNow);
            }

            if (mode == RoundMode.Campaign)
            {
                levelId = SummitLevelCatalog.ClampLevelId(levelId);
                PlayerProfiles.SetSelectedLevel(profile, levelId);
            }
            else if (mode == RoundMode.Daily)
            {
                levelId = DailyPuzzleSchedule.LevelId;
            }

            if (policy.MarksRoundInProgress)
            {
                PlayerProfiles.SetCampaignRoundInProgress(profile, true);
            }

            PlayerProfiles.CaptureEconomy(profile, economy);
            var dateKey = mode == RoundMode.Daily ? DailyPuzzleSchedule.FormatDateKey(utcNow) : "";
            var session = new RoundSession(mode, catalog ?? economy?.Config?.Catalog, dateKey);
            return RoundStartResult.Ok(mode, levelId, session, spentLife);
        }
    }
}

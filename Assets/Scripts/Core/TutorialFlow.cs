using System;

namespace SolitaireSummit.Core
{
    public readonly struct TutorialBeginResult
    {
        public TutorialBeginResult(
            bool allowed,
            RoundStartResult start,
            TutorialSession session,
            GameRound round,
            LevelDefinition level)
        {
            Allowed = allowed;
            Start = start;
            Session = session;
            Round = round;
            Level = level;
        }

        public bool Allowed { get; }
        public RoundStartResult Start { get; }
        public TutorialSession Session { get; }
        public GameRound Round { get; }
        public LevelDefinition Level { get; }
    }

    public readonly struct TutorialFinishResult
    {
        public TutorialFinishResult(bool completed, int coinsGranted, bool alreadyComplete)
        {
            Completed = completed;
            CoinsGranted = coinsGranted;
            AlreadyComplete = alreadyComplete;
        }

        public bool Completed { get; }
        public int CoinsGranted { get; }
        public bool AlreadyComplete { get; }
    }

    public static class TutorialFlow
    {
        public static bool ShouldOffer(PlayerProfile profile)
        {
            PlayerProfiles.Clamp(profile);
            return profile != null && !profile.flags.tutorialComplete;
        }

        public static TutorialBeginResult TryBegin(
            PlayerProfile profile,
            PlayerEconomy economy,
            DateTime utcNow,
            TutorialScript script = null)
        {
            script ??= TutorialScript.Active();
            var start = RoundStart.TryBegin(
                profile,
                economy,
                RoundMode.Tutorial,
                0,
                utcNow,
                economy?.Config?.Catalog);
            if (!start.Allowed)
            {
                return new TutorialBeginResult(false, start, null, null, default);
            }

            var session = new TutorialSession(script);
            return new TutorialBeginResult(
                true,
                start,
                session,
                script.CreateRound(),
                script.CreateLevel());
        }

        public static TutorialFinishResult Complete(
            PlayerProfile profile,
            PlayerEconomy economy,
            TutorialScript script = null)
        {
            script ??= TutorialScript.Active();
            var already = profile != null && profile.flags.tutorialComplete;
            PlayerProfiles.SetTutorialComplete(profile, true);
            var coins = 0;
            if (economy != null && !string.IsNullOrEmpty(script.completionRewardId))
            {
                var claim = RewardClaim.TryClaim(profile, economy, script.completionRewardId);
                if (claim.Success)
                {
                    coins = claim.CoinsGranted;
                }
            }

            return new TutorialFinishResult(true, coins, already);
        }

        public static TutorialFinishResult Skip(
            PlayerProfile profile,
            PlayerEconomy economy,
            TutorialScript script = null)
        {
            return Complete(profile, economy, script);
        }
    }
}

namespace SolitaireSummit.Core
{
    public enum RoundMode
    {
        Campaign,
        Daily,
        Test,
        Tutorial
    }

    public enum RoundEndReason
    {
        Complete,
        Time,
        Quit
    }

    public sealed class RoundModePolicy
    {
        private RoundModePolicy(
            RoundMode mode,
            bool requiresLifeToStart,
            bool spendsLifeOnStart,
            bool spendsLifeOnFailure,
            bool spendsLifeOnForceQuit,
            bool grantsTargetCoins,
            bool recordsDailyPlayedOnEnd,
            bool recordsDailyPlayedOnForceQuit,
            bool advancesDailyStreak,
            bool persistsCampaignProgress,
            bool marksRoundInProgress,
            bool recordsLifetimeStats)
        {
            Mode = mode;
            RequiresLifeToStart = requiresLifeToStart;
            SpendsLifeOnStart = spendsLifeOnStart;
            SpendsLifeOnFailure = spendsLifeOnFailure;
            SpendsLifeOnForceQuit = spendsLifeOnForceQuit;
            GrantsTargetCoins = grantsTargetCoins;
            RecordsDailyPlayedOnEnd = recordsDailyPlayedOnEnd;
            RecordsDailyPlayedOnForceQuit = recordsDailyPlayedOnForceQuit;
            AdvancesDailyStreak = advancesDailyStreak;
            PersistsCampaignProgress = persistsCampaignProgress;
            MarksRoundInProgress = marksRoundInProgress;
            RecordsLifetimeStats = recordsLifetimeStats;
        }

        public static RoundModePolicy Campaign { get; } = new RoundModePolicy(
            RoundMode.Campaign,
            requiresLifeToStart: true,
            spendsLifeOnStart: false,
            spendsLifeOnFailure: true,
            spendsLifeOnForceQuit: true,
            grantsTargetCoins: true,
            recordsDailyPlayedOnEnd: false,
            recordsDailyPlayedOnForceQuit: false,
            advancesDailyStreak: false,
            persistsCampaignProgress: true,
            marksRoundInProgress: true,
            recordsLifetimeStats: true);

        public static RoundModePolicy Daily { get; } = new RoundModePolicy(
            RoundMode.Daily,
            requiresLifeToStart: false,
            spendsLifeOnStart: false,
            spendsLifeOnFailure: false,
            spendsLifeOnForceQuit: false,
            grantsTargetCoins: false,
            recordsDailyPlayedOnEnd: true,
            recordsDailyPlayedOnForceQuit: false,
            advancesDailyStreak: true,
            persistsCampaignProgress: false,
            marksRoundInProgress: false,
            recordsLifetimeStats: true);

        public static RoundModePolicy Test { get; } = new RoundModePolicy(
            RoundMode.Test,
            requiresLifeToStart: false,
            spendsLifeOnStart: false,
            spendsLifeOnFailure: false,
            spendsLifeOnForceQuit: false,
            grantsTargetCoins: false,
            recordsDailyPlayedOnEnd: false,
            recordsDailyPlayedOnForceQuit: false,
            advancesDailyStreak: false,
            persistsCampaignProgress: false,
            marksRoundInProgress: false,
            recordsLifetimeStats: false);

        public static RoundModePolicy Tutorial { get; } = new RoundModePolicy(
            RoundMode.Tutorial,
            requiresLifeToStart: false,
            spendsLifeOnStart: false,
            spendsLifeOnFailure: false,
            spendsLifeOnForceQuit: false,
            grantsTargetCoins: false,
            recordsDailyPlayedOnEnd: false,
            recordsDailyPlayedOnForceQuit: false,
            advancesDailyStreak: false,
            persistsCampaignProgress: false,
            marksRoundInProgress: false,
            recordsLifetimeStats: false);

        public RoundMode Mode { get; }
        public bool RequiresLifeToStart { get; }
        public bool SpendsLifeOnStart { get; }
        public bool SpendsLifeOnFailure { get; }
        public bool SpendsLifeOnForceQuit { get; }
        public bool GrantsTargetCoins { get; }
        public bool RecordsDailyPlayedOnEnd { get; }
        public bool RecordsDailyPlayedOnForceQuit { get; }
        public bool AdvancesDailyStreak { get; }
        public bool PersistsCampaignProgress { get; }
        public bool MarksRoundInProgress { get; }
        public bool RecordsLifetimeStats { get; }

        public static RoundModePolicy For(RoundMode mode)
        {
            return mode switch
            {
                RoundMode.Campaign => Campaign,
                RoundMode.Daily => Daily,
                RoundMode.Tutorial => Tutorial,
                _ => Test
            };
        }

        public bool SpendsLifeOn(RoundEndReason reason)
        {
            return reason != RoundEndReason.Complete && SpendsLifeOnFailure;
        }

        public static RoundEndReason ParseReason(string reason)
        {
            if (reason == "Time")
            {
                return RoundEndReason.Time;
            }

            if (reason == "Ended")
            {
                return RoundEndReason.Quit;
            }

            return RoundEndReason.Complete;
        }
    }
}

using System;

namespace SolitaireSummit.Core
{
    public static class DailyStatus
    {
        public const string PlayLabel = "Daily Puzzle";
        public const string ReviewLabel = "Check Status";

        public static bool CanReview(PlayerProfile profile, DateTime utcNow)
        {
            return profile?.daily != null &&
                DailyPuzzleSchedule.HasPlayedOn(profile.daily.playedDateKey, utcNow);
        }

        public static string ButtonLabel(PlayerProfile profile, DateTime utcNow)
        {
            return CanReview(profile, utcNow) ? ReviewLabel : PlayLabel;
        }
    }
}

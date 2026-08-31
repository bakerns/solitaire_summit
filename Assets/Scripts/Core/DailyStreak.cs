using System;

namespace SolitaireSummit.Core
{
    public static class DailyStreak
    {
        public static int Advance(int current, string lastDateKey, DateTime utcNow)
        {
            return Advance(current, lastDateKey, DailyPuzzleSchedule.FormatDateKey(utcNow));
        }

        public static int Advance(int current, string lastDateKey, string todayKey)
        {
            if (string.IsNullOrEmpty(todayKey))
            {
                return 1;
            }

            if (!string.IsNullOrEmpty(lastDateKey) && lastDateKey == todayKey)
            {
                return Math.Max(1, current);
            }

            var yesterday = DailyPuzzleSchedule.PreviousDateKey(todayKey);
            if (!string.IsNullOrEmpty(lastDateKey) && lastDateKey == yesterday)
            {
                return Math.Max(0, current) + 1;
            }

            return 1;
        }
    }
}

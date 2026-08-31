using System;

namespace SolitaireSummit.Core
{
    public static class DailyPuzzleSchedule
    {
        // Calendar day is US Eastern (America/New_York): midnight EDT in summer, midnight EST in winter.
        public const string PlayedDatePrefsKey = "SolitaireSummit.Daily.PlayedDate";
        public const int LevelId = 0;
        public const int TimeLimitSeconds = 240;

        private static TimeZoneInfo _eastern;

        public static TimeZoneInfo EasternTimeZone
        {
            get
            {
                if (_eastern != null)
                {
                    return _eastern;
                }

                _eastern = FindEasternTimeZone();
                return _eastern;
            }
        }

        public static DateTime GetUtcCalendarDate(DateTime utcNow)
        {
            return GetCalendarDate(utcNow);
        }

        public static DateTime GetCalendarDate(DateTime utcNow)
        {
            var eastern = TimeZoneInfo.ConvertTimeFromUtc(ToUtc(utcNow), EasternTimeZone);
            return eastern.Date;
        }

        public static string FormatDateKey(DateTime utcNow)
        {
            return FormatCalendarDateKey(GetCalendarDate(utcNow));
        }

        public static string FormatCalendarDateKey(DateTime calendarDate)
        {
            var day = calendarDate.Date;
            return day.Year.ToString("0000") + "-" + day.Month.ToString("00") + "-" + day.Day.ToString("00");
        }

        public static string PreviousDateKey(DateTime utcNow)
        {
            return FormatCalendarDateKey(GetCalendarDate(utcNow).AddDays(-1));
        }

        public static string PreviousDateKey(string dateKey)
        {
            if (string.IsNullOrEmpty(dateKey) ||
                !DateTime.TryParseExact(
                    dateKey,
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var day))
            {
                return "";
            }

            return FormatCalendarDateKey(day.AddDays(-1));
        }

        public static int GetSeedForUtcDate(DateTime utcNow)
        {
            var day = GetCalendarDate(utcNow);
            unchecked
            {
                var packed = day.Year * 1000 + day.DayOfYear;
                var mixed = packed * 16777619 ^ 0x5EEDDA11;
                var seed = mixed & 0x7fffffff;
                return seed < 1000 ? seed + 1000 : seed;
            }
        }

        public static bool HasPlayedOn(string storedDateKey, DateTime utcNow)
        {
            return !string.IsNullOrEmpty(storedDateKey) && storedDateKey == FormatDateKey(utcNow);
        }

        public static LevelDefinition CreateLevel(DateTime utcNow)
        {
            var seed = GetSeedForUtcDate(utcNow);
            var report = PuzzleDifficultyEvaluator.AnalyzeStandard(seed);
            var target = Math.Max(50, report.EstimatedTargetScore);
            var ceiling = Math.Max(target + 250, report.ScoreCeilingEstimate);
            return new LevelDefinition(
                id: LevelId,
                seed: seed,
                timeLimitSeconds: TimeLimitSeconds,
                oneStarScore: target,
                twoStarScore: ceiling,
                threeStarScore: ceiling,
                difficultyScore: report.DifficultyScore);
        }

        internal static DateTime ToUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
            {
                return value;
            }

            if (value.Kind == DateTimeKind.Local)
            {
                return value.ToUniversalTime();
            }

            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static TimeZoneInfo FindEasternTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }

            return TimeZoneInfo.CreateCustomTimeZone("EST", TimeSpan.FromHours(-5), "Eastern", "EST");
        }
    }
}

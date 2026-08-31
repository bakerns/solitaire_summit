using System;

namespace SolitaireSummit.Core
{
    public readonly struct MissionWindow
    {
        public MissionWindow(long id, DateTime startUtc, DateTime endUtc)
        {
            Id = Math.Max(0, id);
            StartUtc = startUtc;
            EndUtc = endUtc;
        }

        public long Id { get; }
        public DateTime StartUtc { get; }
        public DateTime EndUtc { get; }

        public TimeSpan Remaining(DateTime utcNow)
        {
            var remaining = EndUtc - MissionWindowSchedule.ToUtc(utcNow);
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }

    public static class MissionWindowSchedule
    {
        public static readonly DateTime EpochUtc = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        public static readonly TimeSpan Duration = TimeSpan.FromHours(48);

        public static long WindowId(DateTime utcNow)
        {
            var elapsed = ToUtc(utcNow) - EpochUtc;
            if (elapsed.Ticks < 0)
            {
                return 0;
            }

            return elapsed.Ticks / Duration.Ticks;
        }

        public static MissionWindow WindowAt(DateTime utcNow)
        {
            return WindowForId(WindowId(utcNow));
        }

        public static MissionWindow WindowForId(long windowId)
        {
            var id = Math.Max(0, windowId);
            var start = EpochUtc.AddTicks(Duration.Ticks * id);
            return new MissionWindow(id, start, start + Duration);
        }

        public static string FormatRemaining(TimeSpan remaining)
        {
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }

            var hours = (int)Math.Floor(remaining.TotalHours);
            return hours.ToString("00") + ":" + remaining.Minutes.ToString("00") + ":" + remaining.Seconds.ToString("00");
        }

        public static DateTime ToUtc(DateTime value)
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
    }
}

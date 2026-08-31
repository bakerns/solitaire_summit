using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class StatsHubTests
    {
        [Test]
        public void NewProfileUsesEmptyCareerMarksAndDefaultLayout()
        {
            var hub = StatsHub.Snapshot(PlayerProfiles.CreateNew());

            Assert.IsFalse(hub.HasPlayed);
            Assert.IsFalse(hub.HasScored);
            Assert.AreEqual("0", hub.GamesValue);
            Assert.AreEqual("0", hub.ClearsValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.WinRateValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.BestScoreValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.AverageScoreValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.FastestValue);
            Assert.AreEqual("1", hub.CampaignLevelValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.CampaignBestValue);
            Assert.AreEqual("0", hub.CampaignClearsValue);
            Assert.AreEqual("0", hub.DailyClearsValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.DailyBestValue);
            Assert.AreEqual("0", hub.DailyStreakValue);
            CollectionAssert.AreEqual(StatsHub.Layout, hub.Sections);
            CollectionAssert.AreEqual(
                new[]
                {
                    StatsHubSection.Career,
                    StatsHubSection.Scores,
                    StatsHubSection.Campaign,
                    StatsHubSection.Daily
                },
                hub.Sections);
        }

        [Test]
        public void CompletedCampaignRoundFillsCareerScoresAndCampaign()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                1200,
                1000,
                now,
                remainingSeconds: 60,
                timerLengthSeconds: 180);

            var hub = StatsHub.Snapshot(profile);
            Assert.IsTrue(hub.HasPlayed);
            Assert.IsTrue(hub.HasScored);
            Assert.AreEqual("1", hub.GamesValue);
            Assert.AreEqual("1", hub.ClearsValue);
            Assert.AreEqual("100%", hub.WinRateValue);
            Assert.AreEqual("1200", hub.BestScoreValue);
            Assert.AreEqual("1200", hub.AverageScoreValue);
            Assert.AreEqual("2:00", hub.FastestValue);
            Assert.AreEqual("2", hub.CampaignLevelValue);
            Assert.AreEqual("1200", hub.CampaignBestValue);
            Assert.AreEqual("1", hub.CampaignClearsValue);
            Assert.AreEqual("0", hub.DailyClearsValue);
            Assert.AreEqual(StatsHub.EmptyMark, hub.DailyBestValue);
        }

        [Test]
        public void MixedRoundsFormatWinRateAverageAndStreakPair()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                900,
                1000,
                now,
                remainingSeconds: 30,
                timerLengthSeconds: 180);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Time,
                1,
                300,
                1000,
                now,
                remainingSeconds: 0,
                timerLengthSeconds: 180);
            profile.daily.streakCount = 2;
            profile.lifetime.longestDailyStreak = 6;

            var hub = StatsHub.Snapshot(profile);
            Assert.AreEqual("2", hub.GamesValue);
            Assert.AreEqual("1", hub.ClearsValue);
            Assert.AreEqual("50%", hub.WinRateValue);
            Assert.AreEqual("900", hub.BestScoreValue);
            Assert.AreEqual("600", hub.AverageScoreValue);
            Assert.AreEqual("2:30", hub.FastestValue);
            Assert.AreEqual("2 / 6", hub.DailyStreakValue);
        }

        [Test]
        public void FormattersCoverEmptyClockAndStreakCases()
        {
            Assert.AreEqual(StatsHub.EmptyMark, StatsHub.FormatWinRate(1d, 0));
            Assert.AreEqual("67%", StatsHub.FormatWinRate(2d / 3d, 3));
            Assert.AreEqual(StatsHub.EmptyMark, StatsHub.FormatScore(1400, 0));
            Assert.AreEqual("1400", StatsHub.FormatScore(1400, 1));
            Assert.AreEqual(StatsHub.EmptyMark, StatsHub.FormatFastest(false, 90));
            Assert.AreEqual("1:30", StatsHub.FormatFastest(true, 90));
            Assert.AreEqual("0:00", StatsHub.FormatClock(0));
            Assert.AreEqual("61:01", StatsHub.FormatClock(3661));
            Assert.AreEqual("3", StatsHub.FormatStreak(3, 3));
            Assert.AreEqual("3 / 6", StatsHub.FormatStreak(3, 6));
            Assert.AreEqual("4", StatsHub.FormatStreak(4, 2));
        }
    }
}

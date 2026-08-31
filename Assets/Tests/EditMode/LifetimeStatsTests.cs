using System;
using NUnit.Framework;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class LifetimeStatsTests
    {
        [Test]
        public void CampaignCompleteUpdatesBestAverageAndFastestClear()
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

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(1, stats.GamesPlayed);
            Assert.AreEqual(1, stats.Clears);
            Assert.AreEqual(0, stats.Fails);
            Assert.AreEqual(1, stats.CampaignGames);
            Assert.AreEqual(1, stats.CampaignClears);
            Assert.AreEqual(0, stats.DailyGames);
            Assert.AreEqual(1200, stats.BestScore);
            Assert.AreEqual(1200, stats.BestCampaignScore);
            Assert.AreEqual(1200, stats.AverageScore);
            Assert.AreEqual(1d, stats.WinRate);
            Assert.IsTrue(stats.HasFastestClear);
            Assert.AreEqual(120, stats.FastestClearSeconds);
            Assert.AreEqual(2, stats.HighestCampaignLevel);
        }

        [Test]
        public void AverageUsesEveryScoredRoundAndFastestOnlyUsesClears()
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
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                1500,
                1000,
                now,
                remainingSeconds: 90,
                timerLengthSeconds: 180);

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(3, stats.GamesPlayed);
            Assert.AreEqual(2, stats.Clears);
            Assert.AreEqual(1, stats.Fails);
            Assert.AreEqual(1500, stats.BestScore);
            Assert.AreEqual(900, stats.AverageScore);
            Assert.IsTrue(stats.HasFastestClear);
            Assert.AreEqual(90, stats.FastestClearSeconds);
            Assert.AreEqual(2d / 3d, stats.WinRate, 0.0001);
        }

        [Test]
        public void CampaignTimeoutAndQuitCountAsFailsNotClears()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Time,
                1,
                400,
                1000,
                now,
                remainingSeconds: 0,
                timerLengthSeconds: 180);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Quit,
                1,
                250,
                1000,
                now,
                remainingSeconds: 80,
                timerLengthSeconds: 180);

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(2, stats.GamesPlayed);
            Assert.AreEqual(0, stats.Clears);
            Assert.AreEqual(2, stats.Fails);
            Assert.AreEqual(400, stats.BestScore);
            Assert.AreEqual(325, stats.AverageScore);
            Assert.IsFalse(stats.HasFastestClear);
            Assert.AreEqual(0, stats.FastestClearSeconds);
        }

        [Test]
        public void DailyRoundsCountSeparatelyAndTrackLongestStreak()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Daily,
                RoundEndReason.Complete,
                0,
                880,
                1000,
                now,
                "2026-08-23",
                remainingSeconds: 100,
                timerLengthSeconds: 240);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Daily,
                RoundEndReason.Quit,
                0,
                200,
                1000,
                now.AddDays(1),
                "2026-08-24",
                remainingSeconds: 40,
                timerLengthSeconds: 240);

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(2, stats.GamesPlayed);
            Assert.AreEqual(1, stats.Clears);
            Assert.AreEqual(1, stats.Fails);
            Assert.AreEqual(0, stats.CampaignGames);
            Assert.AreEqual(2, stats.DailyGames);
            Assert.AreEqual(1, stats.DailyClears);
            Assert.AreEqual(880, stats.BestDailyScore);
            Assert.AreEqual(540, stats.AverageScore);
            Assert.AreEqual(2, stats.LongestDailyStreak);
            Assert.AreEqual(2, stats.CurrentDailyStreak);
            Assert.IsTrue(stats.HasFastestClear);
            Assert.AreEqual(140, stats.FastestClearSeconds);
        }

        [Test]
        public void TestAndTutorialModesDoNotWriteLifetimeStats()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Test,
                RoundEndReason.Complete,
                1,
                9000,
                1000,
                now,
                remainingSeconds: 10,
                timerLengthSeconds: 180);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Tutorial,
                RoundEndReason.Complete,
                1,
                8000,
                1000,
                now,
                remainingSeconds: 5,
                timerLengthSeconds: 180);

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(0, stats.GamesPlayed);
            Assert.AreEqual(0, stats.BestScore);
            Assert.IsFalse(stats.HasFastestClear);
            Assert.AreEqual(1, profile.campaign.highestUnlocked);
        }

        [Test]
        public void AbandonedCampaignRoundCountsAsAnUnscoredFail()
        {
            var now = new DateTime(2026, 8, 23, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            PlayerProfiles.SetCampaignRoundInProgress(profile, true);

            Assert.IsTrue(PlayerProfiles.ConsumeAbandonedCampaignRound(profile, economy, now));

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(1, stats.GamesPlayed);
            Assert.AreEqual(0, stats.GamesScored);
            Assert.AreEqual(0, stats.Clears);
            Assert.AreEqual(1, stats.Fails);
            Assert.AreEqual(1, stats.CampaignGames);
            Assert.AreEqual(0, stats.AverageScore);
            Assert.AreEqual(0, stats.BestScore);
            Assert.IsFalse(stats.HasFastestClear);
            Assert.IsTrue(PlayerProfiles.HasProgress(profile));
        }

        [Test]
        public void MissingLifetimeJsonHydratesEmptyStatsAndClampRepairsNegatives()
        {
            var json = "{\"schemaVersion\":2,\"installId\":\"abc123def456abc123def456abc123de\",\"campaign\":{\"highestUnlocked\":3,\"selectedLevelId\":3,\"levels\":[]}}";
            Assert.IsTrue(PlayerProfiles.TryParse(json, out var profile));
            Assert.AreEqual(PlayerProfile.CurrentSchemaVersion, profile.schemaVersion);
            Assert.IsNotNull(profile.lifetime);
            Assert.AreEqual(0, profile.lifetime.gamesPlayed);

            profile.lifetime.gamesPlayed = -4;
            profile.lifetime.scoreSum = -90;
            profile.lifetime.bestScore = -12;
            profile.lifetime.hasFastestClear = true;
            profile.lifetime.fastestClearSeconds = -8;
            profile.lifetime.clears = 0;
            PlayerProfiles.Clamp(profile);

            var stats = LifetimeStats.Snapshot(profile);
            Assert.AreEqual(0, stats.GamesPlayed);
            Assert.AreEqual(0, stats.BestScore);
            Assert.IsFalse(stats.HasFastestClear);
            Assert.AreEqual(0, stats.FastestClearSeconds);
        }

        [Test]
        public void LifetimeStatsSurviveJsonRoundTrip()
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
                1400,
                1000,
                now,
                remainingSeconds: 45,
                timerLengthSeconds: 180);

            Assert.IsTrue(PlayerProfiles.TryParse(JsonUtility.ToJson(profile), out var restored));
            var stats = LifetimeStats.Snapshot(restored);
            Assert.AreEqual(1, stats.GamesPlayed);
            Assert.AreEqual(1, stats.Clears);
            Assert.AreEqual(1400, stats.BestScore);
            Assert.IsTrue(stats.HasFastestClear);
            Assert.AreEqual(135, stats.FastestClearSeconds);
        }

        [Test]
        public void ElapsedSecondsUsesTheClockCeilingAndIgnoresTimeBoostOverflow()
        {
            Assert.AreEqual(120, LifetimeStats.ElapsedSeconds(180, 60.0));
            Assert.AreEqual(1, LifetimeStats.ElapsedSeconds(180, 179.2));
            Assert.AreEqual(0, LifetimeStats.ElapsedSeconds(180, 181.0));
            Assert.AreEqual(0, LifetimeStats.ElapsedSeconds(0, 10.0));
        }
    }
}

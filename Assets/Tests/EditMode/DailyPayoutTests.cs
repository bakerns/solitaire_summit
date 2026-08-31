using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class DailyPayoutTests
    {
        [Test]
        public void PodiumPaysEvenWhenTheFieldIsTiny()
        {
            Assert.AreEqual(1000, DailyPayout.CoinsFor(1, 3));
            Assert.AreEqual(750, DailyPayout.CoinsFor(2, 3));
            Assert.AreEqual(500, DailyPayout.CoinsFor(3, 3));
            Assert.AreEqual(0, DailyPayout.CoinsFor(4, 9));
        }

        [Test]
        public void RemainingTopTenPercentPaysOnlyWhenAtLeastTenPlayed()
        {
            Assert.AreEqual(0, DailyPayout.CoinsFor(4, 10));
            Assert.AreEqual(100, DailyPayout.CoinsFor(4, 40));
            Assert.AreEqual(100, DailyPayout.CoinsFor(10, 100));
            Assert.AreEqual(0, DailyPayout.CoinsFor(11, 100));
            Assert.AreEqual("3rd · 500 coins", DailyPayout.FormatLine(3, 500));
            Assert.AreEqual("YOU WON", DailyPayout.FormatTitle(1));
            Assert.AreEqual("PODIUM FINISH", DailyPayout.FormatTitle(3));
            Assert.AreEqual("NICE FINISH", DailyPayout.FormatTitle(8));
        }

        [Test]
        public void YesterdayPayoutIsClaimedOnceFromTheArchivedBoard()
        {
            var played = new DateTime(2026, 8, 21, 16, 0, 0, DateTimeKind.Utc);
            var nextMorning = new DateTime(2026, 8, 22, 8, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var dateKey = DailyPuzzleSchedule.FormatDateKey(played);
            var board = new MemoryDailyLeaderboard();
            board.Submit(profile.installId, dateKey, 1200);
            board.Submit("rival", dateKey, 1800);
            board.ArchiveDay(dateKey);
            PlayerProfiles.RecordDailyPlayed(profile, played, dateKey);

            Assert.IsTrue(DailyPayout.ShouldAttempt(profile, nextMorning));
            Assert.IsFalse(DailyPayout.ShouldAttempt(profile, played));

            var standing = board.GetArchived(profile.installId, dateKey);
            var first = DailyPayout.Settle(profile, economy, dateKey, standing);
            Assert.IsTrue(first.ShowsOverlay);
            Assert.AreEqual(750, first.Coins);
            Assert.AreEqual(2, first.Rank);
            Assert.AreEqual(1750, economy.Coins);

            var second = DailyPayout.Settle(profile, economy, dateKey, standing);
            Assert.IsTrue(second.AlreadyClaimed);
            Assert.AreEqual(0, second.Coins);
            Assert.AreEqual(1750, economy.Coins);
            Assert.IsFalse(DailyPayout.ShouldAttempt(profile, nextMorning));
        }

        [Test]
        public void ArchivedVersionIdMatchesTheEasternDayThatJustReset()
        {
            const string json =
                "{\"versionId\":\"current\",\"results\":[{\"id\":\"ver-21\",\"start\":\"2026-08-21T04:00:00Z\",\"end\":\"2026-08-22T04:00:00Z\"}]}";
            Assert.AreEqual("ver-21", DailyLeaderboard.FindArchivedVersionId(json, "2026-08-21"));
            Assert.AreEqual("", DailyLeaderboard.FindArchivedVersionId(json, "2026-08-20"));
            Assert.AreEqual("ver-21", DailyLeaderboard.FindArchivedVersionId(json, "2026-08-20", "2026-08-20"));
        }

        [Test]
        public void FailedScoreSendStaysQueuedUntilTheSameEasternDaySucceeds()
        {
            var now = new DateTime(2026, 8, 21, 16, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.QueueDailySubmit(profile, "2026-08-21", 880);
            Assert.IsTrue(PlayerProfiles.HasPendingDailySubmit(profile, now));
            Assert.IsFalse(PlayerProfiles.HasPendingDailySubmit(profile, now.AddDays(1)));

            PlayerProfiles.MarkDailySubmitComplete(profile);
            Assert.IsFalse(PlayerProfiles.HasPendingDailySubmit(profile, now));
        }

        [Test]
        public void PriorDayReviewDataIsDiscardedAfterTheEasternDateRolls()
        {
            var now = new DateTime(2026, 8, 21, 16, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.CaptureDailyResult(
                profile,
                "2026-08-21",
                new ScoringState { Score = 640, Matches = 4 },
                640,
                1000,
                new DailyLeaderboardStanding(true, 2, 9, 640, "2026-08-21"));

            Assert.IsTrue(DailyStatus.CanReview(profile, now));
            PlayerProfiles.DiscardExpiredDailyReview(profile, now);
            Assert.AreEqual(2, profile.daily.lastRank);

            PlayerProfiles.DiscardExpiredDailyReview(profile, now.AddDays(1));
            Assert.IsFalse(DailyStatus.CanReview(profile, now.AddDays(1)));
            Assert.AreEqual(0, profile.daily.lastRank);
            Assert.AreEqual(0, profile.daily.lastScore);
            Assert.AreEqual("", PlayerProfiles.LastDailyStanding(profile).FormatLine());
        }
    }
}

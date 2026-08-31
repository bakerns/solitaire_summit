using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class DailyLeaderboardTests
    {
        [Test]
        public void DailyPuzzleUsesMidnightEasternForEveryPlayer()
        {
            var summerBefore = new DateTime(2026, 8, 16, 3, 59, 0, DateTimeKind.Utc);
            var summerAfter = new DateTime(2026, 8, 16, 4, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual("2026-08-15", DailyPuzzleSchedule.FormatDateKey(summerBefore));
            Assert.AreEqual("2026-08-16", DailyPuzzleSchedule.FormatDateKey(summerAfter));
            Assert.AreNotEqual(
                DailyPuzzleSchedule.GetSeedForUtcDate(summerBefore),
                DailyPuzzleSchedule.GetSeedForUtcDate(summerAfter));

            var winterBefore = new DateTime(2026, 1, 15, 4, 59, 0, DateTimeKind.Utc);
            var winterAfter = new DateTime(2026, 1, 15, 5, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual("2026-01-14", DailyPuzzleSchedule.FormatDateKey(winterBefore));
            Assert.AreEqual("2026-01-15", DailyPuzzleSchedule.FormatDateKey(winterAfter));
        }

        [Test]
        public void RankIsOneBasedAndCountsEveryoneWhoPlayedThatEasternDay()
        {
            var board = new MemoryDailyLeaderboard();
            board.Submit("a", "2026-08-21", 900);
            board.Submit("b", "2026-08-21", 1400);
            board.Submit("c", "2026-08-21", 1100);
            board.Submit("d", "2026-08-22", 9999);

            var standing = board.Get("c", "2026-08-21");
            Assert.IsTrue(standing.Available);
            Assert.AreEqual(2, standing.Rank);
            Assert.AreEqual(3, standing.PlayerCount);
            Assert.AreEqual("#2 of 3", standing.FormatLine());
            Assert.AreEqual("", DailyLeaderboardStanding.None.FormatLine());
        }

        [Test]
        public void SamePlayerKeepsBestScoreAndTiedPlayersKeepFirstSubmitAhead()
        {
            var board = new MemoryDailyLeaderboard();
            board.Submit("a", "2026-08-21", 1000);
            board.Submit("b", "2026-08-21", 1000);
            board.Submit("a", "2026-08-21", 800);

            var first = board.Get("a", "2026-08-21");
            var second = board.Get("b", "2026-08-21");
            Assert.AreEqual(1, first.Rank);
            Assert.AreEqual(2, second.Rank);
            Assert.AreEqual(1000, first.Score);
            Assert.AreEqual(2, first.PlayerCount);
        }

        [Test]
        public void DailySettlementStampsTheSessionDateAndAllowsARankSubmit()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var started = RoundStart.TryBegin(profile, economy, RoundMode.Daily, 0, now);

            Assert.IsTrue(DailyLeaderboard.ShouldSubmit(RoundModePolicy.Daily));
            Assert.IsFalse(DailyLeaderboard.ShouldSubmit(RoundModePolicy.Campaign));
            Assert.AreEqual(DailyPuzzleSchedule.FormatDateKey(now), started.Session.DateKey);

            var result = RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Daily,
                RoundEndReason.Complete,
                0,
                880,
                1000,
                now.AddHours(20),
                started.Session.DateKey);

            Assert.IsTrue(result.DailyRecorded);
            Assert.IsTrue(DailyStatus.CanReview(profile, now));
            Assert.AreEqual(DailyStatus.ReviewLabel, DailyStatus.ButtonLabel(profile, now));
            Assert.AreEqual(started.Session.DateKey, profile.daily.playedDateKey);
        }

        [Test]
        public void UnplayedDailyUsesPlayLabelUntilTheDayIsRecorded()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            Assert.IsFalse(DailyStatus.CanReview(profile, now));
            Assert.AreEqual(DailyStatus.PlayLabel, DailyStatus.ButtonLabel(profile, now));

            PlayerProfiles.CaptureDailyResult(
                profile,
                DailyPuzzleSchedule.FormatDateKey(now),
                new ScoringState { Score = 640, Matches = 4, StreakBonus = 20 },
                640,
                1000,
                new DailyLeaderboardStanding(true, 2, 9, 640, DailyPuzzleSchedule.FormatDateKey(now)));

            Assert.AreEqual("Check Status", DailyStatus.ButtonLabel(profile, now));
            Assert.AreEqual("#2 of 9", PlayerProfiles.LastDailyStanding(profile).FormatLine());
            Assert.AreEqual(DailyStatus.PlayLabel, DailyStatus.ButtonLabel(profile, now.AddDays(1)));
        }
    }
}

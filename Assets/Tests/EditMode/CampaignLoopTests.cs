using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class CampaignLoopTests
    {
        [Test]
        public void StarsFollowLevelThresholds()
        {
            var level = new LevelDefinition(12, 1, 240, 1000, 1500, 2000, 20);

            Assert.AreEqual(0, CampaignProgress.StarsFor(level, 999));
            Assert.AreEqual(1, CampaignProgress.StarsFor(level, 1000));
            Assert.AreEqual(2, CampaignProgress.StarsFor(level, 1500));
            Assert.AreEqual(3, CampaignProgress.StarsFor(level, 2000));
        }

        [Test]
        public void ReachingTargetUnlocksTheNextLevelAndSelectsIt()
        {
            var update = CampaignProgress.ApplyResult(3, 1200, 1000, 0, 3, 300);

            Assert.IsTrue(update.UnlockedNext);
            Assert.AreEqual(4, update.HighestUnlocked);
            Assert.AreEqual(4, update.SelectedLevelId);
            Assert.AreEqual(1200, update.BestScore);
        }

        [Test]
        public void MissingTargetKeepsTheSameLevelSelected()
        {
            var update = CampaignProgress.ApplyResult(3, 800, 1000, 900, 3, 300);

            Assert.IsFalse(update.UnlockedNext);
            Assert.AreEqual(3, update.HighestUnlocked);
            Assert.AreEqual(3, update.SelectedLevelId);
            Assert.AreEqual(900, update.BestScore);
        }

        [Test]
        public void BetterScoreReplacesBestWithoutMovingTheCurrentLevel()
        {
            var update = CampaignProgress.ApplyResult(2, 1800, 1000, 1100, 5, 300);

            Assert.IsFalse(update.UnlockedNext);
            Assert.AreEqual(5, update.HighestUnlocked);
            Assert.AreEqual(5, update.SelectedLevelId);
            Assert.AreEqual(1800, update.BestScore);
        }

        [Test]
        public void FinalCatalogLevelDoesNotUnlockPastTheEnd()
        {
            var last = SummitLevelCatalog.LevelCount;
            var update = CampaignProgress.ApplyResult(last, 5000, 1000, 0, last, last);

            Assert.IsFalse(update.UnlockedNext);
            Assert.AreEqual(last, update.HighestUnlocked);
            Assert.AreEqual(last, update.SelectedLevelId);
        }

        [Test]
        public void DailyStreakStartsOverAndCountsConsecutiveDays()
        {
            var day = new DateTime(2026, 8, 17, 18, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(1, DailyStreak.Advance(0, "", day));
            Assert.AreEqual(1, DailyStreak.Advance(1, DailyPuzzleSchedule.FormatDateKey(day), day));
            Assert.AreEqual(4, DailyStreak.Advance(3, DailyPuzzleSchedule.FormatDateKey(day.AddDays(-1)), day));
            Assert.AreEqual(1, DailyStreak.Advance(12, DailyPuzzleSchedule.FormatDateKey(day.AddDays(-3)), day));
        }
    }
}

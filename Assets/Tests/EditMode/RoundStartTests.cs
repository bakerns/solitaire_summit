using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class RoundStartTests
    {
        [TearDown]
        public void ResetActiveCatalog()
        {
            EconomyCatalog.SetActive(null);
        }

        [Test]
        public void CampaignStartsOnTheCurrentLevelWithoutSpendingALife()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var result = RoundStart.TryBegin(profile, economy, RoundMode.Campaign, 1, now);

            Assert.IsTrue(result.Allowed);
            Assert.AreEqual(RoundStartFailure.None, result.Failure);
            Assert.IsFalse(result.SpentLife);
            Assert.AreEqual(5, economy.Lives);
            Assert.IsTrue(profile.flags.campaignRoundInProgress);
            Assert.IsNotNull(result.Session);
            Assert.IsTrue(result.Session.IsOpen);
            Assert.AreEqual(RoundMode.Campaign, result.Session.Mode);
        }

        [Test]
        public void CampaignRefusesWhenOutOfLivesEvenAfterRegenTickHasNotLanded()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var config = EconomyConfig.Default();
            config.StartingLives = 1;
            var profile = PlayerProfiles.CreateNew(config);
            var economy = PlayerProfiles.HydrateEconomy(profile, config);
            Assert.IsTrue(economy.TrySpendLife(now));
            PlayerProfiles.CaptureEconomy(profile, economy);

            Assert.AreEqual(
                RoundStartFailure.NoLives,
                RoundStart.WhyCannotStart(profile, economy, RoundMode.Campaign, 1, now));
            Assert.IsFalse(RoundStart.TryBegin(profile, economy, RoundMode.Campaign, 1, now).Allowed);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
        }

        [Test]
        public void CampaignBecomesStartableWhenALifeRegens()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var config = EconomyConfig.Default();
            config.StartingLives = 1;
            var profile = PlayerProfiles.CreateNew(config);
            var economy = PlayerProfiles.HydrateEconomy(profile, config);
            Assert.IsTrue(economy.TrySpendLife(now));

            Assert.IsFalse(RoundStart.CanStart(profile, economy, RoundMode.Campaign, 1, now.AddMinutes(19)));
            Assert.IsTrue(RoundStart.CanStart(profile, economy, RoundMode.Campaign, 1, now.AddMinutes(20)));
            var result = RoundStart.TryBegin(profile, economy, RoundMode.Campaign, 1, now.AddMinutes(20));
            Assert.IsTrue(result.Allowed);
            Assert.AreEqual(1, economy.Lives);
            Assert.AreEqual(1, profile.economy.lives);
        }

        [Test]
        public void CampaignOnlyAllowsTheCurrentUnlock()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            profile.campaign.highestUnlocked = 4;
            profile.campaign.selectedLevelId = 4;
            var economy = PlayerProfiles.HydrateEconomy(profile);

            Assert.AreEqual(
                RoundStartFailure.LevelLocked,
                RoundStart.WhyCannotStart(profile, economy, RoundMode.Campaign, 3, now));
            Assert.AreEqual(
                RoundStartFailure.LevelLocked,
                RoundStart.WhyCannotStart(profile, economy, RoundMode.Campaign, 5, now));
            Assert.IsTrue(RoundStart.CanStart(profile, economy, RoundMode.Campaign, 4, now));

            var broke = PlayerEconomy.CreateNew(new EconomyConfig { StartingLives = 0, StartingCoins = 0 });
            Assert.AreEqual(
                RoundStartFailure.LevelLocked,
                RoundStart.WhyCannotStart(profile, broke, RoundMode.Campaign, 3, now));
            Assert.AreEqual(
                RoundStartFailure.NoLives,
                RoundStart.WhyCannotStart(profile, broke, RoundMode.Campaign, 4, now));
        }

        [Test]
        public void CampaignCannotStartTwiceWithoutSettling()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            Assert.IsTrue(RoundStart.TryBegin(profile, economy, RoundMode.Campaign, 1, now).Allowed);

            Assert.AreEqual(
                RoundStartFailure.RoundAlreadyOpen,
                RoundStart.WhyCannotStart(profile, economy, RoundMode.Campaign, 1, now));

            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Quit,
                1,
                0,
                1000,
                now);

            Assert.IsTrue(RoundStart.CanStart(profile, economy, RoundMode.Campaign, 1, now));
        }

        [Test]
        public void DailyIsOncePerCalendarDayAndDoesNotUseLives()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var config = EconomyConfig.Default();
            config.StartingLives = 0;
            var economy = PlayerEconomy.CreateNew(config);

            var first = RoundStart.TryBegin(profile, economy, RoundMode.Daily, 0, now);
            Assert.IsTrue(first.Allowed);
            Assert.IsFalse(first.SpentLife);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
            Assert.AreEqual("", profile.daily.playedDateKey);
            Assert.AreEqual(RoundMode.Daily, first.Session.Mode);
            Assert.AreEqual(DailyPuzzleSchedule.FormatDateKey(now), first.Session.DateKey);

            PlayerProfiles.RecordDailyPlayed(profile, now);
            Assert.AreEqual(
                RoundStartFailure.DailyAlreadyPlayed,
                RoundStart.WhyCannotStart(profile, economy, RoundMode.Daily, 0, now));
            Assert.IsTrue(RoundStart.CanStart(profile, economy, RoundMode.Daily, 0, now.AddDays(1)));
        }

        [Test]
        public void TestAlwaysStartsEvenWithNoLivesAndDailyAlreadyPlayed()
        {
            var now = new DateTime(2026, 8, 21, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.RecordDailyPlayed(profile, now);
            var config = EconomyConfig.Default();
            config.StartingLives = 0;
            var economy = PlayerEconomy.CreateNew(config);

            var result = RoundStart.TryBegin(profile, economy, RoundMode.Test, 99, now);

            Assert.IsTrue(result.Allowed);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
            Assert.AreEqual("2026-08-21", profile.daily.playedDateKey);
            Assert.AreEqual(0, economy.Lives);
            Assert.AreEqual(RoundMode.Test, result.Session.Mode);
        }

        [Test]
        public void RecommendedPlayModeIsTutorialUntilItIsCompleted()
        {
            var profile = PlayerProfiles.CreateNew();
            Assert.AreEqual(RoundMode.Tutorial, RoundStart.RecommendedPlayMode(profile));
            PlayerProfiles.SetTutorialComplete(profile, true);
            Assert.AreEqual(RoundMode.Campaign, RoundStart.RecommendedPlayMode(profile));
        }
    }
}

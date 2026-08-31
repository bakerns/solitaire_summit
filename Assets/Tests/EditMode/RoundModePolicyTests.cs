using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class RoundModePolicyTests
    {
        [Test]
        public void CampaignNeverSpendsALifeOnStartOrWin()
        {
            var policy = RoundModePolicy.Campaign;

            Assert.IsTrue(policy.RequiresLifeToStart);
            Assert.IsFalse(policy.SpendsLifeOnStart);
            Assert.IsFalse(policy.SpendsLifeOn(RoundEndReason.Complete));
            Assert.IsTrue(policy.SpendsLifeOn(RoundEndReason.Time));
            Assert.IsTrue(policy.SpendsLifeOn(RoundEndReason.Quit));
            Assert.IsTrue(policy.SpendsLifeOnForceQuit);
        }

        [Test]
        public void DailyAndTestDoNotUseLives()
        {
            Assert.IsFalse(RoundModePolicy.Daily.RequiresLifeToStart);
            Assert.IsFalse(RoundModePolicy.Daily.SpendsLifeOnStart);
            Assert.IsFalse(RoundModePolicy.Daily.SpendsLifeOn(RoundEndReason.Quit));
            Assert.IsFalse(RoundModePolicy.Daily.SpendsLifeOnForceQuit);
            Assert.IsFalse(RoundModePolicy.Test.RequiresLifeToStart);
            Assert.IsFalse(RoundModePolicy.Test.SpendsLifeOnFailure);
            Assert.IsFalse(RoundModePolicy.Tutorial.RequiresLifeToStart);
            Assert.IsFalse(RoundModePolicy.Tutorial.SpendsLifeOnFailure);
            Assert.IsFalse(RoundModePolicy.Tutorial.MarksRoundInProgress);
            Assert.IsFalse(RoundModePolicy.Tutorial.PersistsCampaignProgress);
            Assert.IsTrue(RoundModePolicy.Campaign.RecordsLifetimeStats);
            Assert.IsTrue(RoundModePolicy.Daily.RecordsLifetimeStats);
            Assert.IsFalse(RoundModePolicy.Test.RecordsLifetimeStats);
            Assert.IsFalse(RoundModePolicy.Tutorial.RecordsLifetimeStats);
        }

        [Test]
        public void CampaignWinDoesNotSpendALifeAndPaysFirstClearCoinsOnce()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var first = RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                1200,
                1000,
                now);

            Assert.IsFalse(first.SpentLife);
            Assert.AreEqual(5, economy.Lives);
            Assert.IsTrue(first.UnlockedNext);
            Assert.AreEqual(2, profile.campaign.highestUnlocked);
            Assert.Greater(first.CoinsGranted, 0);
            Assert.AreEqual(1000 + first.CoinsGranted, economy.Coins);
            Assert.IsTrue(PlayerProfiles.HasClaimedFirstClearCoins(profile, 1));

            var coinsAfterFirst = economy.Coins;
            var second = RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                1800,
                1000,
                now);

            Assert.AreEqual(0, second.CoinsGranted);
            Assert.AreEqual(coinsAfterFirst, economy.Coins);
            Assert.AreEqual(5, economy.Lives);
        }

        [Test]
        public void CampaignTimeoutSpendsALifeWithoutPayingCoins()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var result = RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Time,
                1,
                400,
                1000,
                now);

            Assert.IsTrue(result.SpentLife);
            Assert.AreEqual(4, economy.Lives);
            Assert.AreEqual(0, result.CoinsGranted);
            Assert.AreEqual(1000, economy.Coins);
            Assert.AreEqual(1, profile.campaign.highestUnlocked);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
        }

        [Test]
        public void DailyEndRecordsTheDayAndStreakWithoutTouchingLives()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var result = RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Daily,
                RoundEndReason.Quit,
                0,
                800,
                1000,
                now);

            Assert.IsFalse(result.SpentLife);
            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(1000, economy.Coins);
            Assert.IsTrue(result.DailyRecorded);
            Assert.AreEqual("2026-08-20", profile.daily.playedDateKey);
            Assert.AreEqual(1, result.StreakCount);
            Assert.AreEqual(1, profile.campaign.highestUnlocked);
        }

        [Test]
        public void TestModeLeavesTheProfileAlone()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Test,
                RoundEndReason.Quit,
                1,
                5000,
                1000,
                now);

            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(1000, economy.Coins);
            Assert.AreEqual(1, profile.campaign.highestUnlocked);
            Assert.AreEqual("", profile.daily.playedDateKey);
            Assert.AreEqual(0, profile.daily.streakCount);
            Assert.AreEqual(0, profile.lifetime.gamesPlayed);
            Assert.AreEqual(0, profile.lifetime.bestScore);
        }
    }
}

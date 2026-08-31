using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class RewardClaimTests
    {
        [TearDown]
        public void ResetActiveCatalog()
        {
            EconomyCatalog.SetActive(null);
        }

        [Test]
        public void ClaimingANamedRewardPaysOnceAndStampsTheSave()
        {
            var catalog = CatalogWithTutorialGift();
            var profile = PlayerProfiles.CreateNew(EconomyConfig.FromCatalog(catalog));
            var economy = PlayerProfiles.HydrateEconomy(profile, EconomyConfig.FromCatalog(catalog));

            var first = RewardClaim.TryClaim(profile, economy, "tutorial.complete", catalog);

            Assert.IsTrue(first.Success);
            Assert.AreEqual(200, first.CoinsGranted);
            Assert.AreEqual(1200, economy.Coins);
            Assert.AreEqual(2, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.IsTrue(RewardClaim.HasClaimed(profile, "tutorial.complete"));
            Assert.AreEqual(1200, profile.economy.coins);
            Assert.AreEqual(2, profile.economy.timeBoost);

            var second = RewardClaim.TryClaim(profile, economy, "tutorial.complete", catalog);
            Assert.IsFalse(second.Success);
            Assert.AreEqual(RewardClaimFailure.AlreadyClaimed, second.Failure);
            Assert.AreEqual(0, second.CoinsGranted);
            Assert.AreEqual(1200, economy.Coins);
            Assert.AreEqual(2, economy.GetBoosterCount(BoosterKind.TimeBoost));
        }

        [Test]
        public void UnknownRewardDoesNotTouchTheWalletOrTheStampList()
        {
            var catalog = EconomyCatalog.CreateDefault();
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var result = RewardClaim.TryClaim(profile, economy, "event.missing", catalog);

            Assert.AreEqual(RewardClaimFailure.UnknownReward, result.Failure);
            Assert.AreEqual(1000, economy.Coins);
            Assert.IsFalse(RewardClaim.HasClaimed(profile, "event.missing"));
            Assert.AreEqual(0, profile.rewards.claimedRewardIds.Length);
        }

        [Test]
        public void ShippedCatalogIncludesTheTutorialCompletionGift()
        {
            var catalog = EconomyCatalog.CreateDefault();
            Assert.AreEqual(1, catalog.oneTimeRewards.Length);
            Assert.AreEqual(200, catalog.FindOneTimeReward("tutorial.complete").coins);
        }

        [Test]
        public void FirstClearCoinsStayOnTheLevelListNotTheNamedList()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var granted = PlayerProfiles.ClaimTargetCoins(profile, economy, 1, 1200, 1000);

            Assert.Greater(granted, 0);
            Assert.IsTrue(PlayerProfiles.HasClaimedFirstClearCoins(profile, 1));
            Assert.AreEqual(0, profile.rewards.claimedRewardIds.Length);
            Assert.IsFalse(RewardClaim.HasClaimed(profile, "campaign.first_clear.1"));
        }

        private static EconomyCatalog CatalogWithTutorialGift()
        {
            var catalog = EconomyCatalog.CreateDefault();
            catalog.oneTimeRewards = new[]
            {
                new OneTimeRewardDefinition
                {
                    id = "tutorial.complete",
                    coins = 200,
                    boosters = new[]
                    {
                        new BoosterGrantDefinition
                        {
                            kind = BoosterKind.TimeBoost,
                            count = 1
                        }
                    }
                }
            };
            Assert.IsTrue(catalog.IsValid());
            return catalog;
        }
    }
}

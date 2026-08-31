using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class StoreHubTests
    {
        [TearDown]
        public void ResetActiveCatalog()
        {
            EconomyCatalog.SetActive(null);
        }

        [Test]
        public void SnapshotUsesRecommendedLayoutAndIapPricing()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var hub = StoreHub.Snapshot(profile, economy);

            CollectionAssert.AreEqual(StoreHub.Layout, hub.Sections);
            Assert.AreEqual(7, hub.Offers.Length);
            Assert.AreEqual(1000, hub.Coins);
            Assert.AreEqual(5, hub.Lives);
            Assert.IsTrue(hub.CanRestorePurchases);
            Assert.IsFalse(HasOffer(hub, StoreHub.CoinPouchId));

            var starter = Find(hub, StoreHub.StarterPackId);
            Assert.AreEqual("Starter Kit", starter.DisplayName);
            Assert.AreEqual(StoreHubSection.Featured, starter.Section);
            Assert.AreEqual(StorePriceKind.RealUsd, starter.PriceKind);
            Assert.AreEqual(499, starter.UsdCents);
            Assert.AreEqual("$4.99", starter.PriceLabel);
            Assert.AreEqual(2000, starter.CoinsGranted);
            Assert.AreEqual(5, starter.LivesGranted);
            Assert.AreEqual(3, starter.BoostersGranted.Length);
            Assert.AreEqual(2, starter.BoostersGranted[0].count);
            Assert.AreEqual(BoosterKind.AutoComplete, starter.BoostersGranted[0].kind);
            Assert.AreEqual(BoosterKind.StreakBoost, starter.BoostersGranted[1].kind);
            Assert.AreEqual(BoosterKind.PyramidShuffle, starter.BoostersGranted[2].kind);
            for (var i = 0; i < starter.BoostersGranted.Length; i++)
            {
                Assert.AreNotEqual(BoosterKind.TimeBoost, starter.BoostersGranted[i].kind);
            }
            Assert.IsTrue(starter.Featured);
            Assert.IsTrue(starter.OneTime);
            Assert.IsTrue(starter.CanBuy);
            Assert.IsFalse(starter.Owned);

            Assert.AreEqual(999, Find(hub, StoreHub.BundleSatchelId).UsdCents);
            Assert.AreEqual(5000, Find(hub, StoreHub.BundleSatchelId).CoinsGranted);
            Assert.AreEqual(5, Find(hub, StoreHub.BundleSatchelId).BoostersGranted[0].count);
            Assert.AreEqual(1999, Find(hub, StoreHub.BundleCaseId).UsdCents);
            Assert.AreEqual(20000, Find(hub, StoreHub.BundleCaseId).CoinsGranted);
            Assert.AreEqual(10, Find(hub, StoreHub.BundleCaseId).BoostersGranted[0].count);
            Assert.AreEqual(4499, Find(hub, StoreHub.BundleTrunkId).UsdCents);
            Assert.AreEqual(55000, Find(hub, StoreHub.BundleTrunkId).CoinsGranted);
            Assert.AreEqual(12, Find(hub, StoreHub.BundleTrunkId).BoostersGranted[0].count);
            Assert.AreEqual(7999, Find(hub, StoreHub.BundleStrongboxId).UsdCents);
            Assert.AreEqual(100000, Find(hub, StoreHub.BundleStrongboxId).CoinsGranted);
            Assert.AreEqual(15, Find(hub, StoreHub.BundleStrongboxId).BoostersGranted[0].count);
            Assert.IsFalse(HasOffer(hub, StoreHub.TrailKitId));
            Assert.IsFalse(HasOffer(hub, "booster.auto_complete"));
            Assert.IsFalse(HasOffer(hub, "booster.time_boost"));
            Assert.IsFalse(HasOffer(hub, "life_pack"));
            Assert.AreEqual("Shuffle", Find(hub, "booster.pyramid_shuffle").DisplayName);
            Assert.AreEqual("$1.99 / Wk", Find(hub, StoreHub.WeeklyPassId).PriceLabel);
            Assert.AreEqual("$4.99 / Wk", Find(hub, StoreHub.WeeklyClubId).PriceLabel);
            Assert.IsTrue(Find(hub, StoreHub.WeeklyPassId).Recurring);
            Assert.AreEqual("$0.99", StoreHub.FormatUsd(99));
            Assert.AreEqual("$1.99 / Wk", StoreHub.FormatPrice(StorePriceKind.RealUsd, 199, 0, StoreBillingPeriod.Weekly));
            Assert.AreEqual("2K", StoreHub.FormatCoinAmount(2000));
            Assert.AreEqual("5K", StoreHub.FormatCoinAmount(5000));
            Assert.AreEqual("20K", StoreHub.FormatCoinAmount(20000));
            Assert.AreEqual("55K", StoreHub.FormatCoinAmount(55000));
            Assert.AreEqual("100K", StoreHub.FormatCoinAmount(100000));
            Assert.AreEqual("1K", StoreHub.FormatCoinAmount(1000));
            Assert.AreEqual("3K", StoreHub.FormatCoinAmount(3000));
        }

        [Test]
        public void RealMoneyOffersDoNotGrantUntilIapFulfillment()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var blocked = StoreHub.TryBuy(profile, economy, StoreHub.BundleSatchelId);

            Assert.IsFalse(blocked.Success);
            Assert.IsTrue(blocked.RequiresIap);
            Assert.AreEqual(StorePurchaseFailure.RequiresIap, blocked.Failure);
            Assert.AreEqual(1000, economy.Coins);

            var granted = StoreHub.TryFulfillIap(profile, economy, StoreHub.BundleSatchelIapProductId);
            Assert.IsTrue(granted.Success);
            Assert.AreEqual(5000, granted.CoinsGranted);
            Assert.AreEqual(6000, economy.Coins);
            Assert.AreEqual(6000, profile.economy.coins);
        }

        [Test]
        public void FeaturedKitGrantsOnceAndThenMarksOwned()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var now = new DateTime(2026, 8, 24, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.IsTrue(economy.TrySpendLife(now));
            PlayerProfiles.CaptureEconomy(profile, economy);

            var first = StoreHub.TryFulfillIap(profile, economy, StoreHub.StarterIapProductId);
            Assert.IsTrue(first.Success);
            Assert.AreEqual(3000, economy.Coins);
            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(3, economy.GetBoosterCount(BoosterKind.AutoComplete));
            Assert.AreEqual(3, economy.GetBoosterCount(BoosterKind.StreakBoost));
            Assert.AreEqual(3, economy.GetBoosterCount(BoosterKind.PyramidShuffle));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.IsTrue(PlayerProfiles.HasClaimedReward(profile, StoreHub.StarterPackId));

            var hub = StoreHub.Snapshot(profile, economy);
            Assert.IsTrue(Find(hub, StoreHub.StarterPackId).Owned);
            Assert.IsFalse(Find(hub, StoreHub.StarterPackId).CanBuy);
            Assert.AreEqual(StorePurchaseFailure.AlreadyOwned, Find(hub, StoreHub.StarterPackId).DisabledReason);

            var second = StoreHub.TryFulfillIap(profile, economy, StoreHub.StarterIapProductId);
            Assert.IsFalse(second.Success);
            Assert.AreEqual(StorePurchaseFailure.AlreadyOwned, second.Failure);
            Assert.AreEqual(3000, economy.Coins);
        }

        [Test]
        public void SnapshotKeepsIapKitsBuyableWithoutALifePackRow()
        {
            var profile = PlayerProfiles.CreateNew();
            var config = EconomyConfig.FromCatalog(EconomyCatalog.CreateDefault());
            config.StartingCoins = 50;
            var economy = PlayerEconomy.CreateNew(config);

            var hub = StoreHub.Snapshot(profile, economy);
            Assert.IsFalse(HasOffer(hub, "life_pack"));
            Assert.IsTrue(Find(hub, StoreHub.BundleSatchelId).CanBuy);
        }

        [Test]
        public void EmptyCatalogStoreOffersFallBackToRecommendedPacks()
        {
            var catalog = EconomyCatalog.CreateDefault();
            catalog.storeOffers = Array.Empty<StoreOfferDefinition>();
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerEconomy.CreateNew(EconomyConfig.FromCatalog(catalog));

            var hub = StoreHub.Snapshot(profile, economy);
            Assert.AreEqual(StoreHub.RecommendedOffers().Length, hub.Offers.Length);
            Assert.AreEqual(7, StoreHub.IapProductIds(catalog).Length);
        }

        [Test]
        public void WeeklyPassCanFulfillAgainOnRenewal()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var first = StoreHub.TryFulfillIap(profile, economy, StoreHub.WeeklyPassIapProductId);
            Assert.IsTrue(first.Success);
            Assert.AreEqual(2000, economy.Coins);
            Assert.AreEqual(2, economy.GetBoosterCount(BoosterKind.AutoComplete));

            var second = StoreHub.TryFulfillIap(profile, economy, StoreHub.WeeklyPassIapProductId);
            Assert.IsTrue(second.Success);
            Assert.AreEqual(3000, economy.Coins);
            Assert.AreEqual(3, economy.GetBoosterCount(BoosterKind.AutoComplete));
        }

        [Test]
        public void RecommendedCatalogIsValid()
        {
            var catalog = EconomyCatalog.CreateDefault();
            Assert.IsTrue(catalog.IsValid());
            Assert.AreEqual(EconomyCatalog.CurrentVersion, catalog.version);
            Assert.AreEqual(StoreHub.RecommendedOffers().Length, catalog.storeOffers.Length);
        }

        private static StoreOfferSnapshot Find(StoreHubSnapshot hub, string id)
        {
            for (var i = 0; i < hub.Offers.Length; i++)
            {
                if (hub.Offers[i].Id == id)
                {
                    return hub.Offers[i];
                }
            }

            Assert.Fail("Missing store offer " + id);
            return default;
        }

        private static bool HasOffer(StoreHubSnapshot hub, string id)
        {
            for (var i = 0; i < hub.Offers.Length; i++)
            {
                if (hub.Offers[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

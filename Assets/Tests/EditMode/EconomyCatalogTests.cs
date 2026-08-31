using NUnit.Framework;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class EconomyCatalogTests
    {
        [TearDown]
        public void ResetActiveCatalog()
        {
            EconomyCatalog.SetActive(null);
        }

        [Test]
        public void DefaultCatalogMatchesCurrentEconomyNumbers()
        {
            var catalog = EconomyCatalog.CreateDefault();
            var config = EconomyConfig.FromCatalog(catalog);

            Assert.IsTrue(catalog.IsValid());
            Assert.AreEqual(5, config.MaxLives);
            Assert.AreEqual(20, config.LifeRegen.TotalMinutes);
            Assert.AreEqual(5, config.StartingLives);
            Assert.AreEqual(1000, config.StartingCoins);
            Assert.AreEqual(500, config.LifePackPrice);
            Assert.AreEqual(5, config.LifePackSize);
            Assert.AreEqual(200, config.PriceOf(BoosterKind.AutoComplete));
            Assert.AreEqual(200, config.PriceOf(BoosterKind.TimeBoost));
            Assert.AreEqual(30, config.TimeBoostSeconds);
            Assert.AreEqual(25, config.StreakBoostPercent);
            Assert.AreEqual(50, config.CoinsForBeatingTarget);
            Assert.AreEqual(25, config.ScoreOveragePerCoin);
            Assert.AreEqual(1, config.StartingCountOf(BoosterKind.AutoComplete));
        }

        [Test]
        public void BoostersAreOfferedOnHomeAndInRound()
        {
            var catalog = EconomyCatalog.CreateDefault();

            Assert.IsTrue(catalog.OffersBoosterOn(BoosterKind.AutoComplete, ShopSurface.Home));
            Assert.IsTrue(catalog.OffersBoosterOn(BoosterKind.TimeBoost, ShopSurface.InRound));
            Assert.IsTrue(catalog.OffersBoosterOn(BoosterKind.TimeBoost, ShopSurface.Timeout));
            Assert.IsFalse(catalog.OffersBoosterOn(BoosterKind.AutoComplete, ShopSurface.Timeout));
            Assert.IsTrue(catalog.OffersLifePackOn(ShopSurface.Home));
            Assert.IsFalse(catalog.OffersLifePackOn(ShopSurface.InRound));
        }

        [Test]
        public void JsonRoundTripKeepsPricesAndEffects()
        {
            var json = JsonUtility.ToJson(EconomyCatalog.CreateDefault(), true);
            Assert.IsTrue(EconomyCatalog.TryParse(json, out var parsed));
            Assert.AreEqual(200, parsed.PriceOf(BoosterKind.PyramidShuffle));
            Assert.AreEqual(30, parsed.EffectValueOf(BoosterKind.TimeBoost));
            Assert.AreEqual(25, parsed.EffectValueOf(BoosterKind.StreakBoost));
            Assert.AreEqual("booster.time_boost", parsed.Find(BoosterKind.TimeBoost).id);
        }

        [Test]
        public void ShippedCatalogJsonParses()
        {
            var json = Resources.Load<TextAsset>("Solivere/data/economy_catalog");
            Assert.IsNotNull(json);
            Assert.IsTrue(EconomyCatalog.TryParse(json.text, out var catalog));
            Assert.AreEqual(EconomyCatalog.CreateDefault().PriceOf(BoosterKind.TimeBoost), catalog.PriceOf(BoosterKind.TimeBoost));
            Assert.AreEqual(500, catalog.lifePack.coinPrice);
            Assert.AreEqual(1, catalog.oneTimeRewards.Length);
            Assert.AreEqual(TutorialScript.CompletionRewardId, catalog.FindOneTimeReward(TutorialScript.CompletionRewardId).id);
            Assert.AreEqual(200, catalog.FindOneTimeReward(TutorialScript.CompletionRewardId).coins);
            var recommended = StoreHub.RecommendedOffers();
            Assert.AreEqual(recommended.Length, catalog.storeOffers.Length);
            for (var i = 0; i < recommended.Length; i++)
            {
                var expected = recommended[i];
                var shipped = catalog.FindStoreOffer(expected.id);
                Assert.IsNotNull(shipped, expected.id);
                Assert.AreEqual(expected.usdCents, shipped.usdCents, expected.id);
                Assert.AreEqual(expected.coinPrice, shipped.coinPrice, expected.id);
                Assert.AreEqual(expected.billingPeriod, shipped.billingPeriod, expected.id);
                Assert.AreEqual(expected.grants.coins, shipped.grants.coins, expected.id);
                Assert.AreEqual(expected.grants.lives, shipped.grants.lives, expected.id);
            }

            Assert.AreEqual(499, catalog.FindStoreOffer(StoreHub.StarterPackId).usdCents);
            Assert.IsTrue(catalog.FindStoreOffer(StoreHub.StarterPackId).oneTime);
            Assert.IsNull(catalog.FindStoreOffer(StoreHub.CoinPouchId));
            Assert.AreEqual(20000, catalog.FindStoreOffer(StoreHub.BundleCaseId).grants.coins);
            Assert.AreEqual(12, catalog.FindStoreOffer(StoreHub.BundleTrunkId).grants.boosters[0].count);
            Assert.AreEqual(15, catalog.FindStoreOffer(StoreHub.BundleStrongboxId).grants.boosters[0].count);
            Assert.IsNull(catalog.FindStoreOffer(StoreHub.TrailKitId));
            Assert.IsNull(catalog.FindStoreOffer("booster.auto_complete"));
            Assert.AreEqual(199, catalog.FindStoreOffer(StoreHub.WeeklyPassId).usdCents);
            Assert.AreEqual(StoreBillingPeriod.Weekly, catalog.FindStoreOffer(StoreHub.WeeklyClubId).billingPeriod);
        }

        [Test]
        public void DuplicateOneTimeRewardIdsAreInvalid()
        {
            var catalog = EconomyCatalog.CreateDefault();
            catalog.oneTimeRewards = new[]
            {
                new OneTimeRewardDefinition { id = "tutorial.complete", coins = 100 },
                new OneTimeRewardDefinition { id = "tutorial.complete", coins = 50 }
            };

            Assert.IsFalse(catalog.IsValid());
        }

        [Test]
        public void NewWalletUsesCatalogStartingBoosterCounts()
        {
            var catalog = EconomyCatalog.CreateDefault();
            catalog.Find(BoosterKind.TimeBoost).startingCount = 3;
            var economy = PlayerEconomy.CreateNew(EconomyConfig.FromCatalog(catalog));

            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.AutoComplete));
            Assert.AreEqual(3, economy.GetBoosterCount(BoosterKind.TimeBoost));
        }
    }
}

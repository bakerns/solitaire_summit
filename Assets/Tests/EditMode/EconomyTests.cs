using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class EconomyTests
    {
        [Test]
        public void NewPlayerStartsWithLivesCoinsAndOneOfEachBooster()
        {
            var economy = PlayerEconomy.CreateNew();

            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(1000, economy.Coins);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.AutoComplete));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.StreakBoost));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.PyramidShuffle));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.IsFalse(economy.NextLifeUtc.HasValue);
        }

        [Test]
        public void SpendingALifeFromFullStartsTheRegenTimer()
        {
            var economy = PlayerEconomy.CreateNew();
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.AreEqual(4, economy.Lives);
            Assert.AreEqual(now.AddMinutes(20), economy.NextLifeUtc);
        }

        [Test]
        public void LivesRegenOneAtATimeWithoutResettingAnExistingTimer()
        {
            var economy = PlayerEconomy.CreateNew();
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.IsTrue(economy.TrySpendLife(now.AddMinutes(1)));
            Assert.AreEqual(3, economy.Lives);
            Assert.AreEqual(now.AddMinutes(20), economy.NextLifeUtc);

            economy.Tick(now.AddMinutes(19));
            Assert.AreEqual(3, economy.Lives);

            economy.Tick(now.AddMinutes(20));
            Assert.AreEqual(4, economy.Lives);
            Assert.AreEqual(now.AddMinutes(40), economy.NextLifeUtc);

            economy.Tick(now.AddMinutes(40));
            Assert.AreEqual(5, economy.Lives);
            Assert.IsFalse(economy.NextLifeUtc.HasValue);
        }

        [Test]
        public void CannotSpendALifeAtZero()
        {
            var config = EconomyConfig.Default();
            config.StartingLives = 1;
            var economy = PlayerEconomy.CreateNew(config);
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.IsFalse(economy.TrySpendLife(now));
            Assert.AreEqual(0, economy.Lives);
        }

        [Test]
        public void LivesHubLabelShowsTheCountUntilThePlayerIsOut()
        {
            var economy = PlayerEconomy.CreateNew();
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual("5", economy.LivesHubLabel(now));
            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.AreEqual("4", economy.LivesHubLabel(now));
        }

        [Test]
        public void LivesHubLabelShowsRegenCountdownWhenOutOfLives()
        {
            var config = EconomyConfig.Default();
            config.StartingLives = 1;
            var economy = PlayerEconomy.CreateNew(config);
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(economy.TrySpendLife(now));
            Assert.AreEqual(0, economy.Lives);
            Assert.AreEqual("20:00", economy.LivesHubLabel(now));
            Assert.AreEqual("19:59", economy.LivesHubLabel(now.AddSeconds(1)));
            Assert.AreEqual("0:01", economy.LivesHubLabel(now.AddMinutes(20).AddSeconds(-1)));

            economy.Tick(now.AddMinutes(20));
            Assert.AreEqual("1", economy.LivesHubLabel(now.AddMinutes(20)));
        }

        [Test]
        public void BuyingLivesFillsToCapAndClearsTheTimer()
        {
            var economy = PlayerEconomy.CreateNew();
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            economy.TrySpendLife(now);
            economy.TrySpendLife(now);

            Assert.IsTrue(economy.TryBuyLives());
            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(500, economy.Coins);
            Assert.IsFalse(economy.NextLifeUtc.HasValue);
        }

        [Test]
        public void CannotBuyLivesWhenAlreadyFull()
        {
            var economy = PlayerEconomy.CreateNew();
            Assert.IsFalse(economy.TryBuyLives());
            Assert.AreEqual(1000, economy.Coins);
        }

        [Test]
        public void BuyingAndConsumingBoostersMovesCoinsAndCounts()
        {
            var economy = PlayerEconomy.CreateNew();

            Assert.IsTrue(economy.TryBuyBooster(BoosterKind.TimeBoost));
            Assert.AreEqual(800, economy.Coins);
            Assert.AreEqual(2, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.IsTrue(economy.TryConsumeBooster(BoosterKind.TimeBoost));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.TimeBoost));
        }

        [Test]
        public void CannotBuyABoosterWithoutEnoughCoins()
        {
            var config = EconomyConfig.Default();
            config.StartingCoins = 50;
            var economy = PlayerEconomy.CreateNew(config);

            Assert.IsFalse(economy.TryBuyBooster(BoosterKind.AutoComplete));
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.AutoComplete));
        }

        [Test]
        public void TimeoutContinueIsOfferedWhenATimeBoostExistsOrCanBeBought()
        {
            var economy = PlayerEconomy.CreateNew();
            Assert.IsTrue(economy.CanContinueAfterTimeout());

            economy.TryConsumeBooster(BoosterKind.TimeBoost);
            Assert.IsTrue(economy.CanContinueAfterTimeout());

            var broke = PlayerEconomy.CreateNew(new EconomyConfig
            {
                StartingCoins = 0,
                StartingBoostersEach = 0
            });
            Assert.IsFalse(broke.CanContinueAfterTimeout());
        }

        [Test]
        public void CoinsForBeatingTargetScaleWithOverage()
        {
            var config = EconomyConfig.Default();
            Assert.AreEqual(0, CoinRewards.ForBeatingTarget(2500, 2500, config));
            Assert.AreEqual(0, CoinRewards.ForBeatingTarget(2400, 2500, config));
            Assert.AreEqual(50, CoinRewards.ForBeatingTarget(2524, 2500, config));
            Assert.AreEqual(51, CoinRewards.ForBeatingTarget(2525, 2500, config));
        }

        [Test]
        public void SnapshotRoundTripsWalletLivesAndBoosters()
        {
            var economy = PlayerEconomy.CreateNew();
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            economy.TrySpendLife(now);
            economy.GrantCoins(25);
            economy.TryConsumeBooster(BoosterKind.AutoComplete);

            var restored = PlayerEconomy.FromSnapshot(economy.Snapshot());
            restored.Tick(now);
            Assert.AreEqual(economy.Coins, restored.Coins);
            Assert.AreEqual(economy.Lives, restored.Lives);
            Assert.AreEqual(economy.NextLifeUtc, restored.NextLifeUtc);
            Assert.AreEqual(0, restored.GetBoosterCount(BoosterKind.AutoComplete));
            Assert.AreEqual(1, restored.GetBoosterCount(BoosterKind.TimeBoost));
        }
    }
}

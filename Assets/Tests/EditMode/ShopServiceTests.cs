using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class ShopServiceTests
    {
        [TearDown]
        public void ResetActiveCatalog()
        {
            EconomyCatalog.SetActive(null);
        }
        [Test]
        public void HomeCanBuyABoosterAndWritesTheWalletIntoTheProfile()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);

            var result = ShopService.TryBuyBooster(profile, economy, BoosterKind.TimeBoost, ShopSurface.Home);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.WalletChanged);
            Assert.AreEqual(200, result.CoinsSpent);
            Assert.AreEqual(800, economy.Coins);
            Assert.AreEqual(2, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.AreEqual(800, profile.economy.coins);
            Assert.AreEqual(2, profile.economy.timeBoost);
        }

        [Test]
        public void LifePackIsHomeOnlyAndRefusesAFullTank()
        {
            var economy = PlayerEconomy.CreateNew();

            Assert.AreEqual(
                ShopFailureReason.LivesFull,
                ShopService.WhyCannotBuyLifePack(economy, ShopSurface.Home));
            Assert.IsFalse(ShopService.TryBuyLifePack(null, economy, ShopSurface.Home).Success);
            Assert.IsFalse(ShopService.OffersLifePack(economy, ShopSurface.InRound));
            Assert.AreEqual(
                ShopFailureReason.NotOffered,
                ShopService.WhyCannotBuyLifePack(economy, ShopSurface.InRound));
        }

        [Test]
        public void LifePackFillsLivesWhenBoughtFromHome()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var now = new System.DateTime(2026, 8, 21, 12, 0, 0, System.DateTimeKind.Utc);
            economy.TrySpendLife(now);
            economy.TrySpendLife(now);
            PlayerProfiles.CaptureEconomy(profile, economy);

            var result = ShopService.TryBuy(profile, economy, "life_pack", ShopSurface.Home);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(500, result.CoinsSpent);
            Assert.AreEqual(5, economy.Lives);
            Assert.AreEqual(500, economy.Coins);
            Assert.AreEqual(5, profile.economy.lives);
            Assert.IsFalse(economy.NextLifeUtc.HasValue);
        }

        [Test]
        public void TimeoutSellsTimeBoostOnly()
        {
            var economy = PlayerEconomy.CreateNew();

            Assert.IsTrue(ShopService.OffersBooster(economy, BoosterKind.TimeBoost, ShopSurface.Timeout));
            Assert.IsFalse(ShopService.OffersBooster(economy, BoosterKind.AutoComplete, ShopSurface.Timeout));
            Assert.AreEqual(
                ShopFailureReason.NotOffered,
                ShopService.WhyCannotBuyBooster(economy, BoosterKind.AutoComplete, ShopSurface.Timeout));
            Assert.IsFalse(
                ShopService.TryBuyBooster(null, economy, BoosterKind.AutoComplete, ShopSurface.Timeout).Success);
            Assert.AreEqual(1000, economy.Coins);
        }

        [Test]
        public void CannotBuyABoosterWithoutEnoughCoins()
        {
            var config = EconomyConfig.Default();
            config.StartingCoins = 50;
            var economy = PlayerEconomy.CreateNew(config);

            var result = ShopService.TryBuy(null, economy, "booster.auto_complete", ShopSurface.Home);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(ShopFailureReason.CannotAfford, result.Failure);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.AutoComplete));
        }

        [Test]
        public void UsingOwnedInventoryDoesNotChargeCoins()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            var session = new RoundSession(RoundMode.Campaign, economy.Config.Catalog);
            var round = GameRound.CreateStandard(1);
            var before = round.RemainingSeconds;

            var result = ShopService.TryUseBooster(
                profile,
                economy,
                session,
                round,
                BoosterKind.TimeBoost);

            Assert.IsTrue(result.Success);
            Assert.IsFalse(result.Bought);
            Assert.AreEqual(0, result.CoinsSpent);
            Assert.AreEqual(30, result.SecondsAdded);
            Assert.AreEqual(1000, economy.Coins);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.AreEqual(0, profile.economy.timeBoost);
            Assert.AreEqual(before + 30, round.RemainingSeconds, 0.001);
        }

        [Test]
        public void AcquireAndUseBuysWhenTheWalletIsEmptyThenApplies()
        {
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            Assert.IsTrue(economy.TryConsumeBooster(BoosterKind.TimeBoost));
            PlayerProfiles.CaptureEconomy(profile, economy);
            var session = new RoundSession(RoundMode.Campaign, economy.Config.Catalog);
            var round = GameRound.CreateStandard(1);
            round.SetRemainingSeconds(0);

            var result = ShopService.TryAcquireAndUseBooster(
                profile,
                economy,
                session,
                round,
                BoosterKind.TimeBoost,
                ShopSurface.Timeout);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.Bought);
            Assert.AreEqual(200, result.CoinsSpent);
            Assert.AreEqual(30, result.SecondsAdded);
            Assert.AreEqual(800, economy.Coins);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.TimeBoost));
            Assert.AreEqual(800, profile.economy.coins);
            Assert.AreEqual(30, round.RemainingSeconds, 0.001);
        }

        [Test]
        public void AcquireAndUseDoesNotBuyABoosterThatCannotApply()
        {
            var economy = PlayerEconomy.CreateNew();
            var session = new RoundSession(RoundMode.Campaign, economy.Config.Catalog);
            var round = GameRound.CreateStandard(1);
            Assert.IsTrue(session.TryUse(BoosterKind.StreakBoost, economy, round).Success);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.StreakBoost));
            var coins = economy.Coins;

            var result = ShopService.TryAcquireAndUseBooster(
                null,
                economy,
                session,
                round,
                BoosterKind.StreakBoost,
                ShopSurface.Stuck);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(ShopFailureReason.CannotApply, result.Failure);
            Assert.IsFalse(result.Bought);
            Assert.AreEqual(coins, economy.Coins);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.StreakBoost));
        }

        [Test]
        public void AcquireAndUseDoesNotBuyAutoCompleteOnTimeout()
        {
            var economy = PlayerEconomy.CreateNew();
            Assert.IsTrue(economy.TryConsumeBooster(BoosterKind.AutoComplete));
            var session = new RoundSession(RoundMode.Campaign, economy.Config.Catalog);
            var round = CreateAutoCompleteRound();

            var result = ShopService.TryAcquireAndUseBooster(
                null,
                economy,
                session,
                round,
                BoosterKind.AutoComplete,
                ShopSurface.Timeout,
                1);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(ShopFailureReason.NotOffered, result.Failure);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.AutoComplete));
            Assert.AreEqual(1000, economy.Coins);
        }

        [Test]
        public void UnknownCatalogIdIsInvalid()
        {
            var economy = PlayerEconomy.CreateNew();

            Assert.AreEqual(
                ShopFailureReason.Invalid,
                ShopService.TryBuy(null, economy, "booster.missing", ShopSurface.Home).Failure);
            Assert.AreEqual(1000, economy.Coins);
        }

        [Test]
        public void UseWithoutInventoryFailsWithoutCharging()
        {
            var economy = PlayerEconomy.CreateNew();
            Assert.IsTrue(economy.TryConsumeBooster(BoosterKind.TimeBoost));
            var session = new RoundSession(RoundMode.Daily, economy.Config.Catalog);
            var round = GameRound.CreateStandard(1);

            var result = ShopService.TryUseBooster(null, economy, session, round, BoosterKind.TimeBoost);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(ShopFailureReason.NoInventory, result.Failure);
            Assert.IsFalse(result.WalletChanged);
            Assert.AreEqual(1000, economy.Coins);
        }

        private static GameRound CreateAutoCompleteRound()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 1,
                    DrawCount = 1,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[]
                {
                    new TileDef("spade", TileState.Left),
                    new TileDef("club", TileState.Left),
                    new TileDef("heart", TileState.Left),
                    new TileDef("spade", TileState.Right)
                });
            Assert.IsTrue(round.Draw().Success);
            return round;
        }
    }
}

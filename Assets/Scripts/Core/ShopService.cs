namespace SolitaireSummit.Core
{
    public enum ShopFailureReason
    {
        None = 0,
        Invalid = 1,
        NotOffered = 2,
        CannotAfford = 3,
        LivesFull = 4,
        NoInventory = 5,
        CannotApply = 6
    }

    public readonly struct ShopActionResult
    {
        public ShopActionResult(
            bool success,
            ShopFailureReason failure,
            int coinsSpent,
            int secondsAdded,
            bool bought,
            bool walletChanged)
        {
            Success = success;
            Failure = failure;
            CoinsSpent = coinsSpent;
            SecondsAdded = secondsAdded;
            Bought = bought;
            WalletChanged = walletChanged;
        }

        public bool Success { get; }
        public ShopFailureReason Failure { get; }
        public int CoinsSpent { get; }
        public int SecondsAdded { get; }
        public bool Bought { get; }
        public bool WalletChanged { get; }

        public static ShopActionResult Ok(int coinsSpent = 0, int secondsAdded = 0, bool bought = false)
        {
            return new ShopActionResult(
                true,
                ShopFailureReason.None,
                coinsSpent,
                secondsAdded,
                bought,
                true);
        }

        public static ShopActionResult Fail(
            ShopFailureReason failure,
            int coinsSpent = 0,
            bool bought = false,
            bool walletChanged = false)
        {
            return new ShopActionResult(
                false,
                failure,
                coinsSpent,
                0,
                bought,
                walletChanged);
        }
    }

    public static class ShopService
    {
        public static EconomyCatalog CatalogOf(PlayerEconomy economy)
        {
            return economy?.Config?.Catalog ?? EconomyCatalog.CreateDefault();
        }

        public static bool OffersLifePack(PlayerEconomy economy, ShopSurface surface)
        {
            return CatalogOf(economy).OffersLifePackOn(surface);
        }

        public static bool OffersBooster(PlayerEconomy economy, BoosterKind kind, ShopSurface surface)
        {
            return CatalogOf(economy).OffersBoosterOn(kind, surface);
        }

        public static ShopFailureReason WhyCannotBuyLifePack(PlayerEconomy economy, ShopSurface surface)
        {
            if (economy == null)
            {
                return ShopFailureReason.Invalid;
            }

            if (!OffersLifePack(economy, surface))
            {
                return ShopFailureReason.NotOffered;
            }

            if (economy.Lives >= economy.Config.MaxLives)
            {
                return ShopFailureReason.LivesFull;
            }

            if (economy.Coins < economy.Config.LifePackPrice)
            {
                return ShopFailureReason.CannotAfford;
            }

            return ShopFailureReason.None;
        }

        public static ShopFailureReason WhyCannotBuyBooster(
            PlayerEconomy economy,
            BoosterKind kind,
            ShopSurface surface)
        {
            if (economy == null)
            {
                return ShopFailureReason.Invalid;
            }

            if (!OffersBooster(economy, kind, surface))
            {
                return ShopFailureReason.NotOffered;
            }

            if (!economy.CanAffordBooster(kind))
            {
                return ShopFailureReason.CannotAfford;
            }

            return ShopFailureReason.None;
        }

        public static ShopActionResult TryBuyLifePack(
            PlayerProfile profile,
            PlayerEconomy economy,
            ShopSurface surface)
        {
            var blocked = WhyCannotBuyLifePack(economy, surface);
            if (blocked != ShopFailureReason.None)
            {
                return ShopActionResult.Fail(blocked);
            }

            var spent = economy.Config.LifePackPrice;
            if (!economy.TryBuyLives())
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            Capture(profile, economy);
            return ShopActionResult.Ok(spent);
        }

        public static ShopActionResult TryBuyBooster(
            PlayerProfile profile,
            PlayerEconomy economy,
            BoosterKind kind,
            ShopSurface surface)
        {
            var blocked = WhyCannotBuyBooster(economy, kind, surface);
            if (blocked != ShopFailureReason.None)
            {
                return ShopActionResult.Fail(blocked);
            }

            var spent = economy.Config.PriceOf(kind);
            if (!economy.TryBuyBooster(kind))
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            Capture(profile, economy);
            return ShopActionResult.Ok(spent);
        }

        public static ShopActionResult TryBuy(
            PlayerProfile profile,
            PlayerEconomy economy,
            string itemId,
            ShopSurface surface)
        {
            if (string.IsNullOrEmpty(itemId) || economy == null)
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            var catalog = CatalogOf(economy);
            if (catalog.lifePack != null && catalog.lifePack.id == itemId)
            {
                return TryBuyLifePack(profile, economy, surface);
            }

            var definition = catalog.FindById(itemId);
            if (definition == null)
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            return TryBuyBooster(profile, economy, definition.kind, surface);
        }

        public static ShopActionResult TryUseBooster(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundSession session,
            GameRound round,
            BoosterKind kind,
            int? autoCompleteTileId = null)
        {
            if (economy == null || session == null || round == null)
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            if (!session.CanApply(kind, round))
            {
                return ShopActionResult.Fail(ShopFailureReason.CannotApply);
            }

            if (!economy.HasBooster(kind))
            {
                return ShopActionResult.Fail(ShopFailureReason.NoInventory);
            }

            var result = session.TryUse(kind, economy, round, autoCompleteTileId);
            if (!result.Success)
            {
                Capture(profile, economy);
                return ShopActionResult.Fail(ShopFailureReason.CannotApply, walletChanged: true);
            }

            Capture(profile, economy);
            return ShopActionResult.Ok(secondsAdded: result.SecondsAdded);
        }

        public static ShopActionResult TryAcquireAndUseBooster(
            PlayerProfile profile,
            PlayerEconomy economy,
            RoundSession session,
            GameRound round,
            BoosterKind kind,
            ShopSurface surface,
            int? autoCompleteTileId = null)
        {
            if (economy == null || session == null || round == null)
            {
                return ShopActionResult.Fail(ShopFailureReason.Invalid);
            }

            if (!session.CanApply(kind, round))
            {
                return ShopActionResult.Fail(ShopFailureReason.CannotApply);
            }

            var bought = false;
            var coinsSpent = 0;
            if (!economy.HasBooster(kind))
            {
                var purchase = TryBuyBooster(profile, economy, kind, surface);
                if (!purchase.Success)
                {
                    return purchase;
                }

                bought = true;
                coinsSpent = purchase.CoinsSpent;
            }

            var used = session.TryUse(kind, economy, round, autoCompleteTileId);
            if (!used.Success)
            {
                Capture(profile, economy);
                return ShopActionResult.Fail(
                    ShopFailureReason.CannotApply,
                    coinsSpent,
                    bought,
                    walletChanged: true);
            }

            Capture(profile, economy);
            return new ShopActionResult(
                true,
                ShopFailureReason.None,
                coinsSpent,
                used.SecondsAdded,
                bought,
                true);
        }

        private static void Capture(PlayerProfile profile, PlayerEconomy economy)
        {
            if (profile == null || economy == null)
            {
                return;
            }

            PlayerProfiles.CaptureEconomy(profile, economy);
        }
    }
}

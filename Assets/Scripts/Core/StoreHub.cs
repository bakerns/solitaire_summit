using System;
using System.Globalization;

namespace SolitaireSummit.Core
{
    public enum StorePurchaseFailure
    {
        None = 0,
        Invalid = 1,
        NotFound = 2,
        CannotAfford = 3,
        LivesFull = 4,
        AlreadyOwned = 5,
        RequiresIap = 6
    }

    public readonly struct StoreOfferSnapshot
    {
        public StoreOfferSnapshot(
            string id,
            string displayName,
            string subtitle,
            StoreHubSection section,
            StorePriceKind priceKind,
            int coinPrice,
            int usdCents,
            string priceLabel,
            string iapProductId,
            bool oneTime,
            bool featured,
            StoreBillingPeriod billingPeriod,
            bool owned,
            bool canBuy,
            StorePurchaseFailure disabledReason,
            int coinsGranted,
            int livesGranted,
            BoosterGrantDefinition[] boostersGranted)
        {
            Id = id;
            DisplayName = displayName;
            Subtitle = subtitle;
            Section = section;
            PriceKind = priceKind;
            CoinPrice = coinPrice;
            UsdCents = usdCents;
            PriceLabel = priceLabel;
            IapProductId = iapProductId;
            OneTime = oneTime;
            Featured = featured;
            BillingPeriod = billingPeriod;
            Owned = owned;
            CanBuy = canBuy;
            DisabledReason = disabledReason;
            CoinsGranted = coinsGranted;
            LivesGranted = livesGranted;
            BoostersGranted = boostersGranted ?? Array.Empty<BoosterGrantDefinition>();
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Subtitle { get; }
        public StoreHubSection Section { get; }
        public StorePriceKind PriceKind { get; }
        public int CoinPrice { get; }
        public int UsdCents { get; }
        public string PriceLabel { get; }
        public string IapProductId { get; }
        public bool OneTime { get; }
        public bool Featured { get; }
        public StoreBillingPeriod BillingPeriod { get; }
        public bool Recurring => BillingPeriod == StoreBillingPeriod.Weekly;
        public bool Owned { get; }
        public bool CanBuy { get; }
        public StorePurchaseFailure DisabledReason { get; }
        public int CoinsGranted { get; }
        public int LivesGranted { get; }
        public BoosterGrantDefinition[] BoostersGranted { get; }
    }

    public readonly struct StoreHubSnapshot
    {
        public StoreHubSnapshot(
            int coins,
            int lives,
            int maxLives,
            StoreOfferSnapshot[] offers,
            bool canRestorePurchases)
        {
            Coins = coins;
            Lives = lives;
            MaxLives = maxLives;
            Offers = offers ?? Array.Empty<StoreOfferSnapshot>();
            CanRestorePurchases = canRestorePurchases;
        }

        public int Coins { get; }
        public int Lives { get; }
        public int MaxLives { get; }
        public StoreOfferSnapshot[] Offers { get; }
        public bool CanRestorePurchases { get; }
        public StoreHubSection[] Sections => StoreHub.Layout;
    }

    public readonly struct StorePurchaseResult
    {
        public StorePurchaseResult(
            bool success,
            StorePurchaseFailure failure,
            string offerId,
            int coinsSpent,
            int coinsGranted,
            bool walletChanged,
            bool requiresIap)
        {
            Success = success;
            Failure = failure;
            OfferId = offerId ?? "";
            CoinsSpent = coinsSpent;
            CoinsGranted = coinsGranted;
            WalletChanged = walletChanged;
            RequiresIap = requiresIap;
        }

        public bool Success { get; }
        public StorePurchaseFailure Failure { get; }
        public string OfferId { get; }
        public int CoinsSpent { get; }
        public int CoinsGranted { get; }
        public bool WalletChanged { get; }
        public bool RequiresIap { get; }

        public static StorePurchaseResult Ok(
            string offerId,
            int coinsSpent = 0,
            int coinsGranted = 0)
        {
            return new StorePurchaseResult(
                true,
                StorePurchaseFailure.None,
                offerId,
                coinsSpent,
                coinsGranted,
                true,
                false);
        }

        public static StorePurchaseResult Fail(
            StorePurchaseFailure failure,
            string offerId = "",
            bool requiresIap = false,
            bool walletChanged = false)
        {
            return new StorePurchaseResult(
                false,
                failure,
                offerId,
                0,
                0,
                walletChanged,
                requiresIap);
        }
    }

    public static class StoreHub
    {
        public const string StarterPackId = "store.starter_pack";
        public const string CoinPouchId = "store.coins.pouch";
        public const string CoinBagId = "store.coins.bag";
        public const string CoinChestId = "store.coins.chest";
        public const string CoinVaultId = "store.coins.vault";
        public const string CoinReserveId = "store.coins.reserve";
        public const string TrailKitId = "store.bundle.trail_kit";
        public const string BundleSatchelId = "store.bundle.satchel";
        public const string BundleCaseId = "store.bundle.case";
        public const string BundleTrunkId = "store.bundle.trunk";
        public const string BundleStrongboxId = "store.bundle.strongbox";
        public const string WeeklyPassId = "store.weekly.pass";
        public const string WeeklyClubId = "store.weekly.club";
        public const string StarterIapProductId = "com.nicholasbaker.solitairesummit.bundle.kit";
        public const string CoinPouchIapProductId = "com.nicholasbaker.solitairesummit.coins.pouch";
        public const string CoinBagIapProductId = "com.nicholasbaker.solitairesummit.coins.bag";
        public const string CoinChestIapProductId = "com.nicholasbaker.solitairesummit.coins.chest";
        public const string CoinVaultIapProductId = "com.nicholasbaker.solitairesummit.coins.vault";
        public const string CoinReserveIapProductId = "com.nicholasbaker.solitairesummit.coins.reserve";
        public const string BundleSatchelIapProductId = "com.nicholasbaker.solitairesummit.bundle.satchel";
        public const string BundleCaseIapProductId = "com.nicholasbaker.solitairesummit.bundle.case";
        public const string BundleTrunkIapProductId = "com.nicholasbaker.solitairesummit.bundle.trunk";
        public const string BundleStrongboxIapProductId = "com.nicholasbaker.solitairesummit.bundle.strongbox";
        public const string WeeklyPassIapProductId = "com.nicholasbaker.solitairesummit.weekly.pass";
        public const string WeeklyClubIapProductId = "com.nicholasbaker.solitairesummit.weekly.club";

        public static readonly StoreHubSection[] Layout =
        {
            StoreHubSection.Featured,
            StoreHubSection.Bundles,
            StoreHubSection.Weekly,
            StoreHubSection.Footer
        };

        public static readonly BoosterKind[] KitBoosterKinds =
        {
            BoosterKind.AutoComplete,
            BoosterKind.StreakBoost,
            BoosterKind.PyramidShuffle
        };

        public static StoreOfferDefinition[] RecommendedOffers()
        {
            return new[]
            {
                UsdOffer(
                    StarterPackId,
                    "Starter Kit",
                    "Coins, lives, boosters",
                    StoreHubSection.Featured,
                    499,
                    StarterIapProductId,
                    coins: 2000,
                    lives: 5,
                    boosters: KitBoosters(2),
                    oneTime: true,
                    featured: true),
                UsdOffer(
                    BundleSatchelId,
                    "Value Kit",
                    "Coins, lives, boosters",
                    StoreHubSection.Bundles,
                    999,
                    BundleSatchelIapProductId,
                    coins: 5000,
                    lives: 5,
                    boosters: KitBoosters(5)),
                UsdOffer(
                    BundleCaseId,
                    "Premium Kit",
                    "Coins, lives, boosters",
                    StoreHubSection.Bundles,
                    1999,
                    BundleCaseIapProductId,
                    coins: 20000,
                    lives: 5,
                    boosters: KitBoosters(10)),
                UsdOffer(
                    BundleTrunkId,
                    "Deluxe Kit",
                    "Coins, lives, boosters",
                    StoreHubSection.Bundles,
                    4499,
                    BundleTrunkIapProductId,
                    coins: 55000,
                    lives: 5,
                    boosters: KitBoosters(12)),
                UsdOffer(
                    BundleStrongboxId,
                    "Ultimate Kit",
                    "Coins, lives, boosters",
                    StoreHubSection.Bundles,
                    7999,
                    BundleStrongboxIapProductId,
                    coins: 100000,
                    lives: 5,
                    boosters: KitBoosters(15)),
                UsdOffer(
                    WeeklyPassId,
                    "Weekly Pass",
                    "Every week",
                    StoreHubSection.Weekly,
                    199,
                    WeeklyPassIapProductId,
                    coins: 1000,
                    lives: 5,
                    boosters: KitBoosters(1),
                    billingPeriod: StoreBillingPeriod.Weekly),
                UsdOffer(
                    WeeklyClubId,
                    "Weekly Club",
                    "Every week",
                    StoreHubSection.Weekly,
                    499,
                    WeeklyClubIapProductId,
                    coins: 3000,
                    lives: 5,
                    boosters: KitBoosters(3),
                    billingPeriod: StoreBillingPeriod.Weekly)
            };
        }

        public static StoreHubSnapshot Snapshot(PlayerProfile profile, PlayerEconomy economy)
        {
            economy ??= PlayerEconomy.CreateNew();
            var catalog = CatalogOf(economy);
            var definitions = OffersOf(catalog);
            var offers = new StoreOfferSnapshot[definitions.Length];
            var hasIap = false;
            for (var i = 0; i < definitions.Length; i++)
            {
                offers[i] = ToSnapshot(profile, economy, catalog, definitions[i]);
                hasIap = hasIap || definitions[i].priceKind == StorePriceKind.RealUsd;
            }

            return new StoreHubSnapshot(
                economy.Coins,
                economy.Lives,
                economy.Config.MaxLives,
                offers,
                hasIap);
        }

        public static StorePurchaseResult TryBuy(
            PlayerProfile profile,
            PlayerEconomy economy,
            string offerId)
        {
            if (economy == null || string.IsNullOrEmpty(offerId))
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.Invalid, offerId);
            }

            var offer = FindOffer(economy, offerId);
            if (offer == null)
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.NotFound, offerId);
            }

            if (offer.priceKind == StorePriceKind.RealUsd)
            {
                if (IsOwned(profile, offer))
                {
                    return StorePurchaseResult.Fail(StorePurchaseFailure.AlreadyOwned, offerId);
                }

                return StorePurchaseResult.Fail(
                    StorePurchaseFailure.RequiresIap,
                    offerId,
                    requiresIap: true);
            }

            return TryBuyCoinOffer(profile, economy, offer);
        }

        public static StorePurchaseResult TryFulfillIap(
            PlayerProfile profile,
            PlayerEconomy economy,
            string iapProductId)
        {
            if (economy == null || string.IsNullOrEmpty(iapProductId))
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.Invalid);
            }

            var offer = FindOfferByIap(economy, iapProductId);
            if (offer == null)
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.NotFound, iapProductId);
            }

            if (IsOwned(profile, offer))
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.AlreadyOwned, offer.id);
            }

            ApplyGrants(economy, offer.grants);
            if (offer.oneTime)
            {
                PlayerProfiles.TryMarkClaimedReward(profile, offer.id);
            }

            PlayerProfiles.CaptureEconomy(profile, economy);
            return StorePurchaseResult.Ok(offer.id, coinsGranted: Math.Max(0, offer.grants?.coins ?? 0));
        }

        public static string[] IapProductIds(EconomyCatalog catalog = null)
        {
            var offers = OffersOf(catalog);
            var count = 0;
            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i] != null &&
                    offers[i].priceKind == StorePriceKind.RealUsd &&
                    !string.IsNullOrEmpty(offers[i].iapProductId))
                {
                    count++;
                }
            }

            var ids = new string[count];
            var next = 0;
            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i] != null &&
                    offers[i].priceKind == StorePriceKind.RealUsd &&
                    !string.IsNullOrEmpty(offers[i].iapProductId))
                {
                    ids[next++] = offers[i].iapProductId;
                }
            }

            return ids;
        }

        public static string FormatUsd(int cents)
        {
            return string.Format(CultureInfo.InvariantCulture, "${0:0.00}", cents / 100.0);
        }

        public static string FormatCoinAmount(int coins)
        {
            if (coins <= 0)
            {
                return "";
            }

            if (coins % 1000 == 0)
            {
                return (coins / 1000).ToString(CultureInfo.InvariantCulture) + "K";
            }

            if (coins >= 1000)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.#}K", coins / 1000.0);
            }

            return coins.ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatPrice(StorePriceKind priceKind, int usdCents, int coinPrice, StoreBillingPeriod billingPeriod)
        {
            if (priceKind == StorePriceKind.RealUsd)
            {
                var usd = FormatUsd(usdCents);
                return billingPeriod == StoreBillingPeriod.Weekly ? usd + " / Wk" : usd;
            }

            return coinPrice.ToString(CultureInfo.InvariantCulture);
        }

        public static StoreOfferDefinition[] OffersOf(EconomyCatalog catalog)
        {
            catalog ??= EconomyCatalog.CreateDefault();
            if (catalog.storeOffers != null && catalog.storeOffers.Length > 0)
            {
                return catalog.storeOffers;
            }

            return RecommendedOffers();
        }

        private static StorePurchaseResult TryBuyCoinOffer(
            PlayerProfile profile,
            PlayerEconomy economy,
            StoreOfferDefinition offer)
        {
            var catalog = CatalogOf(economy);
            if (catalog.lifePack != null && offer.id == catalog.lifePack.id)
            {
                return MapShopResult(
                    ShopService.TryBuyLifePack(profile, economy, ShopSurface.Home),
                    offer.id);
            }

            if (TrySingleBoosterKind(offer, out var kind) && catalog.Find(kind) != null)
            {
                return MapShopResult(
                    ShopService.TryBuyBooster(profile, economy, kind, ShopSurface.Home),
                    offer.id);
            }

            if (economy.Coins < offer.coinPrice)
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.CannotAfford, offer.id);
            }

            if (!economy.TrySpendCoins(offer.coinPrice))
            {
                return StorePurchaseResult.Fail(StorePurchaseFailure.CannotAfford, offer.id);
            }

            ApplyGrants(economy, offer.grants);
            PlayerProfiles.CaptureEconomy(profile, economy);
            return StorePurchaseResult.Ok(offer.id, offer.coinPrice, offer.grants?.coins ?? 0);
        }

        private static StorePurchaseResult MapShopResult(ShopActionResult result, string offerId)
        {
            if (result.Success)
            {
                return StorePurchaseResult.Ok(offerId, result.CoinsSpent);
            }

            var failure = result.Failure switch
            {
                ShopFailureReason.CannotAfford => StorePurchaseFailure.CannotAfford,
                ShopFailureReason.LivesFull => StorePurchaseFailure.LivesFull,
                ShopFailureReason.NotOffered => StorePurchaseFailure.NotFound,
                _ => StorePurchaseFailure.Invalid
            };
            return StorePurchaseResult.Fail(failure, offerId, walletChanged: result.WalletChanged);
        }

        private static StoreOfferSnapshot ToSnapshot(
            PlayerProfile profile,
            PlayerEconomy economy,
            EconomyCatalog catalog,
            StoreOfferDefinition offer)
        {
            offer ??= new StoreOfferDefinition();
            var grants = offer.grants ?? new StoreGrantDefinition();
            var owned = IsOwned(profile, offer);
            var reason = StorePurchaseFailure.None;
            if (owned)
            {
                reason = StorePurchaseFailure.AlreadyOwned;
            }
            else if (offer.priceKind == StorePriceKind.Coins)
            {
                if (catalog.lifePack != null &&
                    offer.id == catalog.lifePack.id &&
                    economy.Lives >= economy.Config.MaxLives)
                {
                    reason = StorePurchaseFailure.LivesFull;
                }
                else if (economy.Coins < offer.coinPrice)
                {
                    reason = StorePurchaseFailure.CannotAfford;
                }
            }

            var canBuy = reason == StorePurchaseFailure.None;
            return new StoreOfferSnapshot(
                offer.id ?? "",
                offer.displayName ?? "",
                offer.subtitle ?? "",
                offer.section,
                offer.priceKind,
                offer.coinPrice,
                offer.usdCents,
                FormatPrice(offer.priceKind, offer.usdCents, offer.coinPrice, offer.billingPeriod),
                offer.iapProductId ?? "",
                offer.oneTime,
                offer.featured,
                offer.billingPeriod,
                owned,
                canBuy,
                reason,
                Math.Max(0, grants.coins),
                Math.Max(0, grants.lives),
                grants.boosters ?? Array.Empty<BoosterGrantDefinition>());
        }

        private static bool IsOwned(PlayerProfile profile, StoreOfferDefinition offer)
        {
            return offer != null &&
                offer.oneTime &&
                PlayerProfiles.HasClaimedReward(profile, offer.id);
        }

        private static void ApplyGrants(PlayerEconomy economy, StoreGrantDefinition grants)
        {
            if (economy == null || grants == null)
            {
                return;
            }

            economy.GrantCoins(grants.coins);
            economy.GrantLives(grants.lives);
            if (grants.boosters == null)
            {
                return;
            }

            for (var i = 0; i < grants.boosters.Length; i++)
            {
                var grant = grants.boosters[i];
                if (grant == null)
                {
                    continue;
                }

                economy.GrantBooster(grant.kind, grant.count);
            }
        }

        private static StoreOfferDefinition FindOffer(PlayerEconomy economy, string offerId)
        {
            var catalog = CatalogOf(economy);
            return catalog.FindStoreOffer(offerId) ?? FindById(OffersOf(catalog), offerId);
        }

        private static StoreOfferDefinition FindOfferByIap(PlayerEconomy economy, string iapProductId)
        {
            var catalog = CatalogOf(economy);
            return catalog.FindStoreOfferByIapProductId(iapProductId) ??
                FindByIap(OffersOf(catalog), iapProductId);
        }

        private static StoreOfferDefinition FindById(StoreOfferDefinition[] offers, string id)
        {
            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i] != null && offers[i].id == id)
                {
                    return offers[i];
                }
            }

            return null;
        }

        private static StoreOfferDefinition FindByIap(StoreOfferDefinition[] offers, string iapProductId)
        {
            for (var i = 0; i < offers.Length; i++)
            {
                if (offers[i] != null && offers[i].iapProductId == iapProductId)
                {
                    return offers[i];
                }
            }

            return null;
        }

        private static EconomyCatalog CatalogOf(PlayerEconomy economy)
        {
            return economy?.Config?.Catalog ?? EconomyCatalog.CreateDefault();
        }

        private static bool TrySingleBoosterKind(StoreOfferDefinition offer, out BoosterKind kind)
        {
            kind = BoosterKind.AutoComplete;
            var grants = offer?.grants;
            if (grants == null ||
                grants.coins > 0 ||
                grants.lives > 0 ||
                grants.boosters == null ||
                grants.boosters.Length != 1 ||
                grants.boosters[0] == null ||
                grants.boosters[0].count <= 0)
            {
                return false;
            }

            kind = grants.boosters[0].kind;
            return true;
        }

        private static StoreOfferDefinition UsdOffer(
            string id,
            string displayName,
            string subtitle,
            StoreHubSection section,
            int usdCents,
            string iapProductId,
            int coins = 0,
            int lives = 0,
            BoosterGrantDefinition[] boosters = null,
            bool oneTime = false,
            bool featured = false,
            StoreBillingPeriod billingPeriod = StoreBillingPeriod.Once)
        {
            return new StoreOfferDefinition
            {
                id = id,
                displayName = displayName,
                subtitle = subtitle,
                section = section,
                priceKind = StorePriceKind.RealUsd,
                usdCents = usdCents,
                iapProductId = iapProductId,
                oneTime = oneTime,
                featured = featured,
                billingPeriod = billingPeriod,
                grants = new StoreGrantDefinition
                {
                    coins = coins,
                    lives = lives,
                    boosters = boosters ?? Array.Empty<BoosterGrantDefinition>()
                }
            };
        }

        private static StoreOfferDefinition CoinOffer(
            string id,
            string displayName,
            string subtitle,
            StoreHubSection section,
            int coinPrice,
            BoosterGrantDefinition[] boosters = null,
            int lives = 0)
        {
            return new StoreOfferDefinition
            {
                id = id,
                displayName = displayName,
                subtitle = subtitle,
                section = section,
                priceKind = StorePriceKind.Coins,
                coinPrice = coinPrice,
                grants = new StoreGrantDefinition
                {
                    lives = lives,
                    boosters = boosters ?? Array.Empty<BoosterGrantDefinition>()
                }
            };
        }

        private static BoosterGrantDefinition[] KitBoosters(int count)
        {
            var kinds = KitBoosterKinds;
            var grants = new BoosterGrantDefinition[kinds.Length];
            for (var i = 0; i < kinds.Length; i++)
            {
                grants[i] = new BoosterGrantDefinition { kind = kinds[i], count = count };
            }

            return grants;
        }

    }
}

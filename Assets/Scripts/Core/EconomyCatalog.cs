using System;
using UnityEngine;

namespace SolitaireSummit.Core
{
    public enum ShopSurface
    {
        Home,
        InRound,
        Timeout,
        Stuck
    }

    [Serializable]
    public sealed class BoosterDefinition
    {
        public string id = "";
        public BoosterKind kind;
        public string displayName = "";
        public int coinPrice = 200;
        public int startingCount = 1;
        public int effectValue;
        public bool canBuyOnHome = true;
        public bool canBuyInRound = true;
        public bool canBuyOnTimeout;
        public bool canBuyWhenStuck = true;

        public bool OffersOn(ShopSurface surface)
        {
            return surface switch
            {
                ShopSurface.Home => canBuyOnHome,
                ShopSurface.InRound => canBuyInRound,
                ShopSurface.Timeout => canBuyOnTimeout,
                ShopSurface.Stuck => canBuyWhenStuck,
                _ => false
            };
        }
    }

    [Serializable]
    public sealed class LifePackDefinition
    {
        public string id = "life_pack";
        public int size = 5;
        public int coinPrice = 500;
        public bool canBuyOnHome = true;
        public bool canBuyInRound;

        public bool OffersOn(ShopSurface surface)
        {
            return surface switch
            {
                ShopSurface.Home => canBuyOnHome,
                ShopSurface.InRound => canBuyInRound,
                _ => false
            };
        }
    }

    [Serializable]
    public sealed class CoinRewardDefinition
    {
        public int coinsForBeatingTarget = 50;
        public int scoreOveragePerCoin = 25;
    }

    [Serializable]
    public sealed class BoosterGrantDefinition
    {
        public BoosterKind kind;
        public int count = 1;
    }

    [Serializable]
    public sealed class OneTimeRewardDefinition
    {
        public string id = "";
        public int coins;
        public BoosterGrantDefinition[] boosters = Array.Empty<BoosterGrantDefinition>();
    }

    public enum StorePriceKind
    {
        Coins = 0,
        RealUsd = 1
    }

    public enum StoreBillingPeriod
    {
        Once = 0,
        Weekly = 1
    }

    public enum StoreHubSection
    {
        Featured = 0,
        CoinPacks = 1,
        Boosters = 2,
        Lives = 3,
        Footer = 4,
        Bundles = 5,
        Weekly = 6
    }

    [Serializable]
    public sealed class StoreGrantDefinition
    {
        public int coins;
        public int lives;
        public BoosterGrantDefinition[] boosters = Array.Empty<BoosterGrantDefinition>();
    }

    [Serializable]
    public sealed class StoreOfferDefinition
    {
        public string id = "";
        public string displayName = "";
        public string subtitle = "";
        public StoreHubSection section;
        public StorePriceKind priceKind;
        public int coinPrice;
        public int usdCents;
        public string iapProductId = "";
        public bool oneTime;
        public bool featured;
        public StoreBillingPeriod billingPeriod;
        public StoreGrantDefinition grants = new StoreGrantDefinition();
    }

    [Serializable]
    public sealed class EconomyCatalog
    {
        public const int CurrentVersion = 6;

        private static EconomyCatalog _active;

        public int version = CurrentVersion;
        public int maxLives = 5;
        public int lifeRegenMinutes = 20;
        public int startingLives = 5;
        public int startingCoins = 1000;
        public LifePackDefinition lifePack = new LifePackDefinition();
        public CoinRewardDefinition targetCoins = new CoinRewardDefinition();
        public BoosterDefinition[] boosters = Array.Empty<BoosterDefinition>();
        public OneTimeRewardDefinition[] oneTimeRewards = Array.Empty<OneTimeRewardDefinition>();
        public StoreOfferDefinition[] storeOffers = Array.Empty<StoreOfferDefinition>();

        public static EconomyCatalog Active()
        {
            return _active ?? CreateDefault();
        }

        public static void SetActive(EconomyCatalog catalog)
        {
            _active = catalog != null && catalog.IsValid() ? catalog : null;
        }

        public static EconomyCatalog CreateDefault()
        {
            return new EconomyCatalog
            {
                version = CurrentVersion,
                maxLives = 5,
                lifeRegenMinutes = 20,
                startingLives = 5,
                startingCoins = 1000,
                lifePack = new LifePackDefinition
                {
                    id = "life_pack",
                    size = 5,
                    coinPrice = 500,
                    canBuyOnHome = true,
                    canBuyInRound = false
                },
                targetCoins = new CoinRewardDefinition
                {
                    coinsForBeatingTarget = 50,
                    scoreOveragePerCoin = 25
                },
                oneTimeRewards = new[]
                {
                    new OneTimeRewardDefinition
                    {
                        id = TutorialScript.CompletionRewardId,
                        coins = 200
                    }
                },
                boosters = new[]
                {
                    new BoosterDefinition
                    {
                        id = "booster.auto_complete",
                        kind = BoosterKind.AutoComplete,
                        displayName = "Auto Complete",
                        coinPrice = 200,
                        startingCount = 1,
                        effectValue = 1,
                        canBuyOnHome = true,
                        canBuyInRound = true,
                        canBuyOnTimeout = false,
                        canBuyWhenStuck = true
                    },
                    new BoosterDefinition
                    {
                        id = "booster.streak_boost",
                        kind = BoosterKind.StreakBoost,
                        displayName = "Streak Boost",
                        coinPrice = 200,
                        startingCount = 1,
                        effectValue = 25,
                        canBuyOnHome = true,
                        canBuyInRound = true,
                        canBuyOnTimeout = false,
                        canBuyWhenStuck = true
                    },
                    new BoosterDefinition
                    {
                        id = "booster.pyramid_shuffle",
                        kind = BoosterKind.PyramidShuffle,
                        displayName = "Shuffle",
                        coinPrice = 200,
                        startingCount = 1,
                        effectValue = 1,
                        canBuyOnHome = true,
                        canBuyInRound = true,
                        canBuyOnTimeout = false,
                        canBuyWhenStuck = true
                    },
                    new BoosterDefinition
                    {
                        id = "booster.time_boost",
                        kind = BoosterKind.TimeBoost,
                        displayName = "Time Boost",
                        coinPrice = 200,
                        startingCount = 1,
                        effectValue = 30,
                        canBuyOnHome = true,
                        canBuyInRound = true,
                        canBuyOnTimeout = true,
                        canBuyWhenStuck = true
                    }
                },
                storeOffers = StoreHub.RecommendedOffers()
            };
        }

        public static bool TryParse(string json, out EconomyCatalog catalog)
        {
            catalog = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var parsed = JsonUtility.FromJson<EconomyCatalog>(json);
            if (parsed == null || !parsed.IsValid())
            {
                return false;
            }

            parsed.oneTimeRewards ??= Array.Empty<OneTimeRewardDefinition>();
            parsed.storeOffers ??= Array.Empty<StoreOfferDefinition>();
            catalog = parsed;
            return true;
        }

        public BoosterDefinition Find(BoosterKind kind)
        {
            if (boosters == null)
            {
                return null;
            }

            for (var i = 0; i < boosters.Length; i++)
            {
                if (boosters[i] != null && boosters[i].kind == kind)
                {
                    return boosters[i];
                }
            }

            return null;
        }

        public BoosterDefinition FindById(string id)
        {
            if (string.IsNullOrEmpty(id) || boosters == null)
            {
                return null;
            }

            for (var i = 0; i < boosters.Length; i++)
            {
                if (boosters[i] != null && boosters[i].id == id)
                {
                    return boosters[i];
                }
            }

            return null;
        }

        public OneTimeRewardDefinition FindOneTimeReward(string id)
        {
            if (string.IsNullOrEmpty(id) || oneTimeRewards == null)
            {
                return null;
            }

            for (var i = 0; i < oneTimeRewards.Length; i++)
            {
                if (oneTimeRewards[i] != null && oneTimeRewards[i].id == id)
                {
                    return oneTimeRewards[i];
                }
            }

            return null;
        }

        public StoreOfferDefinition FindStoreOffer(string id)
        {
            if (string.IsNullOrEmpty(id) || storeOffers == null)
            {
                return null;
            }

            for (var i = 0; i < storeOffers.Length; i++)
            {
                if (storeOffers[i] != null && storeOffers[i].id == id)
                {
                    return storeOffers[i];
                }
            }

            return null;
        }

        public StoreOfferDefinition FindStoreOfferByIapProductId(string iapProductId)
        {
            if (string.IsNullOrEmpty(iapProductId) || storeOffers == null)
            {
                return null;
            }

            for (var i = 0; i < storeOffers.Length; i++)
            {
                var offer = storeOffers[i];
                if (offer != null && offer.iapProductId == iapProductId)
                {
                    return offer;
                }
            }

            return null;
        }

        public int PriceOf(BoosterKind kind)
        {
            var definition = Find(kind);
            return definition == null ? 0 : Math.Max(0, definition.coinPrice);
        }

        public int StartingCountOf(BoosterKind kind)
        {
            var definition = Find(kind);
            return definition == null ? 0 : Math.Max(0, definition.startingCount);
        }

        public int EffectValueOf(BoosterKind kind)
        {
            var definition = Find(kind);
            return definition == null ? 0 : definition.effectValue;
        }

        public bool OffersBoosterOn(BoosterKind kind, ShopSurface surface)
        {
            var definition = Find(kind);
            return definition != null && definition.OffersOn(surface);
        }

        public bool OffersLifePackOn(ShopSurface surface)
        {
            return lifePack != null && lifePack.OffersOn(surface);
        }

        public bool IsValid()
        {
            if (version < 1 || maxLives <= 0 || lifeRegenMinutes <= 0 || startingLives < 0 || startingCoins < 0)
            {
                return false;
            }

            if (lifePack == null || lifePack.size <= 0 || lifePack.coinPrice < 0)
            {
                return false;
            }

            if (targetCoins == null || targetCoins.coinsForBeatingTarget < 0 || targetCoins.scoreOveragePerCoin <= 0)
            {
                return false;
            }

            if (boosters == null || boosters.Length != PlayerEconomy.AllBoosters.Length)
            {
                return false;
            }

            for (var i = 0; i < PlayerEconomy.AllBoosters.Length; i++)
            {
                var kind = PlayerEconomy.AllBoosters[i];
                var definition = Find(kind);
                if (definition == null ||
                    string.IsNullOrEmpty(definition.id) ||
                    definition.coinPrice < 0 ||
                    definition.startingCount < 0)
                {
                    return false;
                }
            }

            if (oneTimeRewards != null)
            {
                for (var i = 0; i < oneTimeRewards.Length; i++)
                {
                    var reward = oneTimeRewards[i];
                    if (reward == null || string.IsNullOrEmpty(reward.id) || reward.coins < 0)
                    {
                        return false;
                    }

                    if (reward.boosters != null)
                    {
                        for (var g = 0; g < reward.boosters.Length; g++)
                        {
                            if (reward.boosters[g] != null && reward.boosters[g].count < 0)
                            {
                                return false;
                            }
                        }
                    }

                    for (var j = 0; j < i; j++)
                    {
                        if (oneTimeRewards[j] != null && oneTimeRewards[j].id == reward.id)
                        {
                            return false;
                        }
                    }
                }
            }

            return StoreOffersAreValid();
        }

        private bool StoreOffersAreValid()
        {
            if (storeOffers == null || storeOffers.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < storeOffers.Length; i++)
            {
                var offer = storeOffers[i];
                if (offer == null || string.IsNullOrEmpty(offer.id) || string.IsNullOrEmpty(offer.displayName))
                {
                    return false;
                }

                if (offer.coinPrice < 0 || offer.usdCents < 0)
                {
                    return false;
                }

                if (offer.priceKind == StorePriceKind.Coins && offer.coinPrice <= 0)
                {
                    return false;
                }

                if (offer.priceKind == StorePriceKind.RealUsd &&
                    (offer.usdCents <= 0 || string.IsNullOrEmpty(offer.iapProductId)))
                {
                    return false;
                }

                if (offer.billingPeriod == StoreBillingPeriod.Weekly &&
                    offer.priceKind != StorePriceKind.RealUsd)
                {
                    return false;
                }

                if (!HasGrant(offer.grants))
                {
                    return false;
                }

                for (var j = 0; j < i; j++)
                {
                    if (storeOffers[j] != null && storeOffers[j].id == offer.id)
                    {
                        return false;
                    }

                    if (offer.priceKind == StorePriceKind.RealUsd &&
                        storeOffers[j] != null &&
                        storeOffers[j].iapProductId == offer.iapProductId)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool HasGrant(StoreGrantDefinition grants)
        {
            if (grants == null)
            {
                return false;
            }

            if (grants.coins > 0 || grants.lives > 0)
            {
                return true;
            }

            if (grants.boosters == null)
            {
                return false;
            }

            for (var i = 0; i < grants.boosters.Length; i++)
            {
                if (grants.boosters[i] != null && grants.boosters[i].count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

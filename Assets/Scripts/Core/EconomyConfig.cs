using System;

namespace SolitaireSummit.Core
{
    public sealed class EconomyConfig
    {
        public EconomyCatalog Catalog { get; set; }
        public int MaxLives { get; set; } = 5;
        public TimeSpan LifeRegen { get; set; } = TimeSpan.FromMinutes(20);
        public int StartingLives { get; set; } = 5;
        public int StartingCoins { get; set; } = 1000;
        public int StartingBoostersEach { get; set; } = 1;
        public int LifePackSize { get; set; } = 5;
        public int LifePackPrice { get; set; } = 500;
        public int AutoCompletePrice { get; set; } = 200;
        public int StreakBoostPrice { get; set; } = 200;
        public int PyramidShufflePrice { get; set; } = 200;
        public int TimeBoostPrice { get; set; } = 200;
        public int TimeBoostSeconds { get; set; } = 30;
        public int StreakBoostPercent { get; set; } = 25;
        public int CoinsForBeatingTarget { get; set; } = 50;
        public int ScoreOveragePerCoin { get; set; } = 25;

        public static EconomyConfig Default()
        {
            return FromCatalog(EconomyCatalog.Active());
        }

        public static EconomyConfig FromCatalog(EconomyCatalog catalog)
        {
            catalog ??= EconomyCatalog.CreateDefault();
            var time = catalog.Find(BoosterKind.TimeBoost);
            var streak = catalog.Find(BoosterKind.StreakBoost);
            return new EconomyConfig
            {
                Catalog = catalog,
                MaxLives = catalog.maxLives,
                LifeRegen = TimeSpan.FromMinutes(Math.Max(1, catalog.lifeRegenMinutes)),
                StartingLives = catalog.startingLives,
                StartingCoins = catalog.startingCoins,
                StartingBoostersEach = catalog.StartingCountOf(BoosterKind.AutoComplete),
                LifePackSize = catalog.lifePack.size,
                LifePackPrice = catalog.lifePack.coinPrice,
                AutoCompletePrice = catalog.PriceOf(BoosterKind.AutoComplete),
                StreakBoostPrice = catalog.PriceOf(BoosterKind.StreakBoost),
                PyramidShufflePrice = catalog.PriceOf(BoosterKind.PyramidShuffle),
                TimeBoostPrice = catalog.PriceOf(BoosterKind.TimeBoost),
                TimeBoostSeconds = time == null ? 30 : Math.Max(1, time.effectValue),
                StreakBoostPercent = streak == null ? 25 : Math.Max(0, streak.effectValue),
                CoinsForBeatingTarget = catalog.targetCoins.coinsForBeatingTarget,
                ScoreOveragePerCoin = Math.Max(1, catalog.targetCoins.scoreOveragePerCoin)
            };
        }

        public int PriceOf(BoosterKind kind)
        {
            return kind switch
            {
                BoosterKind.AutoComplete => AutoCompletePrice,
                BoosterKind.StreakBoost => StreakBoostPrice,
                BoosterKind.PyramidShuffle => PyramidShufflePrice,
                BoosterKind.TimeBoost => TimeBoostPrice,
                _ => AutoCompletePrice
            };
        }

        public int StartingCountOf(BoosterKind kind)
        {
            if (Catalog != null)
            {
                var definition = Catalog.Find(kind);
                if (definition != null)
                {
                    return Math.Max(0, definition.startingCount);
                }
            }

            return Math.Max(0, StartingBoostersEach);
        }
    }
}

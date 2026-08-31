using System;

namespace SolitaireSummit.Core
{
    public readonly struct PlayerEconomySnapshot
    {
        public PlayerEconomySnapshot(
            int coins,
            int lives,
            long nextLifeUtcTicks,
            int autoComplete,
            int streakBoost,
            int pyramidShuffle,
            int timeBoost)
        {
            Coins = coins;
            Lives = lives;
            NextLifeUtcTicks = nextLifeUtcTicks;
            AutoComplete = autoComplete;
            StreakBoost = streakBoost;
            PyramidShuffle = pyramidShuffle;
            TimeBoost = timeBoost;
        }

        public int Coins { get; }
        public int Lives { get; }
        public long NextLifeUtcTicks { get; }
        public int AutoComplete { get; }
        public int StreakBoost { get; }
        public int PyramidShuffle { get; }
        public int TimeBoost { get; }

        public int BoosterCount(BoosterKind kind)
        {
            return kind switch
            {
                BoosterKind.AutoComplete => AutoComplete,
                BoosterKind.StreakBoost => StreakBoost,
                BoosterKind.PyramidShuffle => PyramidShuffle,
                BoosterKind.TimeBoost => TimeBoost,
                _ => 0
            };
        }
    }

    public sealed class PlayerEconomy
    {
        public static readonly BoosterKind[] AllBoosters =
        {
            BoosterKind.AutoComplete,
            BoosterKind.StreakBoost,
            BoosterKind.PyramidShuffle,
            BoosterKind.TimeBoost
        };

        private readonly int[] _boosters = new int[4];

        public PlayerEconomy(EconomyConfig config)
        {
            Config = config ?? EconomyConfig.Default();
        }

        public EconomyConfig Config { get; }
        public int Coins { get; private set; }
        public int Lives { get; private set; }
        public DateTime? NextLifeUtc { get; private set; }

        public static PlayerEconomy CreateNew(EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            var economy = new PlayerEconomy(config)
            {
                Coins = Math.Max(0, config.StartingCoins),
                Lives = Math.Max(0, Math.Min(config.MaxLives, config.StartingLives))
            };
            for (var i = 0; i < AllBoosters.Length; i++)
            {
                economy._boosters[i] = Math.Max(0, config.StartingCountOf(AllBoosters[i]));
            }

            return economy;
        }

        public static PlayerEconomy FromSnapshot(PlayerEconomySnapshot snapshot, EconomyConfig config = null)
        {
            var economy = new PlayerEconomy(config)
            {
                Coins = Math.Max(0, snapshot.Coins),
                Lives = Math.Max(0, snapshot.Lives),
                NextLifeUtc = snapshot.NextLifeUtcTicks > 0
                    ? new DateTime(snapshot.NextLifeUtcTicks, DateTimeKind.Utc)
                    : (DateTime?)null
            };
            economy._boosters[(int)BoosterKind.AutoComplete] = Math.Max(0, snapshot.AutoComplete);
            economy._boosters[(int)BoosterKind.StreakBoost] = Math.Max(0, snapshot.StreakBoost);
            economy._boosters[(int)BoosterKind.PyramidShuffle] = Math.Max(0, snapshot.PyramidShuffle);
            economy._boosters[(int)BoosterKind.TimeBoost] = Math.Max(0, snapshot.TimeBoost);
            return economy;
        }

        public PlayerEconomySnapshot Snapshot()
        {
            return new PlayerEconomySnapshot(
                Coins,
                Lives,
                NextLifeUtc.HasValue ? NextLifeUtc.Value.Ticks : 0L,
                _boosters[(int)BoosterKind.AutoComplete],
                _boosters[(int)BoosterKind.StreakBoost],
                _boosters[(int)BoosterKind.PyramidShuffle],
                _boosters[(int)BoosterKind.TimeBoost]);
        }

        public int GetBoosterCount(BoosterKind kind)
        {
            return _boosters[Index(kind)];
        }

        public bool HasBooster(BoosterKind kind)
        {
            return GetBoosterCount(kind) > 0;
        }

        public bool CanAffordBooster(BoosterKind kind)
        {
            return Coins >= Config.PriceOf(kind);
        }

        public bool CanBuyBoosterOn(BoosterKind kind, ShopSurface surface)
        {
            if (!CanAffordBooster(kind))
            {
                return false;
            }

            return Config.Catalog == null || Config.Catalog.OffersBoosterOn(kind, surface);
        }

        public bool CanBuyLives()
        {
            return Lives < Config.MaxLives && Coins >= Config.LifePackPrice;
        }

        public bool CanContinueAfterTimeout()
        {
            return HasBooster(BoosterKind.TimeBoost) || CanBuyBoosterOn(BoosterKind.TimeBoost, ShopSurface.Timeout);
        }

        public bool CanAssistWhenStuck()
        {
            for (var i = 0; i < AllBoosters.Length; i++)
            {
                var kind = AllBoosters[i];
                if (HasBooster(kind) || CanBuyBoosterOn(kind, ShopSurface.Stuck))
                {
                    return true;
                }
            }

            return false;
        }

        public void Tick(DateTime utcNow)
        {
            utcNow = AsUtc(utcNow);
            if (Lives >= Config.MaxLives)
            {
                NextLifeUtc = null;
                return;
            }

            if (!NextLifeUtc.HasValue)
            {
                return;
            }

            while (Lives < Config.MaxLives && utcNow >= NextLifeUtc.Value)
            {
                Lives++;
                if (Lives >= Config.MaxLives)
                {
                    NextLifeUtc = null;
                    return;
                }

                NextLifeUtc = NextLifeUtc.Value + Config.LifeRegen;
            }
        }

        public bool TrySpendLife(DateTime utcNow)
        {
            utcNow = AsUtc(utcNow);
            Tick(utcNow);
            if (Lives <= 0)
            {
                return false;
            }

            Lives--;
            if (Lives < Config.MaxLives && !NextLifeUtc.HasValue)
            {
                NextLifeUtc = utcNow + Config.LifeRegen;
            }

            return true;
        }

        public string LivesHubLabel(DateTime utcNow)
        {
            utcNow = AsUtc(utcNow);
            if (Lives > 0)
            {
                return Lives.ToString();
            }

            if (!NextLifeUtc.HasValue)
            {
                return "0";
            }

            var remaining = NextLifeUtc.Value - utcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return "0";
            }

            var whole = (int)Math.Ceiling(remaining.TotalSeconds);
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }

        public bool TryBuyLives()
        {
            if (!CanBuyLives())
            {
                return false;
            }

            Coins -= Config.LifePackPrice;
            Lives = Math.Min(Config.MaxLives, Lives + Config.LifePackSize);
            if (Lives >= Config.MaxLives)
            {
                NextLifeUtc = null;
            }

            return true;
        }

        public bool TryBuyBooster(BoosterKind kind)
        {
            var price = Config.PriceOf(kind);
            if (Coins < price)
            {
                return false;
            }

            Coins -= price;
            _boosters[Index(kind)]++;
            return true;
        }

        public bool TryConsumeBooster(BoosterKind kind)
        {
            var index = Index(kind);
            if (_boosters[index] <= 0)
            {
                return false;
            }

            _boosters[index]--;
            return true;
        }

        public void GrantBooster(BoosterKind kind, int count = 1)
        {
            if (count <= 0)
            {
                return;
            }

            _boosters[Index(kind)] += count;
        }

        public void GrantCoins(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Coins += amount;
        }

        public void GrantLives(int count)
        {
            if (count <= 0)
            {
                return;
            }

            Lives = Math.Min(Config.MaxLives, Lives + count);
            if (Lives >= Config.MaxLives)
            {
                NextLifeUtc = null;
            }
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0 || Coins < amount)
            {
                return false;
            }

            Coins -= amount;
            return true;
        }

        private static int Index(BoosterKind kind)
        {
            var index = (int)kind;
            if (index < 0 || index >= 4)
            {
                return 0;
            }

            return index;
        }

        private static DateTime AsUtc(DateTime value)
        {
            return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
        }
    }
}

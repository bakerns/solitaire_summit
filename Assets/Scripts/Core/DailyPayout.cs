using System;

namespace SolitaireSummit.Core
{
    public readonly struct DailyPayoutResult
    {
        public DailyPayoutResult(
            bool claimed,
            bool alreadyClaimed,
            int coins,
            int rank,
            int playerCount,
            string dateKey)
        {
            Claimed = claimed;
            AlreadyClaimed = alreadyClaimed;
            Coins = coins;
            Rank = rank;
            PlayerCount = playerCount;
            DateKey = dateKey ?? "";
        }

        public bool Claimed { get; }
        public bool AlreadyClaimed { get; }
        public int Coins { get; }
        public int Rank { get; }
        public int PlayerCount { get; }
        public string DateKey { get; }

        public bool ShowsOverlay => Claimed && Coins > 0;
    }

    public static class DailyPayout
    {
        public const int FirstPlaceCoins = 1000;
        public const int SecondPlaceCoins = 750;
        public const int ThirdPlaceCoins = 500;
        public const int TopTenPercentCoins = 100;
        public const int TopTenPercentMinimumPlayers = 10;

        public static string RewardId(string dateKey)
        {
            return string.IsNullOrEmpty(dateKey) ? "" : "daily." + dateKey;
        }

        public static bool ShouldAttempt(PlayerProfile profile, DateTime utcNow)
        {
            if (profile?.daily == null || string.IsNullOrEmpty(profile.daily.playedDateKey))
            {
                return false;
            }

            var dateKey = profile.daily.playedDateKey;
            if (dateKey == DailyPuzzleSchedule.FormatDateKey(utcNow))
            {
                return false;
            }

            return !PlayerProfiles.HasClaimedReward(profile, RewardId(dateKey));
        }

        public static int CoinsFor(int rank, int playerCount)
        {
            if (rank < 1 || playerCount < 1 || rank > playerCount)
            {
                return 0;
            }

            if (rank == 1)
            {
                return FirstPlaceCoins;
            }

            if (rank == 2)
            {
                return SecondPlaceCoins;
            }

            if (rank == 3)
            {
                return ThirdPlaceCoins;
            }

            if (playerCount < TopTenPercentMinimumPlayers)
            {
                return 0;
            }

            var topTenCount = (int)Math.Ceiling(playerCount * 0.10);
            return rank <= topTenCount ? TopTenPercentCoins : 0;
        }

        public static string FormatTitle(int rank)
        {
            if (rank == 1)
            {
                return "YOU WON";
            }

            if (rank == 2 || rank == 3)
            {
                return "PODIUM FINISH";
            }

            return "NICE FINISH";
        }

        public static string FormatLine(int rank, int coins)
        {
            if (rank < 1 || coins <= 0)
            {
                return "";
            }

            return Ordinal(rank) + " · " + coins + " coins";
        }

        public static DailyPayoutResult Settle(
            PlayerProfile profile,
            PlayerEconomy economy,
            string dateKey,
            DailyLeaderboardStanding standing)
        {
            var rewardId = RewardId(dateKey);
            if (profile == null || economy == null || string.IsNullOrEmpty(rewardId))
            {
                return new DailyPayoutResult(false, false, 0, 0, 0, dateKey);
            }

            if (PlayerProfiles.HasClaimedReward(profile, rewardId))
            {
                return new DailyPayoutResult(false, true, 0, standing.Rank, standing.PlayerCount, dateKey);
            }

            var coins = standing.Available ? CoinsFor(standing.Rank, standing.PlayerCount) : 0;
            if (coins > 0)
            {
                economy.GrantCoins(coins);
            }

            PlayerProfiles.TryMarkClaimedReward(profile, rewardId);
            PlayerProfiles.CaptureEconomy(profile, economy);
            return new DailyPayoutResult(
                true,
                false,
                coins,
                standing.Available ? standing.Rank : 0,
                standing.Available ? standing.PlayerCount : 0,
                dateKey);
        }

        public static string Ordinal(int rank)
        {
            if (rank <= 0)
            {
                return "";
            }

            var teens = rank % 100;
            if (teens >= 11 && teens <= 13)
            {
                return rank + "th";
            }

            return (rank % 10) switch
            {
                1 => rank + "st",
                2 => rank + "nd",
                3 => rank + "rd",
                _ => rank + "th"
            };
        }
    }
}

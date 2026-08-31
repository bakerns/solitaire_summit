using System;

namespace SolitaireSummit.Core
{
    public enum RewardClaimFailure
    {
        None = 0,
        Invalid = 1,
        UnknownReward = 2,
        AlreadyClaimed = 3
    }

    public readonly struct RewardClaimResult
    {
        public RewardClaimResult(
            bool success,
            RewardClaimFailure failure,
            string rewardId,
            int coinsGranted,
            bool walletChanged)
        {
            Success = success;
            Failure = failure;
            RewardId = rewardId ?? "";
            CoinsGranted = coinsGranted;
            WalletChanged = walletChanged;
        }

        public bool Success { get; }
        public RewardClaimFailure Failure { get; }
        public string RewardId { get; }
        public int CoinsGranted { get; }
        public bool WalletChanged { get; }

        public static RewardClaimResult Ok(string rewardId, int coinsGranted)
        {
            return new RewardClaimResult(
                true,
                RewardClaimFailure.None,
                rewardId,
                coinsGranted,
                true);
        }

        public static RewardClaimResult Fail(
            RewardClaimFailure failure,
            string rewardId = "",
            bool walletChanged = false)
        {
            return new RewardClaimResult(false, failure, rewardId, 0, walletChanged);
        }
    }

    public static class RewardClaim
    {
        public static bool HasClaimed(PlayerProfile profile, string rewardId)
        {
            return PlayerProfiles.HasClaimedReward(profile, rewardId);
        }

        public static RewardClaimResult TryClaim(
            PlayerProfile profile,
            PlayerEconomy economy,
            string rewardId,
            EconomyCatalog catalog = null)
        {
            if (profile == null || economy == null || string.IsNullOrEmpty(rewardId))
            {
                return RewardClaimResult.Fail(RewardClaimFailure.Invalid, rewardId);
            }

            catalog ??= economy.Config?.Catalog ?? EconomyCatalog.CreateDefault();
            var definition = catalog.FindOneTimeReward(rewardId);
            if (definition == null)
            {
                return RewardClaimResult.Fail(RewardClaimFailure.UnknownReward, rewardId);
            }

            if (PlayerProfiles.HasClaimedReward(profile, rewardId))
            {
                return RewardClaimResult.Fail(RewardClaimFailure.AlreadyClaimed, rewardId);
            }

            economy.GrantCoins(definition.coins);
            GrantBoosters(economy, definition);
            PlayerProfiles.TryMarkClaimedReward(profile, rewardId);
            PlayerProfiles.CaptureEconomy(profile, economy);
            return RewardClaimResult.Ok(rewardId, Math.Max(0, definition.coins));
        }

        private static void GrantBoosters(PlayerEconomy economy, OneTimeRewardDefinition definition)
        {
            if (definition.boosters == null)
            {
                return;
            }

            for (var i = 0; i < definition.boosters.Length; i++)
            {
                var grant = definition.boosters[i];
                if (grant == null)
                {
                    continue;
                }

                economy.GrantBooster(grant.kind, grant.count);
            }
        }
    }
}

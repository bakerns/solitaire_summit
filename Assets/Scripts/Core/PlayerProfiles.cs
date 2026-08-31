using System;
using UnityEngine;

namespace SolitaireSummit.Core
{
    public static class PlayerProfiles
    {
        public static PlayerProfile CreateNew(EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            var economy = PlayerEconomy.CreateNew(config);
            var installId = Guid.NewGuid().ToString("N");
            return new PlayerProfile
            {
                schemaVersion = PlayerProfile.CurrentSchemaVersion,
                installId = installId,
                settings = new PlayerSettingsData(),
                campaign = new CampaignSaveData
                {
                    highestUnlocked = 1,
                    selectedLevelId = 1,
                    levels = Array.Empty<LevelProgressData>()
                },
                daily = new DailySaveData(),
                economy = EconomySaveData.FromSnapshot(economy.Snapshot()),
                flags = new PlayerFlagsData(),
                rewards = new RewardSaveData(),
                auth = new AuthSaveData(),
                lifetime = new LifetimeStatsData(),
                identity = ProfileHub.CreateIdentity(installId, DateTime.UtcNow),
                missions = new MissionSaveData()
            };
        }

        public static PlayerProfile FromLegacy(LegacyPlayerSave legacy, EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            var profile = CreateNew(config);
            if (legacy == null || !legacy.HasAnyData)
            {
                return profile;
            }

            if (legacy.HasSettings)
            {
                profile.settings.music = legacy.Music;
                profile.settings.sound = legacy.Sound;
                profile.settings.vibrations = legacy.Vibrations;
            }

            if (legacy.HasCampaign)
            {
                profile.campaign.highestUnlocked = Math.Max(1, legacy.HighestUnlocked);
            }

            if (legacy.Levels != null && legacy.Levels.Length > 0)
            {
                profile.campaign.levels = CopyLevels(legacy.Levels);
                for (var i = 0; i < legacy.Levels.Length; i++)
                {
                    var level = legacy.Levels[i];
                    if (level == null || level.levelId < 1)
                    {
                        continue;
                    }

                    profile.campaign.highestUnlocked = Math.Max(profile.campaign.highestUnlocked, level.levelId);
                }
            }

            if (legacy.HasCampaign || (legacy.Levels != null && legacy.Levels.Length > 0))
            {
                profile.campaign.selectedLevelId = profile.campaign.highestUnlocked;
            }

            profile.daily.playedDateKey = legacy.DailyPlayedDateKey ?? "";
            profile.daily.streakCount = Math.Max(0, legacy.StreakCount);
            profile.daily.streakLastDateKey = legacy.StreakLastDateKey ?? "";

            if (legacy.HasEconomy && legacy.Economy != null)
            {
                profile.economy = legacy.Economy;
            }

            Clamp(profile);
            return profile;
        }

        public static void Clamp(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            profile.schemaVersion = Math.Max(1, profile.schemaVersion);
            if (string.IsNullOrEmpty(profile.installId))
            {
                profile.installId = Guid.NewGuid().ToString("N");
            }

            profile.settings ??= new PlayerSettingsData();
            profile.campaign ??= new CampaignSaveData();
            profile.daily ??= new DailySaveData();
            profile.economy ??= EconomySaveData.FromSnapshot(PlayerEconomy.CreateNew().Snapshot());
            profile.flags ??= new PlayerFlagsData();
            profile.rewards ??= new RewardSaveData();
            profile.auth ??= new AuthSaveData();
            profile.lifetime ??= new LifetimeStatsData();
            profile.identity ??= new IdentitySaveData();
            profile.missions ??= new MissionSaveData();
            profile.campaign.levels ??= Array.Empty<LevelProgressData>();
            profile.missions.tiers ??= Array.Empty<MissionTierSaveData>();
            profile.rewards.firstClearCoinClaimedLevelIds ??= Array.Empty<int>();
            profile.rewards.claimedRewardIds ??= Array.Empty<string>();
            profile.daily.playedDateKey ??= "";
            profile.daily.streakLastDateKey ??= "";
            profile.daily.pendingSubmitDateKey ??= "";
            profile.auth.unityPlayerId ??= "";
            profile.auth.linkedProvider ??= "";
            profile.auth.externalId ??= "";

            var maxLevel = SummitLevelCatalog.LevelCount;
            profile.campaign.highestUnlocked = ClampLevel(profile.campaign.highestUnlocked, maxLevel);
            profile.campaign.selectedLevelId = profile.campaign.highestUnlocked;
            LifetimeStats.Clamp(profile.lifetime);
            ProfileHub.ClampIdentity(profile);
            Migrate(profile);
        }

        public static bool TryParse(string json, out PlayerProfile profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            PlayerProfile parsed;
            try
            {
                parsed = JsonUtility.FromJson<PlayerProfile>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (!LooksIntact(parsed))
            {
                return false;
            }

            Clamp(parsed);
            profile = parsed;
            return true;
        }

        public static bool LooksIntact(PlayerProfile profile)
        {
            return profile != null &&
                !string.IsNullOrEmpty(profile.installId) &&
                profile.schemaVersion >= 1;
        }

        public static void Migrate(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            if (profile.schemaVersion < PlayerProfile.CurrentSchemaVersion)
            {
                profile.schemaVersion = PlayerProfile.CurrentSchemaVersion;
            }
        }

        public static void TouchUpdated(PlayerProfile profile, DateTime utcNow)
        {
            Clamp(profile);
            profile.updatedUtcTicks = utcNow.ToUniversalTime().Ticks;
        }

        public static void MarkCloudSavePending(PlayerProfile profile)
        {
            Clamp(profile);
            profile.pendingCloudSave = true;
        }

        public static void MarkCloudSaveComplete(PlayerProfile profile)
        {
            Clamp(profile);
            profile.pendingCloudSave = false;
        }

        public static bool HasPendingCloudSave(PlayerProfile profile)
        {
            if (profile == null)
            {
                return false;
            }

            Clamp(profile);
            return profile.pendingCloudSave;
        }

        public static void ApplyLegacyAuth(PlayerProfile profile, string linkedProvider, string unityPlayerId)
        {
            Clamp(profile);
            if (string.IsNullOrEmpty(profile.auth.linkedProvider) && !string.IsNullOrEmpty(linkedProvider))
            {
                profile.auth.linkedProvider = linkedProvider;
            }

            if (string.IsNullOrEmpty(profile.auth.unityPlayerId) && !string.IsNullOrEmpty(unityPlayerId))
            {
                profile.auth.unityPlayerId = unityPlayerId;
            }
        }

        public static void CaptureAuth(PlayerProfile profile, string unityPlayerId, string linkedProvider, string externalId = "")
        {
            Clamp(profile);
            if (!string.IsNullOrEmpty(unityPlayerId))
            {
                profile.auth.unityPlayerId = unityPlayerId;
            }

            profile.auth.linkedProvider = linkedProvider ?? "";
            if (!string.IsNullOrEmpty(externalId))
            {
                profile.auth.externalId = externalId;
            }
        }

        public static void ClearLinkedProvider(PlayerProfile profile)
        {
            Clamp(profile);
            profile.auth.linkedProvider = "";
            profile.auth.externalId = "";
        }

        public static bool HasLinkedProvider(PlayerProfile profile)
        {
            var provider = profile?.auth?.linkedProvider;
            return provider == "apple" || provider == "google";
        }

        public static string LinkedProviderLabel(PlayerProfile profile)
        {
            var provider = profile?.auth?.linkedProvider ?? "";
            if (provider == "apple")
            {
                return "APPLE";
            }

            if (provider == "google")
            {
                return "GOOGLE";
            }

            return "GUEST";
        }

        public static bool HasProgress(PlayerProfile profile, EconomyConfig config = null)
        {
            if (profile == null)
            {
                return false;
            }

            Clamp(profile);
            config ??= EconomyConfig.Default();
            if (profile.campaign.highestUnlocked > 1)
            {
                return true;
            }

            if (profile.flags.tutorialComplete)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(profile.daily.playedDateKey))
            {
                return true;
            }

            if (profile.rewards.firstClearCoinClaimedLevelIds.Length > 0)
            {
                return true;
            }

            if (profile.economy.coins != config.StartingCoins)
            {
                return true;
            }

            if (profile.lifetime.gamesPlayed > 0)
            {
                return true;
            }

            return HasLinkedProvider(profile);
        }

        public static int ProgressRank(PlayerProfile profile)
        {
            Clamp(profile);
            return profile.campaign.highestUnlocked * 1_000_000 + Math.Max(0, profile.economy.coins);
        }

        public static bool ShouldRestoreCloud(
            PlayerProfile local,
            PlayerProfile remote,
            bool signedIntoExistingAccount)
        {
            if (!LooksIntact(remote))
            {
                return false;
            }

            if (!LooksIntact(local))
            {
                return true;
            }

            Clamp(local);
            Clamp(remote);
            var localProgress = HasProgress(local);
            var remoteProgress = HasProgress(remote);
            if (signedIntoExistingAccount)
            {
                if (remoteProgress && !localProgress)
                {
                    return true;
                }

                if (!remoteProgress && localProgress)
                {
                    return false;
                }

                if (remoteProgress && localProgress)
                {
                    var remoteRank = ProgressRank(remote);
                    var localRank = ProgressRank(local);
                    if (remoteRank != localRank)
                    {
                        return remoteRank > localRank;
                    }

                    return remote.updatedUtcTicks >= local.updatedUtcTicks;
                }

                return false;
            }

            if (!localProgress && remoteProgress)
            {
                return true;
            }

            if (localProgress && !remoteProgress)
            {
                return false;
            }

            return remote.updatedUtcTicks > local.updatedUtcTicks;
        }

        public static PlayerEconomy HydrateEconomy(PlayerProfile profile, EconomyConfig config = null)
        {
            Clamp(profile);
            var economy = PlayerEconomy.FromSnapshot(profile.economy.ToSnapshot(), config);
            return economy;
        }

        public static void CaptureEconomy(PlayerProfile profile, PlayerEconomy economy)
        {
            if (profile == null || economy == null)
            {
                return;
            }

            profile.economy = EconomySaveData.FromSnapshot(economy.Snapshot());
        }

        public static int GetBestScore(PlayerProfile profile, int levelId)
        {
            var progress = FindLevel(profile, levelId);
            return progress == null ? 0 : Math.Max(0, progress.bestScore);
        }

        public static int GetLastSeed(PlayerProfile profile, int levelId)
        {
            var progress = FindLevel(profile, levelId);
            return progress == null ? 0 : progress.lastSeed;
        }

        public static void SetLastSeed(PlayerProfile profile, int levelId, int seed)
        {
            GetOrAddLevel(profile, levelId).lastSeed = seed;
        }

        public static void SetSelectedLevel(PlayerProfile profile, int levelId)
        {
            Clamp(profile);
            _ = levelId;
        }

        public static void SetCampaignRoundInProgress(PlayerProfile profile, bool inProgress)
        {
            Clamp(profile);
            profile.flags.campaignRoundInProgress = inProgress;
        }

        public static void SetTutorialComplete(PlayerProfile profile, bool complete)
        {
            Clamp(profile);
            profile.flags.tutorialComplete = complete;
        }

        public static bool ConsumeAbandonedCampaignRound(
            PlayerProfile profile,
            PlayerEconomy economy,
            DateTime utcNow)
        {
            Clamp(profile);
            if (!profile.flags.campaignRoundInProgress)
            {
                return false;
            }

            profile.flags.campaignRoundInProgress = false;
            LifetimeStats.ApplyAbandonedCampaign(profile);
            if (economy == null)
            {
                return false;
            }

            economy.Tick(utcNow);
            return economy.TrySpendLife(utcNow);
        }

        public static CampaignProgressUpdate ApplyCampaignResult(
            PlayerProfile profile,
            int levelId,
            int score,
            int oneStarScore)
        {
            Clamp(profile);
            levelId = ClampLevel(levelId, SummitLevelCatalog.LevelCount);
            var previousBest = GetBestScore(profile, levelId);
            var update = CampaignProgress.ApplyResult(
                levelId,
                score,
                oneStarScore,
                previousBest,
                profile.campaign.highestUnlocked,
                SummitLevelCatalog.LevelCount);
            GetOrAddLevel(profile, levelId).bestScore = update.BestScore;
            profile.campaign.highestUnlocked = update.HighestUnlocked;
            profile.campaign.selectedLevelId = update.SelectedLevelId;
            return update;
        }

        public static void RecordDailyPlayed(PlayerProfile profile, DateTime utcNow, string dateKey = null)
        {
            Clamp(profile);
            profile.daily.playedDateKey = string.IsNullOrEmpty(dateKey)
                ? DailyPuzzleSchedule.FormatDateKey(utcNow)
                : dateKey;
        }

        public static void CaptureDailyResult(
            PlayerProfile profile,
            string dateKey,
            ScoringState scoring,
            int score,
            int targetScore,
            DailyLeaderboardStanding standing)
        {
            Clamp(profile);
            profile.daily.playedDateKey = string.IsNullOrEmpty(dateKey)
                ? profile.daily.playedDateKey
                : dateKey;
            profile.daily.lastScore = Math.Max(0, score);
            profile.daily.lastTargetScore = Math.Max(0, targetScore);
            profile.daily.lastMatches = Math.Max(0, scoring.Matches);
            profile.daily.lastStreakBonus = scoring.StreakBonus;
            profile.daily.lastRedrawPenalty = Math.Max(0, scoring.RedrawPenalty);
            profile.daily.lastStonesRemaining = Math.Max(0, scoring.StonesRemaining);
            profile.daily.lastCompletionBonus = scoring.CompletionBonus;
            profile.daily.lastTimeBonus = scoring.TimeBonus;
            UpdateDailyStanding(profile, standing);
        }

        public static void UpdateDailyStanding(PlayerProfile profile, DailyLeaderboardStanding standing)
        {
            Clamp(profile);
            if (!standing.Available)
            {
                return;
            }

            profile.daily.lastRank = Math.Max(0, standing.Rank);
            profile.daily.lastPlayerCount = Math.Max(0, standing.PlayerCount);
        }

        public static ScoringState LastDailyScoring(PlayerProfile profile)
        {
            Clamp(profile);
            return new ScoringState
            {
                Score = profile.daily.lastScore,
                Matches = profile.daily.lastMatches,
                StreakBonus = profile.daily.lastStreakBonus,
                RedrawPenalty = profile.daily.lastRedrawPenalty,
                StonesRemaining = profile.daily.lastStonesRemaining,
                CompletionBonus = profile.daily.lastCompletionBonus,
                TimeBonus = profile.daily.lastTimeBonus
            };
        }

        public static DailyLeaderboardStanding LastDailyStanding(PlayerProfile profile)
        {
            Clamp(profile);
            var daily = profile.daily;
            if (daily.lastRank < 1 || daily.lastPlayerCount < 1)
            {
                return DailyLeaderboardStanding.None;
            }

            return new DailyLeaderboardStanding(
                true,
                daily.lastRank,
                daily.lastPlayerCount,
                daily.lastScore,
                daily.playedDateKey);
        }

        public static void QueueDailySubmit(PlayerProfile profile, string dateKey, int score)
        {
            Clamp(profile);
            profile.daily.pendingSubmitDateKey = dateKey ?? "";
            profile.daily.pendingSubmitScore = Math.Max(0, score);
            profile.daily.pendingSubmitComplete = false;
        }

        public static void MarkDailySubmitComplete(PlayerProfile profile)
        {
            Clamp(profile);
            profile.daily.pendingSubmitComplete = true;
        }

        public static bool HasPendingDailySubmit(PlayerProfile profile, DateTime utcNow)
        {
            Clamp(profile);
            return !profile.daily.pendingSubmitComplete &&
                profile.daily.pendingSubmitScore > 0 &&
                profile.daily.pendingSubmitDateKey == DailyPuzzleSchedule.FormatDateKey(utcNow);
        }

        public static void DiscardExpiredDailyReview(PlayerProfile profile, DateTime utcNow)
        {
            Clamp(profile);
            if (DailyPuzzleSchedule.HasPlayedOn(profile.daily.playedDateKey, utcNow))
            {
                return;
            }

            profile.daily.lastScore = 0;
            profile.daily.lastTargetScore = 0;
            profile.daily.lastMatches = 0;
            profile.daily.lastStreakBonus = 0;
            profile.daily.lastRedrawPenalty = 0;
            profile.daily.lastStonesRemaining = 0;
            profile.daily.lastCompletionBonus = 0;
            profile.daily.lastTimeBonus = 0;
            profile.daily.lastRank = 0;
            profile.daily.lastPlayerCount = 0;
            if (!HasPendingDailySubmit(profile, utcNow))
            {
                profile.daily.pendingSubmitDateKey = "";
                profile.daily.pendingSubmitScore = 0;
                profile.daily.pendingSubmitComplete = true;
            }
        }

        public static void AdvanceStreak(PlayerProfile profile, DateTime utcNow, string dateKey = null)
        {
            Clamp(profile);
            var today = string.IsNullOrEmpty(dateKey)
                ? DailyPuzzleSchedule.FormatDateKey(utcNow)
                : dateKey;
            profile.daily.streakCount = DailyStreak.Advance(
                profile.daily.streakCount,
                profile.daily.streakLastDateKey,
                today);
            profile.daily.streakLastDateKey = today;
        }

        public static bool HasClaimedReward(PlayerProfile profile, string rewardId)
        {
            if (profile?.rewards?.claimedRewardIds == null || string.IsNullOrEmpty(rewardId))
            {
                return false;
            }

            var ids = profile.rewards.claimedRewardIds;
            for (var i = 0; i < ids.Length; i++)
            {
                if (ids[i] == rewardId)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TryMarkClaimedReward(PlayerProfile profile, string rewardId)
        {
            if (string.IsNullOrEmpty(rewardId) || HasClaimedReward(profile, rewardId))
            {
                return false;
            }

            Clamp(profile);
            var ids = profile.rewards.claimedRewardIds;
            var next = new string[ids.Length + 1];
            Array.Copy(ids, next, ids.Length);
            next[ids.Length] = rewardId;
            profile.rewards.claimedRewardIds = next;
            return true;
        }

        public static bool HasClaimedFirstClearCoins(PlayerProfile profile, int levelId)
        {
            if (profile?.rewards?.firstClearCoinClaimedLevelIds == null)
            {
                return false;
            }

            var ids = profile.rewards.firstClearCoinClaimedLevelIds;
            for (var i = 0; i < ids.Length; i++)
            {
                if (ids[i] == levelId)
                {
                    return true;
                }
            }

            return false;
        }

        public static void MarkFirstClearCoinsClaimed(PlayerProfile profile, int levelId)
        {
            if (HasClaimedFirstClearCoins(profile, levelId))
            {
                return;
            }

            Clamp(profile);
            var ids = profile.rewards.firstClearCoinClaimedLevelIds;
            var next = new int[ids.Length + 1];
            Array.Copy(ids, next, ids.Length);
            next[ids.Length] = levelId;
            profile.rewards.firstClearCoinClaimedLevelIds = next;
        }

        public static int ClaimTargetCoins(
            PlayerProfile profile,
            PlayerEconomy economy,
            int levelId,
            int score,
            int oneStarScore)
        {
            if (economy == null || oneStarScore <= 0 || score < oneStarScore)
            {
                return 0;
            }

            if (HasClaimedFirstClearCoins(profile, levelId))
            {
                return 0;
            }

            MarkFirstClearCoinsClaimed(profile, levelId);
            var amount = CoinRewards.ForBeatingTarget(score, oneStarScore, economy.Config);
            economy.GrantCoins(amount);
            return amount;
        }

        private static LevelProgressData FindLevel(PlayerProfile profile, int levelId)
        {
            if (profile?.campaign?.levels == null)
            {
                return null;
            }

            levelId = ClampLevel(levelId, SummitLevelCatalog.LevelCount);
            var levels = profile.campaign.levels;
            for (var i = 0; i < levels.Length; i++)
            {
                if (levels[i] != null && levels[i].levelId == levelId)
                {
                    return levels[i];
                }
            }

            return null;
        }

        private static LevelProgressData GetOrAddLevel(PlayerProfile profile, int levelId)
        {
            Clamp(profile);
            levelId = ClampLevel(levelId, SummitLevelCatalog.LevelCount);
            var existing = FindLevel(profile, levelId);
            if (existing != null)
            {
                return existing;
            }

            var levels = profile.campaign.levels;
            var next = new LevelProgressData[levels.Length + 1];
            Array.Copy(levels, next, levels.Length);
            var created = new LevelProgressData { levelId = levelId };
            next[levels.Length] = created;
            profile.campaign.levels = next;
            return created;
        }

        private static LevelProgressData[] CopyLevels(LevelProgressData[] source)
        {
            var copy = new LevelProgressData[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                var item = source[i] ?? new LevelProgressData();
                copy[i] = new LevelProgressData
                {
                    levelId = item.levelId,
                    bestScore = item.bestScore,
                    lastSeed = item.lastSeed
                };
            }

            return copy;
        }

        private static int ClampLevel(int levelId, int maxLevel)
        {
            if (levelId < 1)
            {
                return 1;
            }

            return levelId > maxLevel ? maxLevel : levelId;
        }
    }
}

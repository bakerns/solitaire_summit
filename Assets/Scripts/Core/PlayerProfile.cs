using System;

namespace SolitaireSummit.Core
{
    [Serializable]
    public sealed class PlayerSettingsData
    {
        public bool music = true;
        public bool sound = true;
        public bool vibrations = true;
    }

    [Serializable]
    public sealed class LevelProgressData
    {
        public int levelId;
        public int bestScore;
        public int lastSeed;
    }

    [Serializable]
    public sealed class CampaignSaveData
    {
        public int highestUnlocked = 1;
        public int selectedLevelId = 1;
        public LevelProgressData[] levels = Array.Empty<LevelProgressData>();
    }

    [Serializable]
    public sealed class DailySaveData
    {
        public string playedDateKey = "";
        public int streakCount;
        public string streakLastDateKey = "";
        public int lastScore;
        public int lastTargetScore;
        public int lastMatches;
        public int lastStreakBonus;
        public int lastRedrawPenalty;
        public int lastStonesRemaining;
        public int lastCompletionBonus;
        public int lastTimeBonus;
        public int lastRank;
        public int lastPlayerCount;
        public string pendingSubmitDateKey = "";
        public int pendingSubmitScore;
        public bool pendingSubmitComplete = true;
    }

    [Serializable]
    public sealed class EconomySaveData
    {
        public int coins;
        public int lives;
        public long nextLifeUtcTicks;
        public int autoComplete;
        public int streakBoost;
        public int pyramidShuffle;
        public int timeBoost;

        public PlayerEconomySnapshot ToSnapshot()
        {
            return new PlayerEconomySnapshot(
                coins,
                lives,
                nextLifeUtcTicks,
                autoComplete,
                streakBoost,
                pyramidShuffle,
                timeBoost);
        }

        public static EconomySaveData FromSnapshot(PlayerEconomySnapshot snapshot)
        {
            return new EconomySaveData
            {
                coins = snapshot.Coins,
                lives = snapshot.Lives,
                nextLifeUtcTicks = snapshot.NextLifeUtcTicks,
                autoComplete = snapshot.AutoComplete,
                streakBoost = snapshot.StreakBoost,
                pyramidShuffle = snapshot.PyramidShuffle,
                timeBoost = snapshot.TimeBoost
            };
        }
    }

    [Serializable]
    public sealed class PlayerFlagsData
    {
        public bool tutorialComplete;
        public bool seenStuckBoosterPrompt;
        public bool seenTimeoutContinuePrompt;
        public bool campaignRoundInProgress;
        public bool seenRatePrompt;
        public bool seenHomeCoach;
        public bool seenShopIntro;
    }

    [Serializable]
    public sealed class RewardSaveData
    {
        public int[] firstClearCoinClaimedLevelIds = Array.Empty<int>();
        public string[] claimedRewardIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class AuthSaveData
    {
        public string unityPlayerId = "";
        public string linkedProvider = "";
        public string externalId = "";
    }

    [Serializable]
    public sealed class IdentitySaveData
    {
        public string displayName = "";
        public string avatarId = "summit";
        public long joinedUtcTicks;
    }

    [Serializable]
    public sealed class LifetimeStatsData
    {
        public int gamesPlayed;
        public int gamesScored;
        public int clears;
        public int fails;
        public int bestScore;
        public long scoreSum;
        public int fastestClearSeconds;
        public bool hasFastestClear;
        public int campaignGames;
        public int campaignClears;
        public int bestCampaignScore;
        public int dailyGames;
        public int dailyClears;
        public int bestDailyScore;
        public int longestDailyStreak;
    }

    [Serializable]
    public sealed class MissionTierSaveData
    {
        public int kind;
        public int threshold = 1;
        public int progress;
        public int coins;
        public int lives;
        public int boosterKind;
        public int boosterCount;
        public bool complete;
        public bool claimed;
    }

    [Serializable]
    public sealed class MissionSaveData
    {
        public long windowId = -1;
        public MissionTierSaveData[] tiers = Array.Empty<MissionTierSaveData>();
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public const int CurrentSchemaVersion = 5;

        public int schemaVersion = CurrentSchemaVersion;
        public string installId = "";
        public long updatedUtcTicks;
        public bool pendingCloudSave;
        public PlayerSettingsData settings = new PlayerSettingsData();
        public CampaignSaveData campaign = new CampaignSaveData();
        public DailySaveData daily = new DailySaveData();
        public EconomySaveData economy = new EconomySaveData();
        public PlayerFlagsData flags = new PlayerFlagsData();
        public RewardSaveData rewards = new RewardSaveData();
        public AuthSaveData auth = new AuthSaveData();
        public LifetimeStatsData lifetime = new LifetimeStatsData();
        public IdentitySaveData identity = new IdentitySaveData();
        public MissionSaveData missions = new MissionSaveData();
    }

    public sealed class LegacyPlayerSave
    {
        public bool HasSettings;
        public bool Music = true;
        public bool Sound = true;
        public bool Vibrations = true;
        public bool HasCampaign;
        public int HighestUnlocked = 1;
        public LevelProgressData[] Levels = Array.Empty<LevelProgressData>();
        public int StreakCount;
        public string StreakLastDateKey = "";
        public string DailyPlayedDateKey = "";
        public bool HasEconomy;
        public EconomySaveData Economy;

        public bool HasAnyData =>
            HasSettings || HasCampaign || HasEconomy ||
            StreakCount > 0 ||
            !string.IsNullOrEmpty(StreakLastDateKey) ||
            !string.IsNullOrEmpty(DailyPlayedDateKey) ||
            (Levels != null && Levels.Length > 0);
    }
}

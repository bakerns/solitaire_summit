using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using SolitaireSummit.Core;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class PlayerProfileStore
    {
        public const string FileName = "solitaire_summit_profile.json";
        public const string BackupFileName = "solitaire_summit_profile.bak.json";
        public const string ProfileJsonKey = "SolitaireSummit.Profile.Json";
        public const string SettingsMusicKey = "SolitaireSummit.Settings.Music";
        public const string SettingsSoundKey = "SolitaireSummit.Settings.Sound";
        public const string SettingsVibrationsKey = "SolitaireSummit.Settings.Vibrations";
        public const string CampaignHighestUnlockedKey = "SolitaireSummit.Campaign.HighestUnlocked";
        public const string CampaignLastSeedKeyPrefix = "SolitaireSummit.Campaign.LastSeed.";
        public const string CampaignBestScoreKeyPrefix = "SolitaireSummit.Campaign.BestScore.";
        public const string CampaignStreakCountKey = "SolitaireSummit.Streak.Count";
        public const string CampaignStreakDateKey = "SolitaireSummit.Streak.LastDate";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static string BackupFilePath => Path.Combine(Application.persistentDataPath, BackupFileName);

        public static PlayerProfile Load(DateTime utcNow, EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            var loaded = PlayerProfileRecovery.Resolve(
                ReadFileOrEmpty(FilePath),
                ReadFileOrEmpty(BackupFilePath),
                PlayerPrefs.GetString(ProfileJsonKey, string.Empty),
                ReadLegacy(),
                config);
            var profile = loaded.Profile;
            PlayerProfiles.Clamp(profile);
            PlayerProfiles.ApplyLegacyAuth(
                profile,
                PlayerPrefs.GetString(UnityDailyLeaderboardClient.LinkedProviderKey, ""),
                PlayerPrefs.GetString(UnityDailyLeaderboardClient.PlayerIdKey, ""));
            var economy = PlayerProfiles.HydrateEconomy(profile, config);
            economy.Tick(utcNow);
            PlayerProfiles.ConsumeAbandonedCampaignRound(profile, economy, utcNow);
            PlayerProfiles.CaptureEconomy(profile, economy);
            Save(profile);
            return profile;
        }

        public static void Save(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            PlayerProfiles.Clamp(profile);
            var json = JsonUtility.ToJson(profile, true);
            WriteDurable(json);
            PlayerPrefs.SetString(ProfileJsonKey, json);
            PlayerPrefs.Save();
        }

        public static void DeleteAll()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }

                if (File.Exists(BackupFilePath))
                {
                    File.Delete(BackupFilePath);
                }

                var tempPath = FilePath + ".tmp";
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException)
            {
            }

            PlayerPrefs.DeleteKey(ProfileJsonKey);
            PlayerPrefs.DeleteKey(SettingsMusicKey);
            PlayerPrefs.DeleteKey(SettingsSoundKey);
            PlayerPrefs.DeleteKey(SettingsVibrationsKey);
            PlayerPrefs.DeleteKey(CampaignHighestUnlockedKey);
            PlayerPrefs.DeleteKey(CampaignStreakCountKey);
            PlayerPrefs.DeleteKey(CampaignStreakDateKey);
            PlayerPrefs.DeleteKey(DailyPuzzleSchedule.PlayedDatePrefsKey);
            for (var levelId = 1; levelId <= SummitLevelCatalog.LevelCount; levelId++)
            {
                PlayerPrefs.DeleteKey(CampaignLastSeedKeyPrefix + levelId);
                PlayerPrefs.DeleteKey(CampaignBestScoreKeyPrefix + levelId);
            }

            PlayerEconomyStore.DeleteAll();
            PlayerPrefs.DeleteKey(UnityDailyLeaderboardClient.LinkedProviderKey);
            PlayerPrefs.DeleteKey(UnityDailyLeaderboardClient.PlayerIdKey);
            PlayerPrefs.DeleteKey(UnityDailyLeaderboardClient.SessionTokenKey);
            PlayerPrefs.DeleteKey(UnityDailyLeaderboardClient.IdTokenKey);
            PlayerPrefs.DeleteKey(UnityDailyLeaderboardClient.InstallKey);
            PlayerPrefs.Save();
        }

        public static LegacyPlayerSave ReadLegacy()
        {
            var levels = new List<LevelProgressData>();
            for (var levelId = 1; levelId <= SummitLevelCatalog.LevelCount; levelId++)
            {
                var bestKey = CampaignBestScoreKeyPrefix + levelId;
                var seedKey = CampaignLastSeedKeyPrefix + levelId;
                var hasBest = PlayerPrefs.HasKey(bestKey);
                var hasSeed = PlayerPrefs.HasKey(seedKey);
                if (!hasBest && !hasSeed)
                {
                    continue;
                }

                levels.Add(new LevelProgressData
                {
                    levelId = levelId,
                    bestScore = PlayerPrefs.GetInt(bestKey, 0),
                    lastSeed = PlayerPrefs.GetInt(seedKey, 0)
                });
            }

            var hasSettings = PlayerPrefs.HasKey(SettingsMusicKey) ||
                PlayerPrefs.HasKey(SettingsSoundKey) ||
                PlayerPrefs.HasKey(SettingsVibrationsKey);
            var hasCampaign = PlayerPrefs.HasKey(CampaignHighestUnlockedKey) || levels.Count > 0;
            var config = EconomyConfig.Default();
            var hasEconomy = PlayerPrefs.GetInt(PlayerEconomyStore.InitializedKey, 0) != 0;

            return new LegacyPlayerSave
            {
                HasSettings = hasSettings,
                Music = PlayerPrefs.GetInt(SettingsMusicKey, 1) != 0,
                Sound = PlayerPrefs.GetInt(SettingsSoundKey, 1) != 0,
                Vibrations = PlayerPrefs.GetInt(SettingsVibrationsKey, 1) != 0,
                HasCampaign = hasCampaign,
                HighestUnlocked = PlayerPrefs.GetInt(CampaignHighestUnlockedKey, 1),
                Levels = levels.ToArray(),
                StreakCount = PlayerPrefs.GetInt(CampaignStreakCountKey, 0),
                StreakLastDateKey = PlayerPrefs.GetString(CampaignStreakDateKey, string.Empty),
                DailyPlayedDateKey = PlayerPrefs.GetString(DailyPuzzleSchedule.PlayedDatePrefsKey, string.Empty),
                HasEconomy = hasEconomy,
                Economy = hasEconomy
                    ? new EconomySaveData
                    {
                        coins = PlayerPrefs.GetInt(PlayerEconomyStore.CoinsKey, config.StartingCoins),
                        lives = PlayerPrefs.GetInt(PlayerEconomyStore.LivesKey, config.StartingLives),
                        nextLifeUtcTicks = ReadInt64(PlayerEconomyStore.NextLifeUtcKey),
                        autoComplete = PlayerPrefs.GetInt(PlayerEconomyStore.AutoCompleteKey, config.StartingBoostersEach),
                        streakBoost = PlayerPrefs.GetInt(PlayerEconomyStore.StreakBoostKey, config.StartingBoostersEach),
                        pyramidShuffle = PlayerPrefs.GetInt(PlayerEconomyStore.PyramidShuffleKey, config.StartingBoostersEach),
                        timeBoost = PlayerPrefs.GetInt(PlayerEconomyStore.TimeBoostKey, config.StartingBoostersEach)
                    }
                    : null
            };
        }

        private static void WriteDurable(string json)
        {
            var tempPath = FilePath + ".tmp";
            try
            {
                File.WriteAllText(tempPath, json);
                File.Copy(tempPath, FilePath, true);
                File.Copy(tempPath, BackupFilePath, true);
                File.Delete(tempPath);
            }
            catch (IOException)
            {
                try
                {
                    File.WriteAllText(FilePath, json);
                }
                catch (IOException)
                {
                }
            }
        }

        private static string ReadFileOrEmpty(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }
            catch (IOException)
            {
            }

            return string.Empty;
        }

        private static long ReadInt64(string key)
        {
            var raw = PlayerPrefs.GetString(key, "0");
            return long.TryParse(raw, out var ticks) ? ticks : 0L;
        }
    }
}

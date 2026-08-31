using System;
using UnityEngine;
using SolitaireSummit.Core;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class PlayerEconomyStore
    {
        public const string CoinsKey = "SolitaireSummit.Economy.Coins";
        public const string LivesKey = "SolitaireSummit.Economy.Lives";
        public const string NextLifeUtcKey = "SolitaireSummit.Economy.NextLifeUtcTicks";
        public const string AutoCompleteKey = "SolitaireSummit.Economy.Booster.AutoComplete";
        public const string StreakBoostKey = "SolitaireSummit.Economy.Booster.StreakBoost";
        public const string PyramidShuffleKey = "SolitaireSummit.Economy.Booster.PyramidShuffle";
        public const string TimeBoostKey = "SolitaireSummit.Economy.Booster.TimeBoost";
        public const string InitializedKey = "SolitaireSummit.Economy.Initialized";

        public static readonly string[] AllKeys =
        {
            CoinsKey,
            LivesKey,
            NextLifeUtcKey,
            AutoCompleteKey,
            StreakBoostKey,
            PyramidShuffleKey,
            TimeBoostKey,
            InitializedKey
        };

        public static PlayerEconomy Load(DateTime utcNow, EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            if (PlayerPrefs.GetInt(InitializedKey, 0) == 0)
            {
                var created = PlayerEconomy.CreateNew(config);
                Save(created);
                return created;
            }

            var snapshot = new PlayerEconomySnapshot(
                PlayerPrefs.GetInt(CoinsKey, config.StartingCoins),
                PlayerPrefs.GetInt(LivesKey, config.StartingLives),
                ReadInt64(NextLifeUtcKey),
                PlayerPrefs.GetInt(AutoCompleteKey, config.StartingBoostersEach),
                PlayerPrefs.GetInt(StreakBoostKey, config.StartingBoostersEach),
                PlayerPrefs.GetInt(PyramidShuffleKey, config.StartingBoostersEach),
                PlayerPrefs.GetInt(TimeBoostKey, config.StartingBoostersEach));
            var economy = PlayerEconomy.FromSnapshot(snapshot, config);
            economy.Tick(utcNow);
            Save(economy);
            return economy;
        }

        public static void Save(PlayerEconomy economy)
        {
            if (economy == null)
            {
                return;
            }

            var snapshot = economy.Snapshot();
            PlayerPrefs.SetInt(InitializedKey, 1);
            PlayerPrefs.SetInt(CoinsKey, snapshot.Coins);
            PlayerPrefs.SetInt(LivesKey, snapshot.Lives);
            PlayerPrefs.SetString(NextLifeUtcKey, snapshot.NextLifeUtcTicks.ToString());
            PlayerPrefs.SetInt(AutoCompleteKey, snapshot.AutoComplete);
            PlayerPrefs.SetInt(StreakBoostKey, snapshot.StreakBoost);
            PlayerPrefs.SetInt(PyramidShuffleKey, snapshot.PyramidShuffle);
            PlayerPrefs.SetInt(TimeBoostKey, snapshot.TimeBoost);
            PlayerPrefs.Save();
        }

        public static void DeleteAll()
        {
            for (var i = 0; i < AllKeys.Length; i++)
            {
                PlayerPrefs.DeleteKey(AllKeys[i]);
            }

            PlayerPrefs.Save();
        }

        private static long ReadInt64(string key)
        {
            var raw = PlayerPrefs.GetString(key, "0");
            return long.TryParse(raw, out var ticks) ? ticks : 0L;
        }
    }
}

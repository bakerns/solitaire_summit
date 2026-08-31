using NUnit.Framework;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class PlayerProfileRecoveryTests
    {
        [Test]
        public void GarbageJsonIsRejected()
        {
            Assert.IsFalse(PlayerProfiles.TryParse("not-json", out _));
            Assert.IsFalse(PlayerProfiles.TryParse("{}", out _));
            Assert.IsFalse(PlayerProfiles.TryParse("", out _));
            Assert.IsFalse(PlayerProfiles.TryParse("{\"schemaVersion\":1}", out _));
        }

        [Test]
        public void ValidJsonParsesAndKeepsProgress()
        {
            var original = PlayerProfiles.CreateNew();
            original.campaign.highestUnlocked = 9;
            original.economy.coins = 640;
            PlayerProfiles.Clamp(original);
            var json = JsonUtility.ToJson(original);

            Assert.IsTrue(PlayerProfiles.TryParse(json, out var restored));
            Assert.AreEqual(original.installId, restored.installId);
            Assert.AreEqual(9, restored.campaign.highestUnlocked);
            Assert.AreEqual(640, restored.economy.coins);
        }

        [Test]
        public void CorruptPrimaryFallsBackToBackupFile()
        {
            var backup = PlayerProfiles.CreateNew();
            backup.economy.coins = 777;
            PlayerProfiles.Clamp(backup);
            var result = PlayerProfileRecovery.Resolve(
                "{",
                JsonUtility.ToJson(backup),
                "",
                new LegacyPlayerSave());

            Assert.AreEqual(ProfileLoadSource.BackupFile, result.Source);
            Assert.AreEqual(777, result.Profile.economy.coins);
            Assert.AreEqual(backup.installId, result.Profile.installId);
        }

        [Test]
        public void CorruptFilesFallBackToPrefsBackup()
        {
            var prefs = PlayerProfiles.CreateNew();
            prefs.campaign.highestUnlocked = 4;
            PlayerProfiles.Clamp(prefs);
            var result = PlayerProfileRecovery.Resolve(
                "@@@@",
                "{}",
                JsonUtility.ToJson(prefs),
                new LegacyPlayerSave());

            Assert.AreEqual(ProfileLoadSource.PrefsBackup, result.Source);
            Assert.AreEqual(4, result.Profile.campaign.highestUnlocked);
        }

        [Test]
        public void AllBackupsGoneStillMigratesLegacyProgress()
        {
            var result = PlayerProfileRecovery.Resolve(
                "broken",
                "",
                "",
                new LegacyPlayerSave
                {
                    HasCampaign = true,
                    HighestUnlocked = 6
                });

            Assert.AreEqual(ProfileLoadSource.Legacy, result.Source);
            Assert.AreEqual(6, result.Profile.campaign.highestUnlocked);
        }

        [Test]
        public void EmptySourcesCreateAFreshProfile()
        {
            var result = PlayerProfileRecovery.Resolve("", "", "", new LegacyPlayerSave());

            Assert.AreEqual(ProfileLoadSource.New, result.Source);
            Assert.AreEqual(1, result.Profile.campaign.highestUnlocked);
            Assert.AreEqual(1000, result.Profile.economy.coins);
            Assert.IsFalse(string.IsNullOrEmpty(result.Profile.installId));
        }
    }
}

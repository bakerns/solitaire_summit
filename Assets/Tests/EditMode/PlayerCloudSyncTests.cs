using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class PlayerCloudSyncTests
    {
        [Test]
        public void SchemaOneProfileMigratesAuthAndKeepsProgress()
        {
            var json = "{\"schemaVersion\":1,\"installId\":\"abc123def456abc123def456abc123de\",\"campaign\":{\"highestUnlocked\":4,\"selectedLevelId\":4,\"levels\":[]},\"economy\":{\"coins\":800,\"lives\":5}}";

            Assert.IsTrue(PlayerProfiles.TryParse(json, out var profile));
            Assert.AreEqual(PlayerProfile.CurrentSchemaVersion, profile.schemaVersion);
            Assert.IsNotNull(profile.auth);
            Assert.AreEqual(4, profile.campaign.highestUnlocked);
            Assert.AreEqual(800, profile.economy.coins);
            Assert.AreEqual("GUEST", PlayerProfiles.LinkedProviderLabel(profile));
        }

        [Test]
        public void LegacyAuthPrefsMoveOntoTheProfileOnce()
        {
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.ApplyLegacyAuth(profile, "apple", "player-1");

            Assert.AreEqual("apple", profile.auth.linkedProvider);
            Assert.AreEqual("player-1", profile.auth.unityPlayerId);
            Assert.AreEqual("APPLE", PlayerProfiles.LinkedProviderLabel(profile));

            PlayerProfiles.ApplyLegacyAuth(profile, "google", "player-2");
            Assert.AreEqual("apple", profile.auth.linkedProvider);
            Assert.AreEqual("player-1", profile.auth.unityPlayerId);
        }

        [Test]
        public void FreshLocalYieldsToCloudProgressOnLaunch()
        {
            var local = PlayerProfiles.CreateNew();
            var remote = PlayerProfiles.CreateNew();
            remote.campaign.highestUnlocked = 8;
            remote.economy.coins = 1400;
            PlayerProfiles.TouchUpdated(remote, new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc));

            Assert.IsTrue(PlayerProfiles.ShouldRestoreCloud(local, remote, false));
        }

        [Test]
        public void LocalProgressKeepsWinningWhenCloudIsEmpty()
        {
            var local = PlayerProfiles.CreateNew();
            local.campaign.highestUnlocked = 6;
            var remote = PlayerProfiles.CreateNew();

            Assert.IsFalse(PlayerProfiles.ShouldRestoreCloud(local, remote, false));
        }

        [Test]
        public void SigningIntoExistingAccountRestoresTheRicherCloud()
        {
            var local = PlayerProfiles.CreateNew();
            local.campaign.highestUnlocked = 2;
            local.economy.coins = 900;
            var remote = PlayerProfiles.CreateNew();
            remote.campaign.highestUnlocked = 12;
            remote.economy.coins = 400;

            Assert.IsTrue(PlayerProfiles.ShouldRestoreCloud(local, remote, true));
        }

        [Test]
        public void GuestProgressClaimsAnEmptyAppleAccount()
        {
            var local = PlayerProfiles.CreateNew();
            local.campaign.highestUnlocked = 9;
            var remote = PlayerProfiles.CreateNew();

            Assert.IsFalse(PlayerProfiles.ShouldRestoreCloud(local, remote, true));
        }

        [Test]
        public void SameAccountPrefersTheNewerWrite()
        {
            var older = PlayerProfiles.CreateNew();
            older.campaign.highestUnlocked = 5;
            PlayerProfiles.TouchUpdated(older, new DateTime(2026, 8, 20, 10, 0, 0, DateTimeKind.Utc));
            var newer = PlayerProfiles.CreateNew();
            newer.campaign.highestUnlocked = 5;
            PlayerProfiles.TouchUpdated(newer, new DateTime(2026, 8, 20, 11, 0, 0, DateTimeKind.Utc));

            Assert.IsTrue(PlayerProfiles.ShouldRestoreCloud(older, newer, false));
            Assert.IsFalse(PlayerProfiles.ShouldRestoreCloud(newer, older, false));
        }

        [Test]
        public void MissingCloudNeverRestores()
        {
            Assert.IsFalse(PlayerProfiles.ShouldRestoreCloud(PlayerProfiles.CreateNew(), null, true));
        }

        [Test]
        public void FailedCloudSaveStaysQueuedUntilAPushSucceeds()
        {
            var profile = PlayerProfiles.CreateNew();
            Assert.IsFalse(PlayerProfiles.HasPendingCloudSave(profile));

            PlayerProfiles.MarkCloudSavePending(profile);
            Assert.IsTrue(PlayerProfiles.HasPendingCloudSave(profile));

            PlayerProfiles.MarkCloudSaveComplete(profile);
            Assert.IsFalse(PlayerProfiles.HasPendingCloudSave(profile));
        }
    }
}

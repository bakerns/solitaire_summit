using System;
using NUnit.Framework;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class ProfileHubTests
    {
        [Test]
        public void NewProfileSnapshotUsesGuestCardAndDefaultLayout()
        {
            var now = new DateTime(2026, 8, 24, 16, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            profile.identity.joinedUtcTicks = now.Ticks;

            var hub = ProfileHub.Snapshot(profile, now);

            Assert.AreEqual(ProfileHub.DefaultAvatarId, hub.AvatarId);
            Assert.AreEqual(ProfileHub.GeneratedDisplayName(profile.installId), hub.DisplayName);
            Assert.IsFalse(hub.HasCustomDisplayName);
            Assert.AreEqual("August 2026", hub.JoinedMonthLabel);
            Assert.AreEqual("GUEST", hub.AccountLabel);
            Assert.IsTrue(hub.CanEditName);
            Assert.AreEqual(1, hub.CampaignLevel);
            Assert.AreEqual(0, hub.DailyStreak);
            Assert.IsTrue(hub.CanOpenLifetimeStats);
            Assert.IsTrue(hub.Music);
            Assert.IsTrue(hub.Sound);
            Assert.IsTrue(hub.Vibrations);
            Assert.IsTrue(hub.CanSignIn);
            Assert.IsFalse(hub.CanSignOut);
            Assert.IsTrue(hub.CanDeleteAccount);
            Assert.IsTrue(hub.ShowAppleSignIn);
            Assert.IsTrue(hub.ShowGoogleSignIn);
            Assert.IsTrue(hub.ShowHelp);
            Assert.IsTrue(hub.ShowPrivacy);
            Assert.IsTrue(hub.ShowTerms);
            CollectionAssert.AreEqual(ProfileHub.Layout, hub.Sections);
            CollectionAssert.AreEqual(
                new[]
                {
                    ProfileHubSection.PlayerCard,
                    ProfileHubSection.ProgressChips,
                    ProfileHubSection.Settings,
                    ProfileHubSection.AccountActions,
                    ProfileHubSection.Footer
                },
                hub.Sections);
        }

        [Test]
        public void CustomNameAndLinkedAccountChangeThePlayerCard()
        {
            var now = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            profile.identity.joinedUtcTicks = now.Ticks;
            Assert.IsTrue(ProfileHub.TrySetDisplayName(profile, "  Summit Nick "));
            PlayerProfiles.CaptureAuth(profile, "player-1", "apple", "ext-1");

            var hub = ProfileHub.Snapshot(profile, now);

            Assert.AreEqual("Summit Nick", hub.DisplayName);
            Assert.IsTrue(hub.HasCustomDisplayName);
            Assert.AreEqual("March 2026", hub.JoinedMonthLabel);
            Assert.AreEqual("APPLE", hub.AccountLabel);
            Assert.IsFalse(hub.CanSignIn);
            Assert.IsTrue(hub.CanSignOut);
            Assert.IsFalse(hub.ShowAppleSignIn);
            Assert.IsFalse(hub.ShowGoogleSignIn);
        }

        [Test]
        public void InvalidNamesAreRejectedAndEmptyRestoresTheGeneratedName()
        {
            var profile = PlayerProfiles.CreateNew();
            Assert.IsTrue(ProfileHub.TrySetDisplayName(profile, "Nick"));
            Assert.IsFalse(ProfileHub.TrySetDisplayName(profile, "ab"));
            Assert.IsFalse(ProfileHub.TrySetDisplayName(profile, "this-name-is-too-long"));
            Assert.IsFalse(ProfileHub.TrySetDisplayName(profile, "Nick!"));
            Assert.AreEqual("Nick", profile.identity.displayName);

            Assert.IsTrue(ProfileHub.TrySetDisplayName(profile, "   "));
            var hub = ProfileHub.Snapshot(profile);
            Assert.IsFalse(hub.HasCustomDisplayName);
            Assert.AreEqual(ProfileHub.GeneratedDisplayName(profile.installId), hub.DisplayName);
        }

        [Test]
        public void ProgressChipsReadCampaignLevelAndDailyStreak()
        {
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.ApplyCampaignResult(profile, 1, 1200, 1000);
            profile.daily.streakCount = 6;

            var hub = ProfileHub.Snapshot(profile);
            Assert.AreEqual(2, hub.CampaignLevel);
            Assert.AreEqual(6, hub.DailyStreak);
        }

        [Test]
        public void SettingsTogglesPersistOnTheProfile()
        {
            var profile = PlayerProfiles.CreateNew();
            ProfileHub.SetMusic(profile, false);
            ProfileHub.SetSound(profile, false);
            ProfileHub.SetVibrations(profile, false);

            var hub = ProfileHub.Snapshot(profile);
            Assert.IsFalse(hub.Music);
            Assert.IsFalse(hub.Sound);
            Assert.IsFalse(hub.Vibrations);
            Assert.IsFalse(profile.settings.music);
            Assert.IsFalse(profile.settings.sound);
            Assert.IsFalse(profile.settings.vibrations);
        }

        [Test]
        public void MissingIdentityJsonBackfillsJoinDateAndDefaultAvatar()
        {
            var json = "{\"schemaVersion\":3,\"installId\":\"abc123def456abc123def456abc123de\",\"campaign\":{\"highestUnlocked\":4,\"selectedLevelId\":4,\"levels\":[]}}";
            Assert.IsTrue(PlayerProfiles.TryParse(json, out var profile));
            Assert.AreEqual(PlayerProfile.CurrentSchemaVersion, profile.schemaVersion);
            Assert.IsNotNull(profile.identity);

            var now = new DateTime(2026, 1, 15, 8, 0, 0, DateTimeKind.Utc);
            var hub = ProfileHub.Snapshot(profile, now);
            Assert.AreEqual(ProfileHub.DefaultAvatarId, hub.AvatarId);
            Assert.AreEqual("January 2026", hub.JoinedMonthLabel);
            Assert.AreEqual(ProfileHub.GeneratedDisplayName(profile.installId), hub.DisplayName);
            Assert.AreEqual(4, hub.CampaignLevel);
        }

        [Test]
        public void IdentitySurvivesJsonRoundTrip()
        {
            var now = new DateTime(2026, 8, 24, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            profile.identity.joinedUtcTicks = now.Ticks;
            Assert.IsTrue(ProfileHub.TrySetDisplayName(profile, "Alpine"));
            ProfileHub.SetMusic(profile, false);

            Assert.IsTrue(PlayerProfiles.TryParse(JsonUtility.ToJson(profile), out var restored));
            var hub = ProfileHub.Snapshot(restored, now);
            Assert.AreEqual("Alpine", hub.DisplayName);
            Assert.AreEqual("August 2026", hub.JoinedMonthLabel);
            Assert.IsFalse(hub.Music);
        }

        [Test]
        public void GeneratedNameIsStableForTheSameInstallId()
        {
            const string installId = "abc123def456abc123def456abc123de";
            Assert.AreEqual("Climber 23DE", ProfileHub.GeneratedDisplayName(installId));
            Assert.AreEqual(ProfileHub.GeneratedDisplayName(installId), ProfileHub.GeneratedDisplayName(installId));
            Assert.AreEqual("Climber 0000", ProfileHub.GeneratedDisplayName(""));
        }

        [Test]
        public void ChipsAndMonogramFormatForThePlayerCard()
        {
            Assert.AreEqual("LEVEL 4", ProfileHub.FormatLevelChip(4));
            Assert.AreEqual("STREAK 6", ProfileHub.FormatStreakChip(6));
            Assert.AreEqual("C", ProfileHub.FormatMonogram("Climber 23DE"));
            Assert.AreEqual("S", ProfileHub.FormatMonogram("Summit Nick"));
            Assert.AreEqual("P", ProfileHub.FormatMonogram(""));
        }
    }
}

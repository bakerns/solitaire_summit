using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class PlayerProfileTests
    {
        [Test]
        public void NewProfileStartsWithDefaultEconomyAndLevelOne()
        {
            var profile = PlayerProfiles.CreateNew();

            Assert.AreEqual(PlayerProfile.CurrentSchemaVersion, profile.schemaVersion);
            Assert.IsFalse(string.IsNullOrEmpty(profile.installId));
            Assert.AreEqual(1, profile.campaign.highestUnlocked);
            Assert.AreEqual(1, profile.campaign.selectedLevelId);
            Assert.AreEqual(1000, profile.economy.coins);
            Assert.AreEqual(5, profile.economy.lives);
            Assert.AreEqual(1, profile.economy.autoComplete);
            Assert.IsFalse(profile.flags.tutorialComplete);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
            Assert.IsFalse(profile.flags.seenStuckBoosterPrompt);
            Assert.IsFalse(profile.flags.seenTimeoutContinuePrompt);
            Assert.IsFalse(profile.flags.seenRatePrompt);
            Assert.IsFalse(profile.flags.seenHomeCoach);
            Assert.IsFalse(profile.flags.seenShopIntro);
            Assert.AreEqual(0, profile.rewards.firstClearCoinClaimedLevelIds.Length);
            Assert.AreEqual(0, profile.rewards.claimedRewardIds.Length);
            Assert.AreEqual("GUEST", PlayerProfiles.LinkedProviderLabel(profile));
            Assert.IsNotNull(profile.lifetime);
            Assert.AreEqual(0, profile.lifetime.gamesPlayed);
            Assert.IsNotNull(profile.identity);
            Assert.Greater(profile.identity.joinedUtcTicks, 0);
            Assert.AreEqual("", profile.identity.displayName);
            Assert.AreEqual(ProfileHub.DefaultAvatarId, profile.identity.avatarId);
            Assert.IsNotNull(profile.missions);
            Assert.AreEqual(-1, profile.missions.windowId);
            Assert.IsFalse(PlayerProfiles.HasProgress(profile));
            Assert.IsFalse(PlayerProfiles.HasPendingCloudSave(profile));
        }

        [Test]
        public void LegacyImportCopiesCampaignDailySettingsAndEconomy()
        {
            var legacy = new LegacyPlayerSave
            {
                HasSettings = true,
                Music = false,
                Sound = true,
                Vibrations = false,
                HasCampaign = true,
                HighestUnlocked = 12,
                Levels = new[]
                {
                    new LevelProgressData { levelId = 3, bestScore = 1400, lastSeed = 77 }
                },
                StreakCount = 4,
                StreakLastDateKey = "2026-08-19",
                DailyPlayedDateKey = "2026-08-20",
                HasEconomy = true,
                Economy = new EconomySaveData
                {
                    coins = 800,
                    lives = 3,
                    nextLifeUtcTicks = 123,
                    autoComplete = 2,
                    streakBoost = 0,
                    pyramidShuffle = 1,
                    timeBoost = 4
                }
            };

            var profile = PlayerProfiles.FromLegacy(legacy);

            Assert.IsFalse(profile.settings.music);
            Assert.IsTrue(profile.settings.sound);
            Assert.IsFalse(profile.settings.vibrations);
            Assert.AreEqual(12, profile.campaign.highestUnlocked);
            Assert.AreEqual(12, profile.campaign.selectedLevelId);
            Assert.AreEqual(1400, PlayerProfiles.GetBestScore(profile, 3));
            Assert.AreEqual(77, PlayerProfiles.GetLastSeed(profile, 3));
            Assert.AreEqual(4, profile.daily.streakCount);
            Assert.AreEqual("2026-08-19", profile.daily.streakLastDateKey);
            Assert.AreEqual("2026-08-20", profile.daily.playedDateKey);
            Assert.AreEqual(800, profile.economy.coins);
            Assert.AreEqual(3, profile.economy.lives);
            Assert.AreEqual(123, profile.economy.nextLifeUtcTicks);
            Assert.AreEqual(2, profile.economy.autoComplete);
            Assert.AreEqual(0, profile.economy.streakBoost);
            Assert.AreEqual(4, profile.economy.timeBoost);
        }

        [Test]
        public void LegacyImportInfersHighestUnlockedFromLevelRecords()
        {
            var profile = PlayerProfiles.FromLegacy(new LegacyPlayerSave
            {
                Levels = new[]
                {
                    new LevelProgressData { levelId = 5, bestScore = 900, lastSeed = 11 }
                }
            });

            Assert.AreEqual(5, profile.campaign.highestUnlocked);
            Assert.AreEqual(5, profile.campaign.selectedLevelId);
            Assert.AreEqual(900, PlayerProfiles.GetBestScore(profile, 5));
        }

        [Test]
        public void EmptyLegacySaveCreatesAFreshProfile()
        {
            var profile = PlayerProfiles.FromLegacy(new LegacyPlayerSave());

            Assert.AreEqual(1, profile.campaign.highestUnlocked);
            Assert.AreEqual(1000, profile.economy.coins);
            Assert.IsTrue(profile.settings.music);
        }

        [Test]
        public void CampaignResultPersistsBestScoreUnlockAndSelectedLevel()
        {
            var profile = PlayerProfiles.CreateNew();
            var update = PlayerProfiles.ApplyCampaignResult(profile, 1, 1200, 1000);

            Assert.IsTrue(update.UnlockedNext);
            Assert.AreEqual(2, profile.campaign.highestUnlocked);
            Assert.AreEqual(2, profile.campaign.selectedLevelId);
            Assert.AreEqual(1200, PlayerProfiles.GetBestScore(profile, 1));
        }

        [Test]
        public void SelectedLevelAlwaysMatchesTheCurrentUnlock()
        {
            var profile = PlayerProfiles.CreateNew();
            profile.campaign.highestUnlocked = 8;
            profile.campaign.selectedLevelId = 2;
            PlayerProfiles.SetSelectedLevel(profile, 9);

            Assert.AreEqual(8, profile.campaign.highestUnlocked);
            Assert.AreEqual(8, profile.campaign.selectedLevelId);
        }

        [Test]
        public void AbandonedCampaignRoundSpendsALifeAndClearsTheFlag()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            PlayerProfiles.SetCampaignRoundInProgress(profile, true);

            Assert.IsTrue(PlayerProfiles.ConsumeAbandonedCampaignRound(profile, economy, now));
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
            Assert.AreEqual(4, economy.Lives);
            Assert.IsFalse(PlayerProfiles.ConsumeAbandonedCampaignRound(profile, economy, now));
            Assert.AreEqual(4, economy.Lives);
        }

        [Test]
        public void FirstClearCoinFlagsStayEmptyUntilClaimed()
        {
            var profile = PlayerProfiles.CreateNew();

            Assert.IsFalse(PlayerProfiles.HasClaimedFirstClearCoins(profile, 1));
            PlayerProfiles.MarkFirstClearCoinsClaimed(profile, 1);
            Assert.IsTrue(PlayerProfiles.HasClaimedFirstClearCoins(profile, 1));
            PlayerProfiles.MarkFirstClearCoinsClaimed(profile, 1);
            Assert.AreEqual(1, profile.rewards.firstClearCoinClaimedLevelIds.Length);
        }

        [Test]
        public void EconomyRoundTripPreservesRegenTicks()
        {
            var now = new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc);
            var economy = PlayerEconomy.CreateNew();
            Assert.IsTrue(economy.TrySpendLife(now));
            var profile = PlayerProfiles.CreateNew();
            PlayerProfiles.CaptureEconomy(profile, economy);

            var restored = PlayerProfiles.HydrateEconomy(profile);
            Assert.AreEqual(4, restored.Lives);
            Assert.AreEqual(now.AddMinutes(20), restored.NextLifeUtc);
        }
    }
}

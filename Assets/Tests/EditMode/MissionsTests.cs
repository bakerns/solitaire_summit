using System;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class MissionsTests
    {
        [Test]
        public void FortyEightHourWindowsAreStableThenAdvance()
        {
            var start = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(0, MissionWindowSchedule.WindowId(start));
            Assert.AreEqual(0, MissionWindowSchedule.WindowId(start.AddHours(47)));
            Assert.AreEqual(1, MissionWindowSchedule.WindowId(start.AddHours(48)));
            Assert.AreEqual("47:00:00", MissionWindowSchedule.FormatRemaining(TimeSpan.FromHours(47)));
            Assert.AreEqual(start.AddHours(48), MissionWindowSchedule.WindowAt(start).EndUtc);
        }

        [Test]
        public void RewardAmountShowsTheHeadlineGrant()
        {
            Assert.AreEqual("250", MissionCatalog.FormatRewardAmount(new MissionReward(250, 0, BoosterKind.AutoComplete, 0)));
            Assert.AreEqual("1", MissionCatalog.FormatRewardAmount(new MissionReward(80, 1, BoosterKind.AutoComplete, 0)));
            Assert.AreEqual("x2", MissionCatalog.FormatRewardAmount(new MissionReward(400, 0, BoosterKind.TimeBoost, 2)));
        }

        [Test]
        public void CatalogFreezesFourUniqueKindsForAWindow()
        {
            var first = MissionCatalog.Create(12, 1);
            var again = MissionCatalog.Create(12, 1);
            Assert.AreEqual(4, first.Length);
            var seen = new bool[8];
            for (var i = 0; i < first.Length; i++)
            {
                Assert.AreEqual(first[i].Kind, again[i].Kind);
                Assert.AreEqual(first[i].Threshold, again[i].Threshold);
                Assert.AreEqual(first[i].Reward.Coins, again[i].Reward.Coins);
                Assert.IsFalse(seen[(int)first[i].Kind]);
                seen[(int)first[i].Kind] = true;
                Assert.Greater(first[i].Threshold, 0);
                Assert.Greater(first[i].Reward.Coins, 0);
            }
        }

        [Test]
        public void ScoringTracksPeakStreakMatchCountAndRedraws()
        {
            var scoring = new ScoringSystem(ScoringRules.Default);
            scoring.AwardStreakEvent();
            scoring.AwardStreakEvent();
            scoring.AwardStreakEvent();
            scoring.ResetStreak();
            scoring.AwardStreakEvent();
            scoring.NoteRedraw();

            Assert.AreEqual(3, scoring.State.PeakStreak);
            Assert.AreEqual(4, scoring.State.MatchCount);
            Assert.AreEqual(1, scoring.State.Streak);
            Assert.AreEqual(1, scoring.State.RedrawCount);
        }

        [Test]
        public void ACampaignClearCreditsTheActiveTierAndUnlocksTheNext()
        {
            var now = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            ForceTier(profile, now, 0, MissionKind.ScoreInRound, 1000, coins: 120);
            ForceTier(profile, now, 1, MissionKind.ClearCount, 1, coins: 180);

            Missions.ApplyRound(
                profile,
                now,
                new MissionRoundStats(RoundMode.Campaign, RoundEndReason.Complete, 2400, 1000, 40, 80, 4, 8, 0),
                1);

            var board = Missions.ReadBoard(profile, now, 1);
            Assert.IsTrue(board.Tiers[0].Complete);
            Assert.IsTrue(board.Tiers[0].Claimable);
            Assert.IsFalse(board.Tiers[0].Locked);
            Assert.IsFalse(board.Tiers[1].Locked);
            Assert.IsTrue(board.Tiers[1].Complete);
            Assert.AreEqual(2, board.ClaimableCount);
        }

        [Test]
        public void IncompleteTiersStayLockedAndTutorialRoundsDoNotCount()
        {
            var now = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            ForceTier(profile, now, 0, MissionKind.ScoreInRound, 5000, coins: 100);
            ForceTier(profile, now, 1, MissionKind.PeakStreak, 5, coins: 150);

            Missions.ApplyRound(
                profile,
                now,
                new MissionRoundStats(RoundMode.Tutorial, RoundEndReason.Complete, 9000, 1000, 20, 100, 8, 12, 0),
                1);
            Missions.ApplyRound(
                profile,
                now,
                new MissionRoundStats(RoundMode.Campaign, RoundEndReason.Time, 800, 1000, 120, 0, 2, 3, 1),
                1);

            var board = Missions.ReadBoard(profile, now, 1);
            Assert.IsFalse(board.Tiers[0].Complete);
            Assert.AreEqual(800, board.Tiers[0].Progress);
            Assert.IsTrue(board.Tiers[1].Locked);
            Assert.AreEqual(0, board.ClaimableCount);
        }

        [Test]
        public void ClaimPaysOnceAndANewWindowDropsUnclaimedProgress()
        {
            var now = new DateTime(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            ForceTier(profile, now, 0, MissionKind.ScoreInRound, 500, coins: 175);
            Missions.ApplyRound(
                profile,
                now,
                new MissionRoundStats(RoundMode.Daily, RoundEndReason.Complete, 900, 700, 50, 40, 3, 5, 0),
                1);

            var first = Missions.TryClaim(profile, economy, 0, now, 1);
            Assert.IsTrue(first.Success);
            Assert.AreEqual(175, first.Coins);
            Assert.AreEqual(1175, economy.Coins);

            var second = Missions.TryClaim(profile, economy, 0, now, 1);
            Assert.AreEqual(MissionClaimFailure.AlreadyClaimed, second.Failure);
            Assert.AreEqual(1175, economy.Coins);

            var nextWindow = now.AddHours(48);
            var rolled = Missions.ReadBoard(profile, nextWindow, 1);
            Assert.AreNotEqual(MissionWindowSchedule.WindowId(now), rolled.Window.Id);
            Assert.IsFalse(rolled.Tiers[0].Complete);
            Assert.AreEqual(0, rolled.ClaimableCount);
        }

        [Test]
        public void RoundSettlementAppliesMissionStatsForCampaign()
        {
            var now = new DateTime(2026, 4, 1, 8, 0, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            ForceTier(profile, now, 0, MissionKind.PeakStreak, 2, coins: 90);

            RoundSettlement.Apply(
                profile,
                economy,
                RoundModePolicy.Campaign,
                RoundEndReason.Complete,
                1,
                1200,
                1000,
                now,
                null,
                30,
                120,
                new MissionRoundStats(RoundMode.Campaign, RoundEndReason.Complete, 1200, 1000, 90, 30, 4, 6, 0));

            Assert.IsTrue(Missions.ReadBoard(profile, now, 1).Tiers[0].Complete);
        }

        private static void ForceTier(
            PlayerProfile profile,
            DateTime utcNow,
            int index,
            MissionKind kind,
            int threshold,
            int coins)
        {
            Missions.EnsureWindow(profile, utcNow, 1);
            var tier = profile.missions.tiers[index];
            tier.kind = (int)kind;
            tier.threshold = threshold;
            tier.progress = 0;
            tier.coins = coins;
            tier.lives = 0;
            tier.boosterCount = 0;
            tier.complete = false;
            tier.claimed = false;
        }
    }
}

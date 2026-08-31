using System;
using NUnit.Framework;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class TutorialFlowTests
    {
        [TearDown]
        public void ResetCatalogs()
        {
            EconomyCatalog.SetActive(null);
            TutorialScript.SetActive(null);
        }

        [Test]
        public void DefaultScriptTeachesRulesScoringAndAGuidedBoard()
        {
            var script = TutorialScript.CreateDefault();
            Assert.IsTrue(script.IsValid());
            Assert.AreEqual(10, script.steps.Length);
            Assert.AreEqual("welcome.objective", script.steps[0].id);
            Assert.AreEqual(TutorialAction.Match, script.StepAt(2).requiredAction);
            Assert.AreEqual(TutorialAction.ClearComplete, script.StepAt(4).requiredAction);
            Assert.AreEqual(TutorialAction.Draw, script.StepAt(6).requiredAction);
            Assert.AreEqual("tips.score", script.StepAt(8).id);
            Assert.AreEqual("done", script.StepAt(9).id);

            var round = script.CreateRound();
            Assert.IsTrue(round.HasLegalMatch());
            Assert.IsTrue(round.CanMatch(2, 3));
            Assert.IsTrue(round.IsBlocked(1));
            Assert.IsTrue(round.Match(2, 3).Success);
            Assert.IsFalse(round.IsBlocked(1));
            Assert.IsTrue(round.ClearComplete(1).Success);
            Assert.IsTrue(round.Draw().Success);
        }

        [Test]
        public void SessionOnlyAdvancesOnTheRequiredAction()
        {
            var session = new TutorialSession(TutorialScript.CreateDefault());

            Assert.AreEqual("welcome.objective", session.Current.id);
            Assert.IsFalse(session.TryRecord(TutorialAction.Match, 2, 3));
            Assert.IsTrue(session.TryAcknowledge());
            Assert.IsTrue(session.TryAcknowledge());
            Assert.AreEqual("play.match", session.Current.id);
            Assert.IsFalse(session.TryRecord(TutorialAction.Draw));
            Assert.IsFalse(session.TryRecord(TutorialAction.Match, 1, 3));
            Assert.IsTrue(session.TryRecord(TutorialAction.Match, 3, 2));
            Assert.AreEqual("rules.complete", session.Current.id);
        }

        [Test]
        public void NewPlayersAreOfferedTutorialThenPaidOnceOnFinish()
        {
            var now = new DateTime(2026, 8, 21, 12, 30, 0, DateTimeKind.Utc);
            var profile = PlayerProfiles.CreateNew();
            var economy = PlayerProfiles.HydrateEconomy(profile);
            Assert.IsTrue(TutorialFlow.ShouldOffer(profile));

            var began = TutorialFlow.TryBegin(profile, economy, now);
            Assert.IsTrue(began.Allowed);
            Assert.AreEqual(RoundMode.Tutorial, began.Start.Session.Mode);
            Assert.IsFalse(profile.flags.campaignRoundInProgress);
            Assert.AreEqual(5, economy.Lives);

            var first = TutorialFlow.Complete(profile, economy);
            Assert.IsTrue(first.Completed);
            Assert.IsFalse(first.AlreadyComplete);
            Assert.AreEqual(200, first.CoinsGranted);
            Assert.IsTrue(profile.flags.tutorialComplete);
            Assert.IsFalse(TutorialFlow.ShouldOffer(profile));
            Assert.AreEqual(1200, economy.Coins);

            var second = TutorialFlow.Skip(profile, economy);
            Assert.IsTrue(second.AlreadyComplete);
            Assert.AreEqual(0, second.CoinsGranted);
            Assert.AreEqual(1200, economy.Coins);
        }

        [Test]
        public void ShippedTutorialJsonParses()
        {
            var json = Resources.Load<TextAsset>("Solivere/data/tutorial_script");
            Assert.IsNotNull(json);
            Assert.IsTrue(TutorialScript.TryParse(json.text, out var parsed));
            Assert.AreEqual(TutorialScript.CreateDefault().steps.Length, parsed.steps.Length);
            Assert.AreEqual("play.match", parsed.StepAt(2).id);
            Assert.AreEqual(2, parsed.StepAt(2).requiredTileId);
        }
    }
}

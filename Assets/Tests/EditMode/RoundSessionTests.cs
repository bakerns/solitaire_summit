using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class RoundSessionTests
    {
        [Test]
        public void NewSessionStartsOpenWithNoBoostersUsed()
        {
            var session = new RoundSession(RoundMode.Campaign);

            Assert.IsTrue(session.IsOpen);
            Assert.IsFalse(session.SeenStuckOffer);
            Assert.IsFalse(session.SeenTimeoutOffer);
            Assert.AreEqual(0, session.TimesUsed(BoosterKind.TimeBoost));
            Assert.IsFalse(session.StreakBoostActive);
        }

        [Test]
        public void StreakBoostCanBeUsedOnceAndStaysActive()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateStandard(1);

            var first = session.TryUse(BoosterKind.StreakBoost, economy, round);
            Assert.IsTrue(first.Success);
            Assert.IsTrue(session.StreakBoostActive);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.StreakBoost));
            Assert.AreEqual(25, round.Scoring.StreakBoostPercent);

            var second = session.TryUse(BoosterKind.StreakBoost, economy, round);
            Assert.IsFalse(second.Success);
        }

        [Test]
        public void TimeBoostCanBeUsedOnlyOncePerPuzzle()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            economy.GrantBooster(BoosterKind.TimeBoost);
            var round = GameRound.CreateStandard(1);

            Assert.IsTrue(session.TryUse(BoosterKind.TimeBoost, economy, round).Success);
            Assert.IsFalse(session.CanApply(BoosterKind.TimeBoost, round));
            Assert.IsFalse(session.TryUse(BoosterKind.TimeBoost, economy, round).Success);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.TimeBoost));
        }

        [Test]
        public void PyramidShuffleCanBeUsedOnlyOncePerPuzzle()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            economy.GrantBooster(BoosterKind.PyramidShuffle);
            var round = GameRound.CreateStandard(1);

            Assert.IsTrue(session.TryUse(BoosterKind.PyramidShuffle, economy, round).Success);
            Assert.IsFalse(session.CanApply(BoosterKind.PyramidShuffle, round));
            Assert.IsFalse(session.TryUse(BoosterKind.PyramidShuffle, economy, round).Success);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.PyramidShuffle));
        }

        [Test]
        public void AutoCompleteCanBeUsedOnlyOncePerPuzzle()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            economy.GrantBooster(BoosterKind.AutoComplete);
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 1,
                    DrawCount = 1,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[]
                {
                    new TileDef("spade", TileState.Left),
                    new TileDef("club", TileState.Left),
                    new TileDef("heart", TileState.Left),
                    new TileDef("spade", TileState.Right)
                });
            Assert.IsTrue(round.Draw().Success);

            Assert.IsTrue(session.TryUse(BoosterKind.AutoComplete, economy, round, 1).Success);
            Assert.AreEqual(1, session.TimesUsed(BoosterKind.AutoComplete));
            Assert.IsFalse(session.CanApply(BoosterKind.AutoComplete, round));
            Assert.IsFalse(session.TryUse(BoosterKind.AutoComplete, economy, round).Success);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.AutoComplete));
        }

        [Test]
        public void TimeBoostAddsCatalogSeconds()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateStandard(1);
            var before = round.RemainingSeconds;

            var result = session.TryUse(BoosterKind.TimeBoost, economy, round);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(30, result.SecondsAdded);
            Assert.AreEqual(before + 30, round.RemainingSeconds, 0.001);
            Assert.AreEqual(1, session.TimesUsed(BoosterKind.TimeBoost));
        }

        [Test]
        public void AutoCompleteConsumesABoosterAndRemovesAMatch()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 1,
                    DrawCount = 1,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[]
                {
                    new TileDef("spade", TileState.Left),
                    new TileDef("club", TileState.Left),
                    new TileDef("heart", TileState.Left),
                    new TileDef("spade", TileState.Right)
                });
            Assert.IsTrue(round.Draw().Success);

            var result = session.TryUse(BoosterKind.AutoComplete, economy, round, 1);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(round.GetTile(1).IsRemoved);
            Assert.IsTrue(round.GetTile(4).IsRemoved);
            Assert.AreEqual(0, economy.GetBoosterCount(BoosterKind.AutoComplete));
        }

        [Test]
        public void StuckOfferIsOncePerRoundWhenOutOfMoves()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 0,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[] { new TileDef("spade", TileState.Left) });

            Assert.IsTrue(session.ShouldOfferStuckHelp(economy, round));
            session.MarkStuckOfferShown();
            Assert.IsFalse(session.ShouldOfferStuckHelp(economy, round));
        }

        [Test]
        public void TimeoutOfferIsOnceWhenTheClockIsAtZero()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateStandard(1);
            round.SetRemainingSeconds(0);

            Assert.IsTrue(session.ShouldOfferTimeoutContinue(economy, round));
            session.MarkTimeoutOfferShown();
            Assert.IsFalse(session.ShouldOfferTimeoutContinue(economy, round));
        }

        [Test]
        public void CanApplyDoesNotRequireOwningTheBooster()
        {
            var session = new RoundSession(RoundMode.Campaign);
            var economy = PlayerEconomy.CreateNew();
            Assert.IsTrue(economy.TryConsumeBooster(BoosterKind.TimeBoost));
            var round = GameRound.CreateStandard(1);

            Assert.IsTrue(session.CanApply(BoosterKind.TimeBoost, round));
            Assert.IsFalse(session.CanUse(BoosterKind.TimeBoost, economy, round));
        }

        [Test]
        public void ClosedSessionCannotUseBoosters()
        {
            var session = new RoundSession(RoundMode.Daily);
            var economy = PlayerEconomy.CreateNew();
            var round = GameRound.CreateStandard(1);
            session.Close();

            Assert.IsFalse(session.IsOpen);
            Assert.IsFalse(session.TryUse(BoosterKind.TimeBoost, economy, round).Success);
            Assert.AreEqual(1, economy.GetBoosterCount(BoosterKind.TimeBoost));
        }
    }
}

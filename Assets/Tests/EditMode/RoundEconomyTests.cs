using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class RoundEconomyTests
    {
        [Test]
        public void OutOfMovesWhenNoMatchAndNothingLeftToDraw()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 0,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[] { new TileDef("spade", TileState.Left) });

            Assert.IsFalse(round.HasLegalMatch());
            Assert.IsFalse(round.CanDrawNow());
            Assert.IsTrue(round.IsOutOfMoves());
        }

        [Test]
        public void DrawStillAvailableIsNotOutOfMoves()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 1,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[]
                {
                    new TileDef("spade", TileState.Left),
                    new TileDef("heart", TileState.Right)
                });

            Assert.IsFalse(round.HasLegalMatch());
            Assert.IsTrue(round.CanDrawNow());
            Assert.IsFalse(round.IsOutOfMoves());
        }

        [Test]
        public void AutoCompletePrefersWasteOverPyramid()
        {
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
            var partner = round.FindAutoCompletePartner(1);
            Assert.AreEqual(4, partner);
            Assert.IsTrue(round.UseAutoComplete(1).Success);
            Assert.IsTrue(round.GetTile(1).IsRemoved);
            Assert.IsTrue(round.GetTile(4).IsRemoved);
            Assert.IsFalse(round.GetTile(2).IsRemoved);
        }

        [Test]
        public void StreakBoostRaisesTheStreakBonusOnly()
        {
            var scoring = new ScoringSystem(ScoringRules.Default)
            {
                StreakBoostPercent = 25
            };
            Assert.AreEqual(50, scoring.AwardStreakEvent());
            Assert.AreEqual(112, scoring.AwardStreakEvent());
        }

        [Test]
        public void TimeBoostAddsSecondsWhileTheRoundIsLive()
        {
            var round = GameRound.CreateStandard(1);
            var before = round.RemainingSeconds;
            round.AddRemainingSeconds(30);
            Assert.AreEqual(before + 30, round.RemainingSeconds, 0.001);
        }

        [Test]
        public void ShuffleKeepsRemainingTileCountAndLocationsFilled()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 2,
                    CompleteTileCount = 0,
                    IncludeCompleteTiles = false
                },
                new[]
                {
                    new TileDef("spade", TileState.Left),
                    new TileDef("club", TileState.Left),
                    new TileDef("heart", TileState.Left),
                    new TileDef("diamond", TileState.Right),
                    new TileDef("star", TileState.Right)
                });

            var occupiedSlots = OccupiedBoardCount(round);
            var stock = round.StockPile.Count;
            Assert.IsTrue(round.ShuffleRemaining(99).Success);
            Assert.AreEqual(occupiedSlots, OccupiedBoardCount(round));
            Assert.AreEqual(stock, round.StockPile.Count);
            Assert.AreEqual(5, round.CountRemainingNonRemovedTiles());
        }

        private static int OccupiedBoardCount(GameRound round)
        {
            var count = 0;
            for (var i = 0; i < round.BoardTiles.Count; i++)
            {
                if (round.BoardTiles[i] != 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}

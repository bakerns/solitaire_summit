using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SolitaireSummit.Core;
using SolitaireSummit.UnityView.Prototype;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class CoreRulesTests
    {
#if UNITY_EDITOR
        [Test]
        public void SummitTileBodyStaysCrispInEditorAndMobileImports()
        {
            const string path = "Assets/Resources/SolitaireSummit/tile_body/summit_ivory_tile_base.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;

            Assert.NotNull(importer, "Missing Summit tile body importer at " + path);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.IsTrue(importer.alphaIsTransparency);
            Assert.AreEqual(UnityEngine.FilterMode.Bilinear, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);

            AssertPlatform(importer, "DefaultTexturePlatform");
            AssertPlatform(importer, "Standalone");
            AssertPlatform(importer, "iPhone");
            AssertPlatform(importer, "Android");
        }

        [Test]
        public void UnityVectorShapeAssetsAreAvailable()
        {
            const string path = "Assets/Resources/SolitaireSummit/unity_vector_shapes/diamond_left_replica.svg";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            Assert.NotNull(sprite, "Missing UnityVector shape sprite at " + path);
        }
#endif

        [Test]
        public void DeckBuilderMatchesLuaMirrorForKnownSeed()
        {
            var deck = DeckBuilder.BuildDeck(598470533);
            var firstTwelve = deck.Take(12).Select(tile => $"{tile.ShapeType}:{StateName(tile.State)}").ToArray();

            CollectionAssert.AreEqual(new[]
            {
                "club:right",
                "fleur:left",
                "fleur:left",
                "fleur:right",
                "star:left",
                "diamond:right",
                "diamond:left",
                "star:right",
                "club:left",
                "diamond:complete",
                "star:left",
                "club:left"
            }, firstTwelve);
            Assert.AreEqual(4, deck.Count(tile => tile.State == TileState.Complete));
            Assert.AreEqual(52, deck.Count);
        }

        [Test]
        public void PyramidLayoutComputesCoveringSlotsLikeLua()
        {
            var layout = BoardLayout.Pyramid(1, 2, 3);

            Assert.AreEqual(6, layout.TotalTiles);
            CollectionAssert.AreEqual(new[] { 1, 2 }, layout.CoveredBySlots[0]);
            CollectionAssert.AreEqual(new[] { 3, 4 }, layout.CoveredBySlots[1]);
            CollectionAssert.AreEqual(new[] { 4, 5 }, layout.CoveredBySlots[2]);
            CollectionAssert.IsEmpty(layout.CoveredBySlots[5]);
            Assert.AreEqual((2, 1), layout.RowCol(4));
        }

        [Test]
        public void DrawMovesTopOfStockToWasteAndRecycleRestoresStockOrder()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 3,
                    DrawCount = 3,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Right),
                    ("club", TileState.Right),
                    ("diamond", TileState.Left),
                    ("heart", TileState.Right)));

            Assert.IsTrue(round.Draw().Success);
            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, round.WastePile);
            Assert.AreEqual(2, round.TopWasteTileId);
            Assert.IsTrue(round.IsBlocked(4));
            Assert.IsFalse(round.IsBlocked(2));

            Assert.IsTrue(round.Draw().Success);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, round.StockPile);
            CollectionAssert.IsEmpty(round.WastePile);
        }

        [Test]
        public void StandardRoundStartsWithTwentyEightPyramidTilesAndTwentyFourDrawTiles()
        {
            var round = GameRound.CreateStandard(1);
            var pyramidTiles = round.Tiles.Where(tile => tile.BoardSlot.HasValue).ToList();
            var drawPileTiles = round.Tiles.Where(tile => tile.InDrawPile).ToList();

            Assert.IsTrue(round.ValidateState().IsValid, round.ValidateState().ToString());
            Assert.AreEqual(28, round.Board.TotalTiles);
            Assert.AreEqual(28, round.BoardTiles.Count(tileId => tileId != 0));
            Assert.AreEqual(28, pyramidTiles.Count);
            Assert.AreEqual(24, round.StockPile.Count);
            Assert.AreEqual(24, drawPileTiles.Count);
            Assert.AreEqual(52, round.Tiles.Count);
            Assert.AreEqual(28, round.Tiles.Count(tile => round.GetTileZone(tile.Id) == TileZone.Board));
            Assert.AreEqual(24, round.Tiles.Count(tile => round.GetTileZone(tile.Id) == TileZone.Stock));
            CollectionAssert.IsEmpty(round.WastePile);
            Assert.IsFalse(round.HoldTileId.HasValue);
            Assert.IsTrue(pyramidTiles.All(tile => !tile.InDrawPile && !tile.InHold && !tile.IsRemoved));
            Assert.IsTrue(drawPileTiles.All(tile => !tile.BoardSlot.HasValue && !tile.InHold && !tile.IsRemoved));
        }

        [Test]
        public void TileZonesStayValidAcrossDrawHoldMatchAndUndo()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 4,
                    DrawCount = 3,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Complete),
                    ("club", TileState.Right),
                    ("diamond", TileState.Left),
                    ("fleur", TileState.Right),
                    ("star", TileState.Left)));

            AssertValidRound(round);
            Assert.AreEqual(TileZone.Board, round.GetTileZone(1));
            Assert.AreEqual(TileZone.Stock, round.GetTileZone(4));

            Assert.IsTrue(round.Draw().Success);
            AssertValidRound(round);
            CollectionAssert.AreEqual(new[] { 7, 6, 5 }, round.WastePile);
            Assert.AreEqual(TileZone.Stock, round.GetTileZone(4));
            Assert.AreEqual(TileZone.WasteVisible, round.GetTileZone(5));
            Assert.AreEqual(TileZone.WasteVisible, round.GetTileZone(6));
            Assert.AreEqual(TileZone.WasteVisible, round.GetTileZone(7));

            Assert.IsTrue(round.Draw().Success);
            AssertValidRound(round);
            CollectionAssert.AreEqual(new[] { 7, 6, 5, 4 }, round.WastePile);
            Assert.AreEqual(TileZone.WasteBuried, round.GetTileZone(7));
            Assert.AreEqual(TileZone.WasteVisible, round.GetTileZone(4));

            Assert.IsTrue(round.ClearComplete(3).Success);
            AssertValidRound(round);
            Assert.AreEqual(TileZone.Removed, round.GetTileZone(3));

            Assert.IsTrue(round.StoreHold(2).Success);
            AssertValidRound(round);
            Assert.AreEqual(TileZone.Hold, round.GetTileZone(2));

            Assert.IsTrue(round.Undo());
            AssertValidRound(round);
            Assert.AreEqual(TileZone.Board, round.GetTileZone(2));

            Assert.IsTrue(round.Match(2, 1).Success);
            AssertValidRound(round);
            Assert.AreEqual(TileZone.Removed, round.GetTileZone(1));
            Assert.AreEqual(TileZone.Removed, round.GetTileZone(2));
        }

        [Test]
        public void ScoringAppliesStreaksRedrawAndPartialTimeBonus()
        {
            var scoring = new ScoringSystem(ScoringRules.Default);

            Assert.AreEqual(50, scoring.AwardStreakEvent());
            Assert.AreEqual(100, scoring.AwardStreakEvent());
            Assert.AreEqual(150, scoring.Score);
            Assert.AreEqual(50, scoring.State.StreakBonus);

            Assert.IsTrue(scoring.ApplyRedrawPenaltyIfNeeded());
            Assert.AreEqual(100, scoring.Score);
            Assert.AreEqual(50, scoring.State.RedrawPenalty);

            scoring.ApplyFinalScore(
                boardCleared: false,
                remainingCount: 0,
                remainingSeconds: 100,
                pyramidRemovedCount: 14,
                totalPyramidTiles: 28);

            Assert.AreEqual(600, scoring.Score);
            Assert.AreEqual(500, scoring.State.TimeBonus);
        }

        [Test]
        public void ScoringStreakBonusCapsAndDrawResetsStreak()
        {
            var scoring = new ScoringSystem(ScoringRules.Default);

            CollectionAssert.AreEqual(new[] { 50, 100, 150, 200, 250, 300, 300, 300 },
                Enumerable.Range(0, 8).Select(_ => scoring.AwardStreakEvent()).ToArray());

            Assert.AreEqual(1650, scoring.Score);
            Assert.AreEqual(1250, scoring.State.StreakBonus);

            scoring.ResetStreak();

            Assert.AreEqual(50, scoring.AwardStreakEvent());
            Assert.AreEqual(1700, scoring.Score);
            Assert.AreEqual(1250, scoring.State.StreakBonus);
        }

        [Test]
        public void RedrawPenaltyMatchesLuaFloorAndAccountingRules()
        {
            var scoring = new ScoringSystem(ScoringRules.Default);

            Assert.IsFalse(scoring.ApplyRedrawPenaltyIfNeeded());
            Assert.AreEqual(0, scoring.Score);
            Assert.AreEqual(0, scoring.State.RedrawPenalty);

            scoring.AwardStreakEvent();
            Assert.IsTrue(scoring.ApplyRedrawPenaltyIfNeeded());
            Assert.AreEqual(0, scoring.Score);
            Assert.AreEqual(50, scoring.State.RedrawPenalty);

            scoring.Restore(new ScoringState { Score = 25 });
            Assert.IsTrue(scoring.ApplyRedrawPenaltyIfNeeded());
            Assert.AreEqual(0, scoring.Score);
            Assert.AreEqual(50, scoring.State.RedrawPenalty);
        }

        [Test]
        public void FinalScoreComponentsMatchLuaForClearedAndUnclearedBoards()
        {
            var cleared = new ScoringSystem(ScoringRules.Default);
            cleared.AwardStreakEvent();

            cleared.ApplyFinalScore(
                boardCleared: true,
                remainingCount: 7,
                remainingSeconds: 12.01,
                pyramidRemovedCount: 28,
                totalPyramidTiles: 28);

            Assert.AreEqual(1530, cleared.Score);
            Assert.AreEqual(50, cleared.State.Matches);
            Assert.AreEqual(0, cleared.State.StreakBonus);
            Assert.AreEqual(1000, cleared.State.CompletionBonus);
            Assert.AreEqual(350, cleared.State.StonesRemaining);
            Assert.AreEqual(130, cleared.State.TimeBonus);

            var partial = new ScoringSystem(ScoringRules.Default);
            partial.ApplyFinalScore(
                boardCleared: false,
                remainingCount: 99,
                remainingSeconds: 10.4,
                pyramidRemovedCount: 7,
                totalPyramidTiles: 28);

            Assert.AreEqual(28, partial.Score);
            Assert.AreEqual(0, partial.State.CompletionBonus);
            Assert.AreEqual(0, partial.State.StonesRemaining);
            Assert.AreEqual(28, partial.State.TimeBonus);
        }

        [Test]
        public void PartialExposureAllowsCoveringTileToMatchCoveredTarget()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Complete)));

            Assert.IsFalse(round.IsValidMatchTarget(2, 1));
            Assert.IsTrue(round.ClearComplete(3).Success);
            Assert.AreEqual(1, round.GetCoverInfo(1).Count);
            Assert.IsTrue(round.IsValidMatchTarget(2, 1));

            var result = round.Match(2, 1);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(100, result.AwardedPoints);
            Assert.IsTrue(round.IsBoardCleared());
        }

        [Test]
        public void PartialExposureOnlyAllowsTheLoneCoveringTileToMatchCoveredTarget()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 1,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("heart", TileState.Complete),
                    ("diamond", TileState.Complete),
                    ("spade", TileState.Right)));

            Assert.IsTrue(round.Draw().Success);
            Assert.IsFalse(round.IsValidMatchTarget(4, 1));

            Assert.IsTrue(round.ClearComplete(3).Success);
            Assert.AreEqual(1, round.GetCoverInfo(1).Count);
            Assert.IsTrue(round.IsPartiallyExposedForMatch(1));
            Assert.IsFalse(round.IsValidMatchTarget(4, 1));
            Assert.IsFalse(round.IsValidMatchTarget(1, 4));

            var failedResult = round.Match(4, 1);
            Assert.IsFalse(failedResult.Success);
        }

        [Test]
        public void PartiallyCoveredTileCannotBeDraggedEvenWhenItMatchesItsCoverer()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Complete)));

            Assert.IsTrue(round.ClearComplete(3).Success);
            Assert.AreEqual(1, round.GetCoverInfo(1).Count);
            Assert.IsTrue(round.IsValidMatchTarget(2, 1));
            Assert.IsFalse(round.IsValidMatchTarget(1, 2));

            var result = round.Match(1, 2);
            Assert.IsFalse(result.Success);
        }

        [Test]
        public void LoneCoveringTileCanMatchPartiallyCoveredTarget()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Complete)));

            Assert.IsTrue(round.ClearComplete(3).Success);
            Assert.AreEqual(1, round.GetCoverInfo(1).Count);

            var result = round.Match(2, 1);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(100, result.AwardedPoints);
        }

        [Test]
        public void WasteFanAllowsTopTileToMatchTheOneTileItCovers()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 3,
                    DrawCount = 3,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("heart", TileState.Complete),
                    ("spade", TileState.Right),
                    ("spade", TileState.Left),
                    ("spade", TileState.Left)));

            Assert.IsTrue(round.Draw().Success);
            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, round.WastePile);
            Assert.AreEqual(1, round.GetCoverInfo(3).Count);
            Assert.AreEqual(2, round.GetCoverInfo(3).SingleCoveringTileId);
            Assert.AreEqual(2, round.GetCoverInfo(4).Count);
            Assert.IsTrue(round.IsPartiallyExposedForMatch(3));
            Assert.IsFalse(round.IsPartiallyExposedForMatch(4));
            Assert.IsTrue(round.IsValidMatchTarget(2, 3));
            Assert.IsFalse(round.IsValidMatchTarget(3, 2));
            Assert.IsFalse(round.IsValidMatchTarget(2, 4));

            var result = round.Match(2, 3);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(50, result.AwardedPoints);
        }

        [Test]
        public void PartialExposureStillBlocksTwoCoveredTilesAndAnyHoldTile()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 2,
                    DrawCount = 1,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("diamond", TileState.Complete),
                    ("club", TileState.Right),
                    ("spade", TileState.Right)));

            Assert.IsTrue(round.Draw().Success);
            Assert.AreEqual(2, round.GetCoverInfo(1).Count);
            Assert.IsFalse(round.IsPartiallyExposedForMatch(1));
            Assert.IsFalse(round.IsValidMatchTarget(5, 1));

            Assert.IsTrue(round.ClearComplete(3).Success);
            Assert.AreEqual(1, round.GetCoverInfo(1).Count);
            Assert.IsTrue(round.IsValidMatchTarget(2, 1));
            Assert.IsFalse(round.IsValidMatchTarget(5, 1));
            Assert.IsTrue(round.Draw().Success);
            Assert.IsTrue(round.StoreHold(4).Success);
            Assert.IsFalse(round.IsPartiallyExposedForMatch(1));
            Assert.IsFalse(round.IsValidMatchTarget(2, 1));
        }

        [Test]
        public void UndoRestoresDrawStateAndScore()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 3,
                    DrawCount = 3,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Right),
                    ("club", TileState.Right),
                    ("diamond", TileState.Left),
                    ("heart", TileState.Right)));

            round.Scoring.AwardStreakEvent();
            Assert.IsTrue(round.Draw().Success);
            Assert.IsTrue(round.CanUndo);
            Assert.IsTrue(round.Undo());

            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, round.StockPile);
            CollectionAssert.IsEmpty(round.WastePile);
            Assert.AreEqual(50, round.Scoring.Score);
            Assert.IsFalse(round.CanUndo);
        }

        [Test]
        public void StarThresholdsMatchLuaProgressRules()
        {
            Assert.AreEqual(0, StarCalculator.CalculateStars(999, 1000, 2000));
            Assert.AreEqual(1, StarCalculator.CalculateStars(1000, 1000, 2000));
            Assert.AreEqual(2, StarCalculator.CalculateStars(1500, 1000, 2000));
            Assert.AreEqual(3, StarCalculator.CalculateStars(2000, 1000, 2000));

            var thresholds = StarCalculator.GetThresholds(1000, 2001);
            Assert.AreEqual(1000, thresholds.OneStar);
            Assert.AreEqual(1501, thresholds.TwoStar);
            Assert.AreEqual(2001, thresholds.ThreeStar);
        }

        [Test]
        public void PuzzleDifficultyAnalysisIsDeterministicForSeed()
        {
            var first = PuzzleDifficultyEvaluator.AnalyzeStandard(598470533);
            var second = PuzzleDifficultyEvaluator.AnalyzeStandard(598470533);

            Assert.AreEqual(first.DifficultyScore, second.DifficultyScore);
            Assert.AreEqual(first.Tier, second.Tier);
            Assert.AreEqual(first.EstimatedTargetScore, second.EstimatedTargetScore);
            Assert.AreEqual(first.EstimatedFinalScore, second.EstimatedFinalScore);
            Assert.AreEqual(first.ScoreOpportunity, second.ScoreOpportunity);
            Assert.AreEqual(first.StopDecisionPressure, second.StopDecisionPressure);
            Assert.AreEqual(first.NoviceEstimatedScore, second.NoviceEstimatedScore);
            Assert.AreEqual(first.SkilledEstimatedScore, second.SkilledEstimatedScore);
            Assert.AreEqual(first.BestEstimatedScore, second.BestEstimatedScore);
            Assert.AreEqual(first.SkillScoreGap, second.SkillScoreGap);
            Assert.AreEqual(first.ScoreCeilingEstimate, second.ScoreCeilingEstimate);
            Assert.AreEqual(first.StreakPotential, second.StreakPotential);
            Assert.AreEqual(first.MoveScarcity, second.MoveScarcity);
            Assert.AreEqual(first.DeadEndRisk, second.DeadEndRisk);
            Assert.AreEqual(first.RedrawSensitivity, second.RedrawSensitivity);
            Assert.AreEqual(first.LookaheadGain, second.LookaheadGain);
            Assert.AreEqual(4, first.SkillSimulations.Count);
            Assert.AreEqual(28, first.TotalPyramidTiles);
            Assert.Greater(first.EstimatedTargetScore, 0);
            Assert.Greater(first.EstimatedFinalScore, 0);
            Assert.GreaterOrEqual(first.BestEstimatedScore, first.SkilledEstimatedScore);
            Assert.AreEqual(first.BestEstimatedScore - first.NoviceEstimatedScore, first.SkillScoreGap);
            Assert.GreaterOrEqual(first.ScoreCeilingEstimate, first.BestEstimatedScore);
            Assert.GreaterOrEqual(first.StreakPotential, 0);
            Assert.GreaterOrEqual(first.MoveScarcity, 0);
            Assert.LessOrEqual(first.MoveScarcity, 1);
            Assert.GreaterOrEqual(first.DeadEndRisk, 0);
            Assert.LessOrEqual(first.DeadEndRisk, 1);
            Assert.GreaterOrEqual(first.RedrawSensitivity, 0);
            Assert.LessOrEqual(first.RedrawSensitivity, 1);
            Assert.IsNotEmpty(first.Notes);
        }

        [Test]
        public void PuzzleTargetScoresStayChallengingButBelowCeiling()
        {
            for (var seed = 1; seed <= 50; seed++)
            {
                var report = PuzzleDifficultyEvaluator.AnalyzeStandard(seed);

                Assert.LessOrEqual(
                    report.EstimatedTargetScore,
                    report.ScoreCeilingEstimate,
                    "Seed " + seed + " target should not exceed the estimated score ceiling.");
                Assert.GreaterOrEqual(
                    report.ScoreCeilingEstimate - report.EstimatedTargetScore,
                    150,
                    "Seed " + seed + " target should leave readable headroom below score ceiling.");
                Assert.GreaterOrEqual(
                    report.EstimatedTargetScore + 25,
                    report.SkilledEstimatedScore * 0.66,
                    "Seed " + seed + " target should stay meaningfully tied to skilled expected score.");
            }
        }

        [Test]
        public void PuzzleDifficultyAnalysisFlagsConstrainedPuzzleAsHarderThanOpenPuzzle()
        {
            var config = new GameConfig
            {
                Board = BoardLayout.Pyramid(1, 2),
                DrawPileCount = 3,
                DrawCount = 3,
                CompleteTileCount = 0
            };
            var open = PuzzleDifficultyEvaluator.AnalyzeTileOrder(
                config,
                TileOrder(
                    ("heart", TileState.Complete),
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("club", TileState.Left),
                    ("club", TileState.Right),
                    ("diamond", TileState.Left)),
                "open");
            var constrained = PuzzleDifficultyEvaluator.AnalyzeTileOrder(
                config,
                TileOrder(
                    ("spade", TileState.Left),
                    ("club", TileState.Left),
                    ("diamond", TileState.Left),
                    ("heart", TileState.Right),
                    ("fleur", TileState.Right),
                    ("star", TileState.Right)),
                "constrained");

            Assert.Greater(constrained.DifficultyScore, open.DifficultyScore);
            Assert.GreaterOrEqual(constrained.StockMatchDependencies, open.StockMatchDependencies);
            Assert.GreaterOrEqual(constrained.StopDecisionPressure, open.StopDecisionPressure);
            Assert.LessOrEqual(constrained.ScoreOpportunity, open.ScoreOpportunity);
        }

        [TestCase(9f, 19.5f)]
        [TestCase(8f, 18f)]
        [TestCase(7.2f, 16f)]
        public void PrototypeLayoutKeepsPortraitPlayfieldZonesSeparated(float width, float height)
        {
            var board = BoardLayout.Pyramid(1, 2, 3, 4, 5, 6, 7);
            var layout = PrototypeLayout.Calculate(board, width, height);
            var pyramidBounds = layout.PyramidBounds(board);
            var fanBounds = layout.WasteFanBounds();
            var drawBounds = layout.DrawBounds();
            var holdBounds = layout.HoldBounds();
            var progressBounds = layout.ProgressBounds();
            var bottomLeft = layout.BoardPosition(board, board.RowCount - 1, 0);
            var nextBottom = layout.BoardPosition(board, board.RowCount - 1, 1);
            var bottomRight = layout.BoardPosition(board, board.RowCount - 1, board.RowCounts[board.RowCount - 1] - 1);
            var leftGap = bottomLeft.x - layout.TileWidth * 0.5f - layout.SafeBounds.xMin;
            var innerGap = nextBottom.x - bottomLeft.x - layout.TileWidth;
            var rightGap = layout.SafeBounds.xMax - (bottomRight.x + layout.TileWidth * 0.5f);

            Assert.AreEqual(innerGap, leftGap, 0.01f);
            Assert.AreEqual(innerGap, rightGap, 0.01f);
            Assert.GreaterOrEqual(layout.RowSpacing / layout.TileHeight, 0.58f);
            Assert.GreaterOrEqual(pyramidBounds.xMin, layout.SafeBounds.xMin - 0.01f);
            Assert.LessOrEqual(pyramidBounds.xMax, layout.SafeBounds.xMax + 0.01f);
            Assert.GreaterOrEqual(progressBounds.yMin, pyramidBounds.yMax + 0.12f);
            Assert.GreaterOrEqual(pyramidBounds.yMin, fanBounds.yMax + 0.82f);
            Assert.GreaterOrEqual(fanBounds.yMin, layout.ControlsZone.yMax + 0.12f);
            Assert.Greater(layout.DrawLabelPosition.y, drawBounds.yMax);
            Assert.Greater(layout.HoldLabelPosition.y, holdBounds.yMax);
            Assert.GreaterOrEqual(drawBounds.yMin, layout.ControlsZone.yMin);
            Assert.GreaterOrEqual(holdBounds.yMin, layout.ControlsZone.yMin);
            Assert.LessOrEqual(drawBounds.yMax, layout.ControlsZone.yMax);
            Assert.LessOrEqual(holdBounds.yMax, layout.ControlsZone.yMax);
            Assert.Greater(layout.TimerPosition.y, layout.ScorePosition.y);
            Assert.Greater(layout.ScorePosition.y, layout.DividerPosition.y);
        }

        [TestCase(750)]
        [TestCase(828)]
        [TestCase(1080)]
        [TestCase(1125)]
        [TestCase(1170)]
        [TestCase(1179)]
        [TestCase(1242)]
        [TestCase(1284)]
        [TestCase(1290)]
        [TestCase(1440)]
        public void PrototypeLayoutUsesIntegerPixelPyramidLanesWhenViewportIsKnown(int viewportPixelWidth)
        {
            var board = BoardLayout.Pyramid(1, 2, 3, 4, 5, 6, 7);
            var width = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var layout = PrototypeLayout.Calculate(board, width, PrototypeVisualMetrics.PortraitWorldHeight, viewportPixelWidth);
            var metrics = layout.PixelMetrics;

            Assert.IsTrue(metrics.IsValid);
            Assert.AreEqual(viewportPixelWidth, metrics.ViewportWidth);
            Assert.AreEqual(viewportPixelWidth & 1, metrics.TileLaneWidth & 1);
            Assert.AreEqual(viewportPixelWidth & 1, metrics.HorizontalGap & 1);
            Assert.AreEqual(PrototypeVisualMetrics.PyramidTileVisualInsetPixels, metrics.TileLaneWidth - metrics.TileVisualWidth);
            Assert.Less(layout.TileVisualWidth, layout.TileWidth);
            AssertPixelPerfectRow(layout, board, board.RowCount - 1);
            for (var row = 0; row < board.RowCount; row++)
            {
                var rowCount = board.RowCounts[row];
                var expectedRowWidth = rowCount * metrics.TileLaneWidth + Mathf.Max(0, rowCount - 1) * metrics.HorizontalGap;
                var leftEdge = metrics.RowLeftEdges[row];
                var rightEdge = viewportPixelWidth - leftEdge - expectedRowWidth;

                Assert.AreEqual(leftEdge, rightEdge, "Row " + row + " should be centered on integer pixels.");
                AssertPixelPerfectRow(layout, board, row);
            }
        }

        private static List<TileDef> TileOrder(params (string Shape, TileState State)[] tiles)
        {
            return tiles.Select(tile => new TileDef(tile.Shape, tile.State)).ToList();
        }

        private static void AssertValidRound(GameRound round)
        {
            var validation = round.ValidateState();
            Assert.IsTrue(validation.IsValid, validation.ToString());
        }

        private static void AssertPixelPerfectRow(PrototypeLayout layout, BoardLayout board, int row)
        {
            var metrics = layout.PixelMetrics;
            var pixelsPerWorldUnit = 1f / metrics.WorldUnitsPerPixel;
            var rowCount = board.RowCounts[row];
            var rowLeft = metrics.RowLeftEdges[row];

            for (var col = 0; col < rowCount; col++)
            {
                var center = layout.BoardPosition(board, row, col);
                var leftEdgePixels = Mathf.RoundToInt((center.x - layout.TileWidth * 0.5f - layout.SafeBounds.xMin) * pixelsPerWorldUnit);
                var rightEdgePixels = Mathf.RoundToInt((center.x + layout.TileWidth * 0.5f - layout.SafeBounds.xMin) * pixelsPerWorldUnit);

                Assert.AreEqual(rowLeft + col * (metrics.TileLaneWidth + metrics.HorizontalGap), leftEdgePixels);
                Assert.AreEqual(leftEdgePixels + metrics.TileLaneWidth, rightEdgePixels);
                if (col > 0)
                {
                    var previousCenter = layout.BoardPosition(board, row, col - 1);
                    var previousRightEdgePixels = Mathf.RoundToInt((previousCenter.x + layout.TileWidth * 0.5f - layout.SafeBounds.xMin) * pixelsPerWorldUnit);
                    Assert.AreEqual(metrics.HorizontalGap, leftEdgePixels - previousRightEdgePixels);
                }
            }
        }

        [Test]
        public void ProductionWorldIsWorld1BaseCampWithOneHundredLevels()
        {
            var world = SummitLevelCatalog.GetProductionWorld();

            Assert.AreEqual(0, world.WorldIndex);
            Assert.AreEqual(1, world.FirstLevelId);
            Assert.AreEqual(100, world.LastLevelId);
            Assert.AreEqual(100, world.LevelCount);
            Assert.AreEqual("Base Camp", world.Name);
            Assert.AreEqual("SolitaireSummit/ui/level_map/worlds/ground_sheet_001", world.GroundSheetResource);
            Assert.AreEqual(3, SummitLevelCatalog.EpisodeCount);
            Assert.AreEqual(300, SummitLevelCatalog.LevelCount);
        }

        [Test]
        public void CampaignWorldClampsSelectionAndUnlockProgressToVisibleRange()
        {
            var world = SummitLevelCatalog.GetWorld(0);

            Assert.AreEqual(1, world.ClampLevelId(0));
            Assert.AreEqual(47, world.ClampLevelId(47));
            Assert.AreEqual(100, world.ClampLevelId(150));
            Assert.AreEqual(1, world.GetUnlockedCount(1));
            Assert.AreEqual(12, world.GetUnlockedCount(12));
            Assert.AreEqual(100, world.GetUnlockedCount(150));
            Assert.IsTrue(world.Contains(1));
            Assert.IsTrue(world.Contains(100));
            Assert.IsFalse(world.Contains(101));
        }

        [Test]
        public void LaterWorldsStayAddressableWithoutChangingProductionMap()
        {
            var world2 = SummitLevelCatalog.GetWorld(1);

            Assert.AreEqual(1, world2.WorldIndex);
            Assert.AreEqual(101, world2.FirstLevelId);
            Assert.AreEqual(200, world2.LastLevelId);
            Assert.AreEqual("Frost Trail", world2.Name);
            Assert.AreEqual("SolitaireSummit/ui/level_map/worlds/ground_sheet_002", world2.GroundSheetResource);
            Assert.AreEqual(0, SummitLevelCatalog.ProductionWorldIndex);
        }

        [Test]
        public void GroundSheetRepeatKeepsViewportCoveredAndWrapsByOneStep()
        {
            const float worldWidth = 9.230769f;
            const float viewportHeight = 14.6f;
            var sheetHeight = LevelMapGroundRepeat.SheetWorldHeight(worldWidth, 768f, 1664f);
            var plateCount = LevelMapGroundRepeat.RepeatingPlateCount(viewportHeight, sheetHeight);
            var step = LevelMapGroundRepeat.RepeatStep(sheetHeight);
            var centers = new float[plateCount];
            var wrapped = new float[plateCount];

            Assert.GreaterOrEqual(plateCount, 3);
            Assert.Greater(sheetHeight, viewportHeight * 0.5f);
            Assert.AreEqual(sheetHeight - LevelMapGroundRepeat.SeamOverlap, step, 0.0001f);

            LevelMapGroundRepeat.FillPlateCenters(-7.42f, sheetHeight, centers);
            Assert.IsTrue(LevelMapGroundRepeat.CoversRange(-7.42f, -7.42f + viewportHeight, sheetHeight, centers));
            AssertAdjacentPlatesOverlap(centers, sheetHeight, step);

            LevelMapGroundRepeat.FillPlateCenters(-7.42f + step, sheetHeight, wrapped);
            Assert.AreEqual(centers[1], wrapped[0], 0.0001f);
            Assert.IsTrue(LevelMapGroundRepeat.CoversRange(-7.42f + step, -7.42f + step + viewportHeight, sheetHeight, wrapped));
        }

        [Test]
        public void GroundSheetRepeatCoversViewportAfterScrollingTowardHigherLevels()
        {
            const float sheetHeight = 20f;
            const float viewportBottom = -7.42f;
            const float viewportTop = 7.18f;
            var viewportHeight = viewportTop - viewportBottom;
            var plateCount = LevelMapGroundRepeat.RepeatingPlateCount(viewportHeight, sheetHeight);
            var centers = new float[plateCount];

            for (var scrollY = 0f; scrollY >= -140f; scrollY -= 11.3f)
            {
                var visibleBottom = viewportBottom - scrollY;
                var visibleTop = viewportTop - scrollY;
                LevelMapGroundRepeat.FillPlateCenters(visibleBottom, sheetHeight, centers);
                Assert.IsTrue(
                    LevelMapGroundRepeat.CoversRange(visibleBottom, visibleTop, sheetHeight, centers),
                    "Ground plates must fill the viewport at scroll " + scrollY);
            }
        }

        private static void AssertAdjacentPlatesOverlap(float[] centers, float sheetHeight, float step)
        {
            var ordered = centers.OrderBy(center => center).ToArray();
            for (var i = 1; i < ordered.Length; i++)
            {
                Assert.AreEqual(step, ordered[i] - ordered[i - 1], 0.0001f);
                var previousTop = ordered[i - 1] + sheetHeight * 0.5f;
                var nextBottom = ordered[i] - sheetHeight * 0.5f;
                Assert.LessOrEqual(nextBottom, previousTop + 0.0001f);
            }
        }

#if UNITY_EDITOR
        private static void AssertPlatform(TextureImporter importer, string platform)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            Assert.AreEqual(4096, settings.maxTextureSize, platform + " max texture size");
            Assert.AreEqual(TextureImporterCompression.Uncompressed, settings.textureCompression, platform + " compression");
        }
#endif

        private static string StateName(TileState state)
        {
            switch (state)
            {
                case TileState.Left:
                    return "left";
                case TileState.Right:
                    return "right";
                case TileState.Complete:
                    return "complete";
                default:
                    return state.ToString().ToLowerInvariant();
            }
        }
    }
}

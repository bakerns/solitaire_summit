using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SolitaireSummit.Core;
using SolitaireSummit.UnityView.Prototype;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace SolitaireSummit.Tests.PlayMode
{
    public sealed class PrototypeFlowTests
    {
        private SolitaireSummitPrototypeController _controller;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (var controller in Object.FindObjectsByType<SolitaireSummitPrototypeController>(FindObjectsInactive.Include))
            {
                Object.Destroy(controller.gameObject);
            }

            PlayerPrefs.DeleteKey("SolitaireSummit.Settings.Music");
            PlayerPrefs.DeleteKey("SolitaireSummit.Settings.Sound");
            PlayerPrefs.DeleteKey("SolitaireSummit.Settings.Vibrations");
            PlayerPrefs.DeleteKey("SolitaireSummit.Campaign.HighestUnlocked");
            var testRunsPath = Path.Combine(Application.persistentDataPath, "solitaire_summit-test-runs.csv");
            if (File.Exists(testRunsPath))
            {
                File.Delete(testRunsPath);
            }

            var root = new GameObject("Prototype Flow Test Root");
            _controller = root.AddComponent<SolitaireSummitPrototypeController>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_controller != null)
            {
                Object.Destroy(_controller.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StartsOnHomeAndPlayCreatesRound()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Results Overlay"));
            Assert.IsNull(GetRound());

            Click("Campaign Level 1");
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreEqual("4:00", GetTimerText().text);
            Assert.IsFalse(GetTimerRunning());
        }

        [UnityTest]
        public IEnumerator World1LevelMapShowsOneHundredNodesAndGroundSheets()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.AreEqual("WORLD 1 - BASE CAMP", GetField<TextMeshPro>("_levelMapTitleText").text);
            Assert.AreEqual("1/100 LEVELS UNLOCKED", GetField<TextMeshPro>("_levelMapSelectionText").text);

            var levelIds = CollectCampaignLevelIds();
            Assert.AreEqual(100, levelIds.Count);
            Assert.IsTrue(levelIds.Contains(1));
            Assert.IsTrue(levelIds.Contains(100));
            Assert.IsFalse(levelIds.Contains(101));
            Assert.IsNotNull(FindTransform("Campaign Level Map Ground"));
            Assert.IsNotNull(FindTransform("Campaign Level Map Path"));
            Assert.IsNotNull(FindTransform("Campaign Level Map Nodes"));
            Assert.IsNotNull(FindTransform("World 1 Ground Sheet 1"));
            Assert.GreaterOrEqual(CollectWorld1GroundPlates().Count, 3);
            AssertWorld1GroundCoversViewport();

            Click("Campaign Level 1");
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreEqual(1, GetField<LevelDefinition>("_level").Id);
        }

        [UnityTest]
        public IEnumerator World1LevelMapClampsSelectionAboveOneHundred()
        {
            PlayerPrefs.SetInt("SolitaireSummit.Campaign.HighestUnlocked", 150);
            SetField("_selectedCampaignLevelId", 150);
            InvokePrivate("LoadCampaignProgress");
            InvokePrivate("RefreshLevelMapState");
            InvokePrivate("CenterLevelMapOnLevel", 150);

            Assert.AreEqual(0, GetField<int>("_visibleWorldIndex"));
            Assert.AreEqual(150, GetField<int>("_highestUnlockedCampaignLevel"));
            Assert.AreEqual("WORLD 1 - BASE CAMP", GetField<TextMeshPro>("_levelMapTitleText").text);
            Assert.AreEqual("100/100 LEVELS UNLOCKED", GetField<TextMeshPro>("_levelMapSelectionText").text);
            Assert.IsNotNull(TryFindTransform("Campaign Level 100"));
            Assert.IsNull(TryFindTransform("Campaign Level 101"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator World1GroundSheetRepeatsWhileScrollingToHigherLevels()
        {
            AssertWorld1GroundCoversViewport();

            var minScroll = GetField<float>("_levelMapMinScrollY");
            Assert.Less(minScroll, -10f);
            InvokePrivate("SetLevelMapScroll", minScroll);
            yield return null;
            AssertWorld1GroundCoversViewport();
            Assert.IsNotNull(TryFindTransform("Campaign Level 100"));

            InvokePrivate("SetLevelMapScroll", 0f);
            yield return null;
            AssertWorld1GroundCoversViewport();
        }

        [UnityTest]
        public IEnumerator HomeTestStartsAnalyzedSeedAndLogsResult()
        {
            var testRunsPath = Path.Combine(Application.persistentDataPath, "solitaire_summit-test-runs.csv");
            var homeTimerY = GetTimerText().transform.position.y;

            Assert.IsTrue(IsActive("Home Overlay"));
            Click("Home Test Button");
            yield return new WaitForSeconds(0.85f);

            Assert.IsNotNull(GetRound());
            Assert.IsFalse(IsActive("Home Overlay"));
            StringAssert.Contains("SEED 1", GetTestSummaryText().text);
            StringAssert.Contains("TARGET", GetTestSummaryText().text);
            Assert.Greater(GetTimerText().transform.position.y, homeTimerY + 0.35f);
            Assert.Greater(GetTestSummaryText().fontSize, 3.5f);

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;

            Assert.IsTrue(IsActive("Results Overlay"));
            StringAssert.Contains("Seed 1", GetResultsTestSummaryText().text);
            Assert.IsTrue(File.Exists(testRunsPath));
            var log = File.ReadAllText(testRunsPath);
            StringAssert.Contains("seed,reason,difficulty_score", log);
            StringAssert.Contains(",1,Ended,", log);

            Click("Try Again Button");
            yield return new WaitForSeconds(0.85f);

            Assert.IsFalse(IsActive("Results Overlay"));
            StringAssert.Contains("SEED 2", GetTestSummaryText().text);
        }

        [UnityTest]
        public IEnumerator NormalPlayRestoresStandardHudAfterTestMode()
        {
            var homeTimerY = GetTimerText().transform.position.y;

            Click("Home Test Button");
            yield return new WaitForSeconds(0.85f);
            Assert.Greater(GetTimerText().transform.position.y, homeTimerY + 0.35f);

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;
            Click("Results Home Button");
            yield return null;

            Assert.AreEqual(homeTimerY, GetTimerText().transform.position.y, 0.02f);

            Click("Campaign Level 1");
            yield return null;

            Assert.AreEqual(homeTimerY, GetTimerText().transform.position.y, 0.02f);
            Assert.AreEqual("", GetTestSummaryText().text);
        }

        [UnityTest]
        public IEnumerator TimerWaitsAtFullTimeUntilFirstMove()
        {
            Click("Campaign Level 1");
            yield return new WaitForSeconds(0.85f);

            Assert.AreEqual("4:00", GetTimerText().text);
            Assert.IsFalse(GetTimerRunning());
            Assert.AreEqual(240f, GetRemainingSeconds(), 0.02f);

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.15f);

            Assert.IsTrue(GetTimerRunning());
            Assert.Less(GetRemainingSeconds(), 240f);
        }

        [UnityTest]
        public IEnumerator SettingsDoesNotResetRoundAndPausesTimer()
        {
            Click("Campaign Level 1");
            yield return null;
            var round = GetRound();
            var before = GetRemainingSeconds();

            Click("Settings Button");
            yield return new WaitForSeconds(0.35f);

            Assert.IsTrue(IsActive("Settings Overlay"));
            Assert.AreSame(round, GetRound());
            Assert.AreEqual(before, GetRemainingSeconds(), 0.02f);

            Click("Sound Setting");
            yield return null;

            Assert.AreEqual(0, PlayerPrefs.GetInt("SolitaireSummit.Settings.Sound", 1));

            Click("Settings Close Button");
            yield return null;

            Assert.IsFalse(IsActive("Settings Overlay"));
            Assert.AreSame(round, GetRound());
        }

        [UnityTest]
        public IEnumerator RenderedLayoutKeepsZonesSeparatedAndDebugOverlayToggleable()
        {
            Click("Campaign Level 1");
            yield return new WaitForSeconds(0.85f);

            var debugZones = FindTransform("Debug Layout Zones");
            Assert.IsFalse(debugZones.gameObject.activeSelf);

            _controller.SetDebugLayoutZonesVisible(true);
            yield return null;

            Assert.IsTrue(debugZones.gameObject.activeSelf);
            Assert.IsTrue(FindTransform("Debug Pyramid Zone").gameObject.activeInHierarchy);

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.35f);

            var round = GetRound();
            var layout = GetField<PrototypeLayout>("_layout");
            var pyramidBounds = RenderedBounds(round.Tiles.Where(tile => tile.BoardSlot.HasValue && !tile.IsRemoved).Select(tile => GetView(tile.Id).transform));
            var fanBounds = RenderedBounds(round.CurrentDraw().Select(tileId => GetView(tileId).transform));
            var drawBounds = FindTransform("Draw Area").GetComponent<SpriteRenderer>().bounds;
            var holdBounds = FindTransform("Hold Area").GetComponent<SpriteRenderer>().bounds;
            var progressBounds = FindTransform("Score Progress Track").GetComponent<SpriteRenderer>().bounds;
            var bottomRowBounds = round.Tiles
                .Where(tile => tile.BoardSlot.HasValue && round.Board.RowCol(tile.BoardSlot.Value).Row == 6)
                .Select(tile => RenderedBounds(new[] { GetView(tile.Id).transform }))
                .OrderBy(bounds => bounds.center.x)
                .ToList();

            Assert.GreaterOrEqual(progressBounds.min.y, pyramidBounds.max.y + 0.05f);
            Assert.GreaterOrEqual(pyramidBounds.min.y, fanBounds.max.y + 0.25f);
            Assert.GreaterOrEqual(fanBounds.min.y, drawBounds.max.y + 0.05f);
            Assert.GreaterOrEqual(fanBounds.min.y, holdBounds.max.y + 0.05f);
            Assert.AreEqual(layout.TileVisualWidth, bottomRowBounds[0].size.x, layout.TileWidth * 0.08f);
            var leftGap = bottomRowBounds[0].min.x - layout.SafeBounds.xMin;
            var rightGap = layout.SafeBounds.xMax - bottomRowBounds[bottomRowBounds.Count - 1].max.x;
            var firstInnerGap = bottomRowBounds[1].min.x - bottomRowBounds[0].max.x;
            for (var i = 1; i < bottomRowBounds.Count; i++)
            {
                var innerGap = bottomRowBounds[i].min.x - bottomRowBounds[i - 1].max.x;
                Assert.AreEqual(firstInnerGap, innerGap, 0.01f);
            }

            Assert.AreEqual(leftGap, rightGap, 0.05f);
            Assert.IsTrue(layout.PixelMetrics.IsValid);
            Assert.AreEqual(layout.PixelMetrics.HorizontalGap, Mathf.RoundToInt((layout.ColSpacing - layout.TileWidth) / layout.PixelMetrics.WorldUnitsPerPixel));
            Assert.AreEqual(layout.TileWidth, FindTransform("Draw Stack").GetComponent<SpriteRenderer>().bounds.size.x, layout.TileWidth * 0.08f);

            _controller.SetDebugLayoutZonesVisible(false);
            yield return null;

            Assert.IsFalse(debugZones.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator PerformanceHudIsHiddenAndToggleableForDeviceDiagnostics()
        {
            Click("Campaign Level 1");
            yield return null;

            var hud = FindTransform("Performance HUD");
            Assert.IsFalse(hud.gameObject.activeSelf);

            _controller.SetPerformanceHudVisible(true);
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(hud.gameObject.activeSelf);
            var hudText = FindTransform("Text PERF").GetComponent<TextMeshPro>();
            StringAssert.Contains("FPS", hudText.text);
            StringAssert.Contains("note", hudText.text);

            _controller.SetPerformanceHudVisible(false);
            yield return null;

            Assert.IsFalse(hud.gameObject.activeSelf);
            for (var i = 0; i < 4; i++)
            {
                Click("Performance HUD Toggle Hit Area");
            }

            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(hud.gameObject.activeSelf);
            StringAssert.Contains("state", hudText.text);
        }

        [UnityTest]
        public IEnumerator PyramidCoveringRowsRenderAboveCoveredRowsDuringDealAndPlay()
        {
            Click("Campaign Level 1");
            yield return null;

            AssertPyramidCoveringTilesRenderAboveCoveredTiles();
            AssertLowerPyramidRowsRenderAboveHigherRows();

            yield return new WaitForSeconds(0.85f);

            AssertPyramidCoveringTilesRenderAboveCoveredTiles();
            AssertLowerPyramidRowsRenderAboveHigherRows();
        }

        [UnityTest]
        public IEnumerator EndNoKeepsRoundAliveAndTimerRunning()
        {
            Click("Campaign Level 1");
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();

            Click("Draw Hit Area");
            yield return null;

            Click("End Button");
            yield return null;
            var duringPrompt = GetRemainingSeconds();
            yield return new WaitForSeconds(0.35f);

            Assert.IsTrue(IsActive("End Confirmation Overlay"));
            Assert.AreSame(round, GetRound());
            Assert.Less(GetRemainingSeconds(), duringPrompt);

            Click("End No Button");
            yield return null;

            Assert.IsFalse(IsActive("End Confirmation Overlay"));
            Assert.IsFalse(IsActive("Results Overlay"));
            Assert.AreSame(round, GetRound());
            Assert.IsFalse(GetEnded());
        }

        [UnityTest]
        public IEnumerator EndYesShowsResultsAndBreakdownCanExpand()
        {
            Click("Campaign Level 1");
            yield return null;

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;

            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsFalse(IsActive("Score Breakdown"));
            Assert.IsTrue(GetEnded());
            Assert.IsTrue(GetRound().GameFinalized);

            Click("Breakdown Toggle Button");
            yield return null;

            Assert.IsTrue(IsActive("Score Breakdown"));
            Assert.AreEqual("HIDE BREAKDOWN", GetBreakdownToggleText().text);

            Click("Breakdown Toggle Button");
            yield return null;

            Assert.IsFalse(IsActive("Score Breakdown"));
            Assert.AreEqual("SHOW BREAKDOWN", GetBreakdownToggleText().text);
        }

        [UnityTest]
        public IEnumerator ResultsHomeReturnsToMenuAndTryAgainStartsFreshRound()
        {
            Click("Campaign Level 1");
            yield return null;
            var firstRound = GetRound();

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;
            Click("Results Home Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsNull(GetRound());

            Click("Campaign Level 1");
            yield return null;
            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;
            Click("Try Again Button");
            yield return null;

            Assert.IsFalse(IsActive("Results Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreNotSame(firstRound, GetRound());
            Assert.IsFalse(GetEnded());
        }

        [UnityTest]
        public IEnumerator DrawButtonMovesTilesToWasteAndUndoRestoresDrawState()
        {
            Click("Campaign Level 1");
            yield return null;
            var round = GetRound();
            var stockBefore = round.StockPile.Count;

            Click("Draw Hit Area");
            yield return null;

            Assert.AreEqual(3, round.WastePile.Count);
            Assert.AreEqual(stockBefore - 3, round.StockPile.Count);
            Assert.AreEqual(3, round.CurrentDraw().Count);

            Click("Undo Button");
            yield return null;

            Assert.AreEqual(0, round.WastePile.Count);
            Assert.AreEqual(stockBefore, round.StockPile.Count);
        }

        [UnityTest]
        public IEnumerator HiddenStockAndBuriedWasteTilesDoNotRenderOnBoard()
        {
            Click("Home Test Button");
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();

            Assert.AreEqual(28, round.Tiles.Count(tile => tile.BoardSlot.HasValue));
            Assert.AreEqual(24, round.StockPile.Count);
            Assert.AreEqual(52, round.Tiles.Count);
            AssertHiddenPileTilesAreInactive(round);

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);

            Assert.AreEqual(6, round.WastePile.Count);
            AssertHiddenPileTilesAreInactive(round);
        }

        [UnityTest]
        public IEnumerator DrawPileSlidesPreviousFanCardsBeforeHidingThem()
        {
            Click("Home Test Button");
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.5f);
            var previousFan = round.CurrentDraw().ToList();

            Click("Draw Hit Area");
            yield return null;

            foreach (var tileId in previousFan)
            {
                Assert.IsTrue(GetView(tileId).gameObject.activeSelf, "Previous fan tile " + tileId + " should slide before hiding.");
            }

            yield return new WaitForSeconds(0.25f);

            foreach (var tileId in previousFan)
            {
                Assert.IsFalse(GetView(tileId).gameObject.activeSelf, "Previous fan tile " + tileId + " should hide after sliding.");
            }

            Assert.AreEqual(6, round.WastePile.Count);
        }

        [UnityTest]
        public IEnumerator DrawPileCanRapidCycleThroughStockWithoutInputLock()
        {
            Click("Home Test Button");
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();

            Click("Draw Hit Area");
            yield return null;

            Assert.AreEqual(0, GetVisualInputLockCount());

            while (round.StockPile.Count > 0)
            {
                Click("Draw Hit Area");
                yield return null;
            }

            Assert.AreEqual(0, GetVisualInputLockCount());
            Assert.AreEqual(0, round.StockPile.Count);
            Assert.AreEqual(24, round.WastePile.Count);
        }

        [UnityTest]
        public IEnumerator RedrawSlidesWasteCardsBackIntoPhysicalDrawStack()
        {
            foreach (var wasteCount in new[] { 4, 10, 16 })
            {
                var round = GameRound.CreateFromTileOrder(
                    new GameConfig
                    {
                        Board = BoardLayout.Pyramid(1),
                        DrawPileCount = wasteCount,
                        DrawCount = wasteCount,
                        CompleteTileCount = 0
                    },
                    RecycleTileOrder(wasteCount + 1));
                _controller.StartRoundForTests(round, TestLevel());
                yield return null;

                Click("Draw Hit Area");
                yield return new WaitForSeconds(0.5f);
                var wasteTiles = round.WastePile.ToList();

                Click("Draw Hit Area");
                yield return null;

                CollectionAssert.IsEmpty(round.WastePile);
                Assert.AreEqual(wasteCount, round.StockPile.Count);
                Assert.AreEqual(wasteCount, wasteTiles.Count);
                var tileBack = PrototypeSpriteFactory.LoadSprite("SolitaireSummit/tiles/tile_back", 128f);
                foreach (var tileId in wasteTiles)
                {
                    Assert.IsTrue(GetView(tileId).gameObject.activeSelf, "Recycled tile " + tileId + " should slide into the draw pile.");
                    Assert.AreSame(tileBack, GetView(tileId).SpriteRenderer.sprite, "Recycled tile " + tileId + " should show its back during redraw.");
                }

                yield return new WaitForSeconds(RedrawVisualSettleSeconds(wasteCount));

                var layout = GetField<PrototypeLayout>("_layout");
                foreach (var tileId in wasteTiles)
                {
                    var view = GetView(tileId);
                    Assert.IsTrue(view.gameObject.activeSelf, "Recycled tile " + tileId + " should remain visible as part of the rebuilt draw stack.");
                    Assert.AreSame(tileBack, view.SpriteRenderer.sprite, "Recycled tile " + tileId + " should remain face-down in the rebuilt draw stack.");
                    Assert.LessOrEqual(Vector3.Distance(view.transform.position, layout.DrawPosition), layout.TileWidth * 0.35f, "Recycled tile " + tileId + " should settle into the draw pile.");
                }
            }
        }

        [UnityTest]
        public IEnumerator HoldButtonStoresSelectedTileAndUndoRestoresIt()
        {
            Click("Campaign Level 1");
            yield return null;
            var round = GetRound();
            var tile = FirstHoldableTile(round);
            var view = GetView(tile.Id);

            _controller.TapTile(view);
            yield return null;
            Click("Hold Hit Area");
            yield return null;

            Assert.AreEqual(tile.Id, round.HoldTileId);
            Assert.IsTrue(round.GetTile(tile.Id).InHold);

            Click("Undo Button");
            yield return null;

            Assert.IsFalse(round.HoldTileId.HasValue);
            Assert.IsFalse(round.GetTile(tile.Id).InHold);
        }

        [UnityTest]
        public IEnumerator TileTapClearOrMatchUpdatesScoreAndUndoRestoresIt()
        {
            Click("Campaign Level 1");
            yield return null;
            var round = GetRound();
            var move = FindAvailableMove(round);
            var scoreBefore = round.Scoring.Score;

            if (move.SecondId.HasValue)
            {
                _controller.TapTile(GetView(move.FirstId));
                yield return null;
                _controller.TapTile(GetView(move.SecondId.Value));
            }
            else
            {
                _controller.TapTile(GetView(move.FirstId));
            }

            yield return null;

            Assert.Greater(round.Scoring.Score, scoreBefore);
            Assert.IsTrue(round.GetTile(move.FirstId).IsRemoved);
            if (move.SecondId.HasValue)
            {
                Assert.IsTrue(round.GetTile(move.SecondId.Value).IsRemoved);
            }

            Click("Undo Button");
            yield return null;

            Assert.AreEqual(scoreBefore, round.Scoring.Score);
            Assert.IsFalse(round.GetTile(move.FirstId).IsRemoved);
            if (move.SecondId.HasValue)
            {
                Assert.IsFalse(round.GetTile(move.SecondId.Value).IsRemoved);
            }
        }

        [UnityTest]
        public IEnumerator SelectingDifferentTileClearsPreviousHighlight()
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
                    ("club", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var first = GetView(2);
            var second = GetView(3);

            _controller.TapTile(first);
            yield return null;

            AssertSelectedColor(first);

            _controller.TapTile(second);
            yield return null;

            AssertUnselectedColor(first);
            AssertSelectedColor(second);
        }

        [UnityTest]
        public IEnumerator DraggingOverValidMatchHighlightsTarget()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            _controller.TapTile(GetView(3));
            yield return new WaitForSeconds(0.25f);

            var drag = GetView(2);
            var target = GetView(1);
            _controller.BeginDrag(drag);
            var dragScaleBeforeMagnet = drag.transform.localScale.x;
            drag.transform.position = target.transform.position;
            _controller.UpdateDrag(drag);
            yield return null;

            AssertMatchTargetColor(target);
            Assert.Greater(drag.transform.localScale.x, dragScaleBeforeMagnet);

            _controller.EndDrag(drag);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InvalidBlockedTapReturnsToBlockedVisualState()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var blocked = GetView(1);
            _controller.TapTile(blocked);
            yield return new WaitForSeconds(0.25f);

            AssertBlockedColor(blocked);
        }

        [UnityTest]
        public IEnumerator ProgressBarIgnoresTimeBonus()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(("heart", TileState.Complete)));
            var level = new LevelDefinition(
                id: 100,
                seed: "progress-time-bonus-test",
                timeLimitSeconds: 240,
                oneStarScore: 2000,
                twoStarScore: 3000,
                threeStarScore: 4000,
                difficultyScore: 1.0);
            _controller.StartRoundForTests(round, level);
            yield return null;

            _controller.TapTile(GetView(1));
            yield return new WaitForSeconds(1.0f);

            Assert.Greater(round.Scoring.State.TimeBonus, 0);
            Assert.GreaterOrEqual(round.Scoring.Score, level.OneStarScore);
            Assert.AreEqual(round.Scoring.Score - round.Scoring.State.TimeBonus, GetProgressScore());
            Assert.AreEqual((round.Scoring.Score - round.Scoring.State.TimeBonus) / (float)level.OneStarScore, GetProgressValue(), 0.04f);
            Assert.Less(GetProgressValue(), 1f);
        }

        [UnityTest]
        public IEnumerator PyramidPartialCoverCanBeTargetedButNeverDragged()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            _controller.TapTile(GetView(3));
            yield return new WaitForSeconds(0.25f);

            Assert.IsFalse(_controller.CanPressTile(1));
            Assert.IsFalse(_controller.CanDragTile(1));
            Assert.IsTrue(_controller.CanDragTile(2));

            _controller.TapTile(GetView(2));
            yield return null;

            Assert.IsTrue(_controller.CanPressTile(1));
            Assert.IsFalse(_controller.CanDragTile(1));

            _controller.TapTile(GetView(1));
            yield return null;

            Assert.IsTrue(round.GetTile(1).IsRemoved);
            Assert.IsTrue(round.GetTile(2).IsRemoved);
        }

        [UnityTest]
        public IEnumerator WasteFanPartialCoverCanBeMatchedOnlyByDraggingTopCoveringTile()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);

            Assert.IsTrue(_controller.CanDragTile(2));
            Assert.IsFalse(_controller.CanDragTile(3));
            Assert.IsFalse(_controller.CanDragTile(4));

            _controller.TapTile(GetView(3));
            yield return null;

            Assert.IsFalse(round.GetTile(3).IsRemoved);

            var topWaste = GetView(2);
            var oneCoveredWaste = GetView(3);
            _controller.BeginDrag(topWaste);
            topWaste.transform.position = oneCoveredWaste.transform.position;
            _controller.EndDrag(topWaste);
            yield return null;

            Assert.IsTrue(round.GetTile(2).IsRemoved);
            Assert.IsTrue(round.GetTile(3).IsRemoved);
            Assert.IsFalse(round.GetTile(4).IsRemoved);
        }

        [UnityTest]
        public IEnumerator PartialCoverTimerStartsOnlyForLegalPlayerMove()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            _controller.TapTile(GetView(1));
            yield return new WaitForSeconds(0.15f);

            Assert.IsFalse(GetTimerRunning());
            Assert.AreEqual(240f, GetRemainingSeconds(), 0.02f);

            _controller.TapTile(GetView(3));
            yield return new WaitForSeconds(0.25f);
            _controller.TapTile(GetView(2));
            yield return null;
            _controller.TapTile(GetView(1));
            yield return new WaitForSeconds(0.15f);

            Assert.IsTrue(GetTimerRunning());
            Assert.Less(GetRemainingSeconds(), 240f);
            Assert.IsTrue(round.GetTile(1).IsRemoved);
            Assert.IsTrue(round.GetTile(2).IsRemoved);
        }

        [UnityTest]
        public IEnumerator HoldDisablesPartialCoverUntilUndoRestoresIt()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 1,
                    DrawCount = 1,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("spade", TileState.Left),
                    ("spade", TileState.Right),
                    ("diamond", TileState.Complete),
                    ("club", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            _controller.TapTile(GetView(3));
            yield return new WaitForSeconds(0.25f);

            _controller.TapTile(GetView(2));
            yield return null;
            Assert.IsTrue(_controller.CanPressTile(1));

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            _controller.TapTile(GetView(4));
            yield return null;
            Click("Hold Hit Area");
            yield return new WaitForSeconds(0.25f);

            Assert.AreEqual(4, round.HoldTileId);
            _controller.TapTile(GetView(2));
            yield return null;
            Assert.IsFalse(_controller.CanPressTile(1));
            Assert.IsFalse(round.IsValidMatchTarget(2, 1));

            Click("Undo Button");
            yield return null;
            _controller.TapTile(GetView(2));
            yield return null;

            Assert.IsFalse(round.HoldTileId.HasValue);
            Assert.IsTrue(_controller.CanPressTile(1));
            Assert.IsTrue(round.IsValidMatchTarget(2, 1));
        }

        [UnityTest]
        public IEnumerator WasteFanPartialMatchUndoRestoresCoveredState()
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
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);

            var topWaste = GetView(2);
            var oneCoveredWaste = GetView(3);
            _controller.BeginDrag(topWaste);
            topWaste.transform.position = oneCoveredWaste.transform.position;
            _controller.EndDrag(topWaste);
            yield return null;

            CollectionAssert.AreEqual(new[] { 4 }, round.WastePile);
            Assert.IsTrue(round.GetTile(2).IsRemoved);
            Assert.IsTrue(round.GetTile(3).IsRemoved);

            Click("Undo Button");
            yield return null;

            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, round.WastePile);
            Assert.IsFalse(round.GetTile(2).IsRemoved);
            Assert.IsFalse(round.GetTile(3).IsRemoved);
            Assert.AreEqual(1, round.GetCoverInfo(3).Count);
            Assert.AreEqual(2, round.GetCoverInfo(3).SingleCoveringTileId);
            Assert.IsTrue(_controller.CanDragTile(2));
            Assert.IsFalse(_controller.CanDragTile(3));
        }

        [UnityTest]
        public IEnumerator RedrawPenaltyAppearsNegativeInExpandedBreakdown()
        {
            Click("Campaign Level 1");
            yield return null;
            var round = GetRound();
            var move = FindAvailableMove(round);

            if (move.SecondId.HasValue)
            {
                _controller.TapTile(GetView(move.FirstId));
                yield return null;
                _controller.TapTile(GetView(move.SecondId.Value));
            }
            else
            {
                _controller.TapTile(GetView(move.FirstId));
            }

            yield return null;
            Assert.Greater(round.Scoring.Score, 0);

            for (var i = 0; i < 9; i++)
            {
                Click("Draw Hit Area");
                yield return null;
            }

            Assert.AreEqual(50, round.Scoring.State.RedrawPenalty);

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return null;
            Click("Breakdown Toggle Button");
            yield return null;

            Assert.AreEqual("-50", GetBreakdownRedrawText().text);
        }

        private void Click(string objectName)
        {
            var target = FindTransform(objectName).GetComponent<PrototypeClickTarget>();
            Assert.IsNotNull(target, objectName + " needs a PrototypeClickTarget.");
            target.InvokeClick();
        }

        private static bool IsActive(string objectName)
        {
            return FindTransform(objectName).gameObject.activeSelf;
        }

        private static Transform FindTransform(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform.name == objectName)
                {
                    return transform;
                }
            }

            Assert.Fail("Could not find transform named " + objectName + ".");
            return null;
        }

        private GameRound GetRound()
        {
            return GetField<GameRound>("_round");
        }

        private bool GetEnded()
        {
            return GetField<bool>("_ended");
        }

        private float GetRemainingSeconds()
        {
            return GetField<float>("_remainingSeconds");
        }

        private bool GetTimerRunning()
        {
            return GetField<bool>("_timerRunning");
        }

        private int GetVisualInputLockCount()
        {
            return GetField<int>("_visualInputLockCount");
        }

        private float GetProgressValue()
        {
            return GetField<float>("_progressValue");
        }

        private int GetProgressScore()
        {
            var method = typeof(SolitaireSummitPrototypeController).GetMethod("GetProgressScore", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing GetProgressScore.");
            return (int)method.Invoke(_controller, null);
        }

        private TextMeshPro GetTimerText()
        {
            return GetField<TextMeshPro>("_timerText");
        }

        private TextMeshPro GetBreakdownToggleText()
        {
            return GetField<TextMeshPro>("_breakdownToggleText");
        }

        private TextMeshPro GetBreakdownRedrawText()
        {
            return GetField<TextMeshPro>("_breakdownRedrawText");
        }

        private TextMeshPro GetTestSummaryText()
        {
            return GetField<TextMeshPro>("_testSummaryText");
        }

        private TextMeshPro GetResultsTestSummaryText()
        {
            return GetField<TextMeshPro>("_resultsTestSummaryText");
        }

        private PrototypeTileView GetView(int tileId)
        {
            var views = GetField<Dictionary<int, PrototypeTileView>>("_viewsByTileId");
            Assert.IsTrue(views.TryGetValue(tileId, out var view), "Missing tile view for tile " + tileId + ".");
            return view;
        }

        private static void AssertSelectedColor(PrototypeTileView view)
        {
            Assert.AreEqual(new Color(1f, 0.95f, 0.55f, 1f), view.SpriteRenderer.color);
        }

        private static void AssertUnselectedColor(PrototypeTileView view)
        {
            Assert.AreEqual(Color.white, view.SpriteRenderer.color);
        }

        private static void AssertMatchTargetColor(PrototypeTileView view)
        {
            Assert.AreEqual(new Color(0.82f, 1f, 0.72f, 1f), view.SpriteRenderer.color);
        }

        private static void AssertBlockedColor(PrototypeTileView view)
        {
            Assert.AreEqual(new Color(0.68f, 0.68f, 0.72f, 1f), view.SpriteRenderer.color);
        }

        private static Bounds RenderedBounds(IEnumerable<Transform> transforms)
        {
            var renderers = transforms
                .SelectMany(transform => transform.GetComponentsInChildren<Renderer>())
                .Where(renderer => renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                .ToList();

            Assert.IsNotEmpty(renderers, "Expected rendered objects for bounds check.");
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Count; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private void AssertPyramidCoveringTilesRenderAboveCoveredTiles()
        {
            var round = GetRound();
            for (var coveredSlot = 0; coveredSlot < round.Board.CoveredBySlots.Count; coveredSlot++)
            {
                var coveredTile = round.Tiles.FirstOrDefault(tile => tile.BoardSlot == coveredSlot && !tile.IsRemoved);
                if (coveredTile == null)
                {
                    continue;
                }

                var coveredOrder = GetView(coveredTile.Id).SpriteRenderer.sortingOrder;
                foreach (var coveringSlot in round.Board.CoveredBySlots[coveredSlot])
                {
                    var coveringTile = round.Tiles.FirstOrDefault(tile => tile.BoardSlot == coveringSlot && !tile.IsRemoved);
                    if (coveringTile == null)
                    {
                        continue;
                    }

                    var coveringOrder = GetView(coveringTile.Id).SpriteRenderer.sortingOrder;
                    Assert.Greater(
                        coveringOrder,
                        coveredOrder,
                        $"Tile in slot {coveringSlot} must render above covered slot {coveredSlot}.");
                }
            }
        }

        private void AssertLowerPyramidRowsRenderAboveHigherRows()
        {
            var round = GetRound();
            var boardTiles = round.Tiles
                .Where(tile => tile.BoardSlot.HasValue && !tile.IsRemoved)
                .Select(tile =>
                {
                    var (row, _) = round.Board.RowCol(tile.BoardSlot.Value);
                    return new
                    {
                        tile.Id,
                        Row = row,
                        Order = GetView(tile.Id).SpriteRenderer.sortingOrder
                    };
                })
                .ToList();

            foreach (var lowerTile in boardTiles)
            {
                foreach (var higherTile in boardTiles.Where(tile => tile.Row < lowerTile.Row))
                {
                    Assert.Greater(
                        lowerTile.Order,
                        higherTile.Order,
                        $"Lower row tile {lowerTile.Id} must render above higher row tile {higherTile.Id}.");
                }
            }
        }

        private void AssertHiddenPileTilesAreInactive(GameRound round)
        {
            var currentDraw = round.CurrentDraw();
            foreach (var tile in round.Tiles.Where(tile => tile.InDrawPile))
            {
                Assert.IsFalse(GetView(tile.Id).gameObject.activeSelf, $"Stock tile {tile.Id} should be hidden behind the draw stack renderer.");
            }

            foreach (var tileId in round.WastePile.Where(tileId => !currentDraw.Contains(tileId)))
            {
                Assert.IsFalse(GetView(tileId).gameObject.activeSelf, $"Buried waste tile {tileId} should not render in the play field.");
            }

            foreach (var tileId in currentDraw)
            {
                Assert.IsTrue(GetView(tileId).gameObject.activeSelf, $"Visible waste tile {tileId} should render in the fan.");
            }
        }

        private static TileInstance FirstHoldableTile(GameRound round)
        {
            var tile = round.Tiles.FirstOrDefault(candidate =>
                !candidate.IsRemoved &&
                candidate.Definition.State != TileState.Complete &&
                !round.IsBlocked(candidate.Id));

            Assert.IsNotNull(tile, "Expected at least one exposed non-complete tile.");
            return tile;
        }

        private static AvailableMove FindAvailableMove(GameRound round)
        {
            var exposed = round.Tiles
                .Where(tile => !tile.IsRemoved && !round.IsBlocked(tile.Id))
                .ToList();

            var complete = exposed.FirstOrDefault(tile => tile.Definition.State == TileState.Complete);
            if (complete != null)
            {
                return new AvailableMove(complete.Id, null);
            }

            for (var i = 0; i < exposed.Count; i++)
            {
                for (var j = i + 1; j < exposed.Count; j++)
                {
                    if (round.IsValidMatchTarget(exposed[i].Id, exposed[j].Id))
                    {
                        return new AvailableMove(exposed[i].Id, exposed[j].Id);
                    }
                }
            }

            Assert.Fail("Expected a legal exposed clear or match in the prototype seed.");
            return default;
        }

        private static LevelDefinition TestLevel()
        {
            return new LevelDefinition(
                id: 99,
                seed: "playmode-test",
                timeLimitSeconds: 240,
                oneStarScore: 2500,
                twoStarScore: 4500,
                threeStarScore: 7000,
                difficultyScore: 1.0);
        }

        private static List<TileDef> TileOrder(params (string Shape, TileState State)[] tiles)
        {
            return tiles.Select(tile => new TileDef(tile.Shape, tile.State)).ToList();
        }

        private static List<TileDef> RecycleTileOrder(int count)
        {
            var shapes = new[] { "spade", "club", "diamond", "heart", "fleur", "star" };
            var tiles = new List<TileDef>(count);
            for (var i = 0; i < count; i++)
            {
                tiles.Add(new TileDef(shapes[i % shapes.Length], i == 0 ? TileState.Complete : TileState.Right));
            }

            return tiles;
        }

        private static float RedrawVisualSettleSeconds(int count)
        {
            var duration = count <= 6
                ? PrototypeVisualMetrics.WasteRecycleSmallAnimationSeconds
                : count <= 14
                    ? PrototypeVisualMetrics.WasteRecycleMediumAnimationSeconds
                    : PrototypeVisualMetrics.WasteRecycleLargeAnimationSeconds;
            var stagger = count <= 6
                ? PrototypeVisualMetrics.WasteRecycleSmallStaggerSeconds
                : count <= 14
                    ? PrototypeVisualMetrics.WasteRecycleMediumStaggerSeconds
                    : PrototypeVisualMetrics.WasteRecycleLargeStaggerSeconds;

            return duration + Mathf.Max(0, count - 1) * stagger + 0.08f;
        }

        private T GetField<T>(string name)
        {
            var field = typeof(SolitaireSummitPrototypeController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name + ".");
            return (T)field.GetValue(_controller);
        }

        private void SetField(string name, object value)
        {
            var field = typeof(SolitaireSummitPrototypeController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name + ".");
            field.SetValue(_controller, value);
        }

        private void InvokePrivate(string name, params object[] args)
        {
            var method = typeof(SolitaireSummitPrototypeController).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing method " + name + ".");
            method.Invoke(_controller, args);
        }

        private void AssertWorld1GroundCoversViewport()
        {
            var plates = CollectWorld1GroundPlates();
            Assert.GreaterOrEqual(plates.Count, 3, "World 1 needs repeating ground plates.");

            var viewportTop = GetField<float>("_levelMapViewportTopY");
            var viewportBottom = GetField<float>("_levelMapViewportBottomY");
            var lowest = float.PositiveInfinity;
            var highest = float.NegativeInfinity;
            SpriteRenderer previous = null;
            foreach (var plate in plates.OrderBy(item => item.transform.position.y))
            {
                var bounds = plate.bounds;
                lowest = Mathf.Min(lowest, bounds.min.y);
                highest = Mathf.Max(highest, bounds.max.y);
                if (previous != null)
                {
                    Assert.LessOrEqual(bounds.min.y, previous.bounds.max.y + 0.05f);
                }

                previous = plate;
            }

            Assert.LessOrEqual(lowest, viewportBottom + 0.05f);
            Assert.GreaterOrEqual(highest, viewportTop - 0.05f);
        }

        private static List<SpriteRenderer> CollectWorld1GroundPlates()
        {
            const string prefix = "World 1 Ground Sheet ";
            var plates = new List<SpriteRenderer>();
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!transform.name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    continue;
                }

                var renderer = transform.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    plates.Add(renderer);
                }
            }

            return plates;
        }

        private static HashSet<int> CollectCampaignLevelIds()
        {
            const string prefix = "Campaign Level ";
            var levelIds = new HashSet<int>();
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!transform.name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    continue;
                }

                int levelId;
                if (int.TryParse(transform.name.Substring(prefix.Length), out levelId))
                {
                    levelIds.Add(levelId);
                }
            }

            return levelIds;
        }

        private static Transform TryFindTransform(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform.name == objectName)
                {
                    return transform;
                }
            }

            return null;
        }

        private readonly struct AvailableMove
        {
            public AvailableMove(int firstId, int? secondId)
            {
                FirstId = firstId;
                SecondId = secondId;
            }

            public int FirstId { get; }
            public int? SecondId { get; }
        }
    }
}

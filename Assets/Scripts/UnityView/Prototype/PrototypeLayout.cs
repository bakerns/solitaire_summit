using System;
using System.Collections.Generic;
using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public readonly struct PrototypePixelLayoutMetrics
    {
        public PrototypePixelLayoutMetrics(
            int viewportWidth,
            int tileLaneWidth,
            int tileVisualWidth,
            int horizontalGap,
            int[] rowLeftEdges,
            float worldUnitsPerPixel)
        {
            ViewportWidth = viewportWidth;
            TileLaneWidth = tileLaneWidth;
            TileVisualWidth = tileVisualWidth;
            HorizontalGap = horizontalGap;
            RowLeftEdges = rowLeftEdges;
            WorldUnitsPerPixel = worldUnitsPerPixel;
        }

        public int ViewportWidth { get; }
        public int TileLaneWidth { get; }
        public int TileVisualWidth { get; }
        public int HorizontalGap { get; }
        public int[] RowLeftEdges { get; }
        public float WorldUnitsPerPixel { get; }
        public bool IsValid => ViewportWidth > 0 && TileLaneWidth > 0 && HorizontalGap >= 0 && RowLeftEdges != null;
    }

    public readonly struct PrototypeLayout
    {
        public PrototypeLayout(
            Rect safeBounds,
            Vector3 drawPosition,
            Vector3 holdPosition,
            Vector3 undoPosition,
            Vector3 drawLabelPosition,
            Vector3 holdLabelPosition,
            Vector3 scorePosition,
            Vector3 timerPosition,
            Vector3 messagePosition,
            Vector3 endButtonPosition,
            Vector3 settingsButtonPosition,
            Vector3 dividerPosition,
            Vector3[] fanPositions,
            Vector3[] boosterPositions,
            Rect hudZone,
            Rect pyramidZone,
            Rect wasteFanZone,
            Rect controlsZone,
            Rect undoZone,
            Rect boosterTrayZone,
            float tileWidth,
            float tileVisualWidth,
            float tileHeight,
            float colSpacing,
            float rowSpacing,
            float pyramidStartY,
            float pyramidCenterX,
            float[] rowLeftEdges = null,
            PrototypePixelLayoutMetrics pixelMetrics = default)
        {
            SafeBounds = safeBounds;
            DrawPosition = drawPosition;
            HoldPosition = holdPosition;
            UndoPosition = undoPosition;
            DrawLabelPosition = drawLabelPosition;
            HoldLabelPosition = holdLabelPosition;
            ScorePosition = scorePosition;
            TimerPosition = timerPosition;
            MessagePosition = messagePosition;
            EndButtonPosition = endButtonPosition;
            SettingsButtonPosition = settingsButtonPosition;
            DividerPosition = dividerPosition;
            FanPositions = fanPositions;
            BoosterPositions = boosterPositions;
            HudZone = hudZone;
            PyramidZone = pyramidZone;
            WasteFanZone = wasteFanZone;
            ControlsZone = controlsZone;
            UndoZone = undoZone;
            BoosterTrayZone = boosterTrayZone;
            TileWidth = tileWidth;
            TileVisualWidth = tileVisualWidth;
            TileHeight = tileHeight;
            ColSpacing = colSpacing;
            RowSpacing = rowSpacing;
            PyramidStartY = pyramidStartY;
            PyramidCenterX = pyramidCenterX;
            RowLeftEdges = rowLeftEdges;
            PixelMetrics = pixelMetrics;
        }

        public Rect SafeBounds { get; }
        public Vector3 DrawPosition { get; }
        public Vector3 HoldPosition { get; }
        public Vector3 UndoPosition { get; }
        public Vector3 DrawLabelPosition { get; }
        public Vector3 HoldLabelPosition { get; }
        public Vector3 ScorePosition { get; }
        public Vector3 TimerPosition { get; }
        public Vector3 MessagePosition { get; }
        public Vector3 EndButtonPosition { get; }
        public Vector3 SettingsButtonPosition { get; }
        public Vector3 DividerPosition { get; }
        public Vector3[] FanPositions { get; }
        public Vector3[] BoosterPositions { get; }
        public Rect HudZone { get; }
        public Rect PyramidZone { get; }
        public Rect WasteFanZone { get; }
        public Rect ControlsZone { get; }
        public Rect UndoZone { get; }
        public Rect BoosterTrayZone { get; }
        public float TileWidth { get; }
        public float TileVisualWidth { get; }
        public float TileHeight { get; }
        public float ColSpacing { get; }
        public float RowSpacing { get; }
        public float PyramidStartY { get; }
        public float PyramidCenterX { get; }
        public PrototypePixelLayoutMetrics PixelMetrics { get; }
        private float[] RowLeftEdges { get; }

        public float PyramidBottomY(BoardLayout board)
        {
            return PyramidStartY - (board.RowCount - 1) * RowSpacing;
        }

        public Rect PyramidBounds(BoardLayout board)
        {
            var bottomLeft = BoardPosition(board, board.RowCount - 1, 0);
            var bottomRight = BoardPosition(board, board.RowCount - 1, board.RowCounts[board.RowCount - 1] - 1);
            var xMin = bottomLeft.x - TileWidth * 0.5f;
            var xMax = bottomRight.x + TileWidth * 0.5f;
            var yMax = PyramidStartY + TileHeight * 0.5f;
            var yMin = PyramidBottomY(board) - TileHeight * 0.5f;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        public Rect WasteFanBounds()
        {
            return BoundsAround(FanPositions, TileWidth, TileHeight);
        }

        public float DrawHoldCabinWidth => PrototypeVisualMetrics.DrawHoldCabinWidthFor(TileWidth);
        public float DrawHoldCabinHeight => PrototypeVisualMetrics.DrawHoldCabinHeightFor(TileWidth);
        public float DrawHoldWellWidth => PrototypeVisualMetrics.DrawHoldWellWidthFor(TileWidth);
        public float DrawHoldWellHeight => PrototypeVisualMetrics.DrawHoldWellHeightFor(TileWidth);
        public float DrawHoldWellOffsetY => PrototypeVisualMetrics.DrawHoldWellOffsetYFor(TileWidth);

        public Vector3 DrawCabinPosition => DrawPosition + new Vector3(0f, DrawHoldWellOffsetY, 0f);

        public Vector3 HoldCabinPosition => HoldPosition + new Vector3(0f, DrawHoldWellOffsetY, 0f);

        public Rect DrawBounds()
        {
            return BoundsAround(DrawCabinPosition, DrawHoldCabinWidth, DrawHoldCabinHeight);
        }

        public Rect HoldBounds()
        {
            return BoundsAround(HoldCabinPosition, DrawHoldCabinWidth, DrawHoldCabinHeight);
        }

        public Rect ProgressBounds()
        {
            return Rect.MinMaxRect(
                DividerPosition.x - PrototypeVisualMetrics.ProgressBarWidth * 0.5f,
                DividerPosition.y - PrototypeVisualMetrics.ProgressBarTrackHeight * 0.5f,
                DividerPosition.x + PrototypeVisualMetrics.ProgressBarWidth * 0.5f,
                DividerPosition.y + PrototypeVisualMetrics.ProgressBarTrackHeight * 0.5f);
        }

        public Vector3 BoardPosition(BoardLayout board, int row, int col)
        {
            var x = RowLeftEdges != null && row >= 0 && row < RowLeftEdges.Length
                ? RowLeftEdges[row] + TileWidth * 0.5f + col * ColSpacing
                : PyramidCenterX + (col - (board.RowCounts[row] - 1) * 0.5f) * ColSpacing;
            var y = PyramidStartY - row * RowSpacing;
            return new Vector3(x, y, 0f);
        }

        private static Rect BoundsAround(Vector3 center, float width, float height)
        {
            return Rect.MinMaxRect(
                center.x - width * 0.5f,
                center.y - height * 0.5f,
                center.x + width * 0.5f,
                center.y + height * 0.5f);
        }

        private static Rect BoundsAround(IReadOnlyList<Vector3> centers, float width, float height)
        {
            var xMin = float.MaxValue;
            var yMin = float.MaxValue;
            var xMax = float.MinValue;
            var yMax = float.MinValue;
            for (var i = 0; i < centers.Count; i++)
            {
                var bounds = BoundsAround(centers[i], width, height);
                xMin = Mathf.Min(xMin, bounds.xMin);
                yMin = Mathf.Min(yMin, bounds.yMin);
                xMax = Mathf.Max(xMax, bounds.xMax);
                yMax = Mathf.Max(yMax, bounds.yMax);
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        public static PrototypeLayout Calculate(BoardLayout board, float worldWidth, float worldHeight)
        {
            return Calculate(board, worldWidth, worldHeight, 0);
        }

        public static PrototypeLayout Calculate(BoardLayout board, float worldWidth, float worldHeight, int viewportPixelWidth)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var safe = new Rect(-worldWidth * 0.5f, -worldHeight * 0.5f, worldWidth, worldHeight);
            var top = safe.yMax;
            var bottom = safe.yMin;
            var left = safe.xMin;
            var right = safe.xMax;

            var timerHeight = PrototypeVisualMetrics.TimerPlaqueHeight;
            var timer = new Vector3(0f, top - PrototypeVisualMetrics.HudTopSafeInset - timerHeight * 0.5f, 0f);
            var timerBottom = timer.y - timerHeight * 0.5f;
            var divider = new Vector3(
                0f,
                timerBottom - PrototypeVisualMetrics.HudTimerToProgressGap - PrototypeVisualMetrics.ProgressBarTrackHeight * 0.5f,
                0f);
            var score = new Vector3(0f, divider.y + 0.005f, 0f);
            var message = new Vector3(0f, divider.y - PrototypeVisualMetrics.ProgressBarTrackHeight * 0.55f, 0f);

            var hudButtonOuterMargin = Mathf.Max(0.18f, worldWidth * 0.028f);
            var endCabinHalfWidth = PrototypeVisualMetrics.EndCabinSize.x * 0.5f;
            var settingsHalfWidth = PrototypeVisualMetrics.SettingsButtonSize.x * 0.5f;
            var hudButtonY = timer.y;
            var end = new Vector3(left + hudButtonOuterMargin + endCabinHalfWidth, hudButtonY, 0f);
            var settings = new Vector3(right - hudButtonOuterMargin - settingsHalfWidth, hudButtonY, 0f);

            var hudBottomY = divider.y - PrototypeVisualMetrics.ProgressBarTrackHeight * 0.5f - 0.18f;
            var playfieldTopY = hudBottomY;
            var pyramidTopY = playfieldTopY;
            const float fanGap = PrototypeVisualMetrics.PyramidToWasteFanGap;
            var controlsGap = Mathf.Max(0.16f, worldHeight * 0.008f);

            var tileWidthByWidth = (worldWidth - PrototypeVisualMetrics.PyramidColumnGap * (board.MaxRowCount - 1)) / board.MaxRowCount;
            var tileWidth = Mathf.Max(0.78f, tileWidthByWidth);
            var tileVisualWidth = tileWidth;
            var tileHeight = tileWidth * PrototypeVisualMetrics.TileAspect;
            var horizontalGap = Mathf.Max(0f, (worldWidth - board.MaxRowCount * tileWidth) / Mathf.Max(1, board.MaxRowCount - 1));
            var rowLeftEdges = default(float[]);
            var pixelMetrics = default(PrototypePixelLayoutMetrics);
            if (viewportPixelWidth > 0)
            {
                var worldUnitsPerPixel = worldWidth / viewportPixelWidth;
                var gapPixels = PixelPerfectGapForViewport(viewportPixelWidth);
                var maxTilePixels = PixelPerfectTileLaneForViewport(viewportPixelWidth, board.MaxRowCount, gapPixels);
                var visualTilePixels = Mathf.Max(1, maxTilePixels - PrototypeVisualMetrics.PyramidTileVisualInsetPixels);
                tileWidth = Mathf.Max(0.78f, maxTilePixels * worldUnitsPerPixel);
                tileVisualWidth = Mathf.Max(0.1f, visualTilePixels * worldUnitsPerPixel);
                tileHeight = tileWidth * PrototypeVisualMetrics.TileAspect;
                horizontalGap = gapPixels * worldUnitsPerPixel;
                rowLeftEdges = new float[board.RowCount];
                var rowLeftEdgePixels = new int[board.RowCount];
                for (var row = 0; row < board.RowCount; row++)
                {
                    var rowCount = board.RowCounts[row];
                    var rowPixelWidth = rowCount * maxTilePixels + Mathf.Max(0, rowCount - 1) * gapPixels;
                    var rowLeftPixels = (viewportPixelWidth - rowPixelWidth) / 2;
                    rowLeftEdgePixels[row] = rowLeftPixels;
                    rowLeftEdges[row] = left + rowLeftPixels * worldUnitsPerPixel;
                }

                pixelMetrics = new PrototypePixelLayoutMetrics(
                    viewportPixelWidth,
                    maxTilePixels,
                    visualTilePixels,
                    gapPixels,
                    rowLeftEdgePixels,
                    worldUnitsPerPixel);
            }

            var cabinWidth = PrototypeVisualMetrics.DrawHoldCabinWidthFor(tileWidth);
            var cabinHeight = PrototypeVisualMetrics.DrawHoldCabinHeightFor(tileWidth);
            var wellOffsetY = PrototypeVisualMetrics.DrawHoldWellOffsetYFor(tileWidth);
            var cabinExtentBelowWell = cabinHeight * 0.5f - wellOffsetY;
            var boosterBottomPad = Mathf.Max(
                PrototypeVisualMetrics.PlayBoosterTrayMinBottomPad,
                worldHeight * PrototypeVisualMetrics.PlayBoosterTrayBottomPadAsHeight);
            var boosterWellSize = PrototypeVisualMetrics.PlayBoosterWellSize;
            var boosterY = bottom + boosterBottomPad + boosterWellSize.y * 0.5f;
            var boosterWellTop = boosterY + boosterWellSize.y * 0.5f;
            var undo = new Vector3(
                0f,
                boosterWellTop + PrototypeVisualMetrics.UndoAboveBoosterGap + PrototypeVisualMetrics.UndoButtonSize.y * 0.5f,
                0f);
            var undoTop = undo.y + PrototypeVisualMetrics.UndoButtonSize.y * 0.5f;
            var controlsY = undoTop + PrototypeVisualMetrics.DrawHoldAboveUndoPad;
            var sideInset = Mathf.Min(
                cabinWidth * 0.5f + PrototypeVisualMetrics.DrawHoldEdgePad,
                worldWidth * 0.5f - 0.02f);
            var draw = new Vector3(left + sideInset, controlsY, 0f);
            var hold = new Vector3(right - sideInset, controlsY, 0f);
            var boosterPositions = new Vector3[PrototypeVisualMetrics.PlayBoosterSlotCount];
            var boosterMid = (boosterPositions.Length - 1) * 0.5f;
            for (var i = 0; i < boosterPositions.Length; i++)
            {
                boosterPositions[i] = new Vector3(
                    (i - boosterMid) * PrototypeVisualMetrics.PlayBoosterSlotSpacing,
                    boosterY,
                    0f);
            }

            var cabinTopY = controlsY + wellOffsetY + cabinHeight * 0.5f;
            var cabinBottomY = controlsY - cabinExtentBelowWell;
            var labelY = cabinTopY + PrototypeVisualMetrics.DrawHoldLabelGap;
            var drawLabel = new Vector3(draw.x, labelY, 0f);
            var holdLabel = new Vector3(hold.x, labelY, 0f);
            var controlsTopY = labelY + PrototypeVisualMetrics.DrawHoldLabelSize * 0.5f + 0.03f;

            var colSpacing = tileWidth + horizontalGap;
            var pyramidStartY = pyramidTopY - tileHeight * 0.5f;
            var lowestPyramidCenterY = controlsTopY + controlsGap + tileHeight * (1.5f + PrototypeVisualMetrics.FanDropAsTileHeight) + fanGap;
            var fillRowSpacing = board.RowCount > 1
                ? Mathf.Max(0.01f, (pyramidStartY - lowestPyramidCenterY) / (board.RowCount - 1))
                : 0f;
            var rowSpacing = fillRowSpacing * PrototypeVisualMetrics.PyramidFillSpacingScale;
            var pyramidBottomY = pyramidStartY - (board.RowCount - 1) * rowSpacing;

            var fanSpread = tileWidth * PrototypeVisualMetrics.FanSpreadAsTileWidth;
            var fanDrop = tileHeight * PrototypeVisualMetrics.FanDropAsTileHeight;
            var fanCenterY = pyramidBottomY - tileHeight - fanGap;

            var fan = new[]
            {
                new Vector3(-fanSpread, fanCenterY - fanDrop, 0f),
                new Vector3(0f, fanCenterY, 0f),
                new Vector3(fanSpread, fanCenterY - fanDrop, 0f)
            };

            var pyramidBounds = Rect.MinMaxRect(
                -worldWidth * 0.5f,
                pyramidBottomY - tileHeight * 0.5f,
                worldWidth * 0.5f,
                pyramidTopY);
            var fanBounds = BoundsAround(fan, tileWidth, tileHeight);
            var hudZone = Rect.MinMaxRect(left, hudBottomY, right, top);
            var pyramidZone = Rect.MinMaxRect(left, fanBounds.yMax + fanGap, right, playfieldTopY);
            var wasteFanZone = Rect.MinMaxRect(left, controlsTopY, right, pyramidBounds.yMin - fanGap);
            var undoBottom = undo.y - PrototypeVisualMetrics.UndoButtonSize.y * 0.5f;
            var controlsZoneBottom = Mathf.Min(cabinBottomY - 0.04f, undoBottom - 0.04f);
            var controlsZone = Rect.MinMaxRect(left, controlsZoneBottom, right, controlsTopY);
            var boosterTrayZone = Rect.MinMaxRect(
                left,
                boosterY - boosterWellSize.y * 0.5f - 0.04f,
                right,
                boosterY + boosterWellSize.y * 0.5f + 0.04f);
            var undoZone = Rect.MinMaxRect(left, bottom, right, Mathf.Min(controlsZone.yMin, boosterTrayZone.yMin));

            return new PrototypeLayout(
                safe,
                draw,
                hold,
                undo,
                drawLabel,
                holdLabel,
                score,
                timer,
                message,
                end,
                settings,
                divider,
                fan,
                boosterPositions,
                hudZone,
                pyramidZone,
                wasteFanZone,
                controlsZone,
                undoZone,
                boosterTrayZone,
                tileWidth,
                tileVisualWidth,
                tileHeight,
                colSpacing,
                rowSpacing,
                pyramidStartY,
                0f,
                rowLeftEdges,
                pixelMetrics);
        }

        private static int PixelPerfectGapForViewport(int viewportPixelWidth)
        {
            return viewportPixelWidth % 2 == 0
                ? PrototypeVisualMetrics.PyramidEvenViewportGapPixels
                : PrototypeVisualMetrics.PyramidOddViewportGapPixels;
        }

        private static int PixelPerfectTileLaneForViewport(int viewportPixelWidth, int maxRowCount, int gapPixels)
        {
            var tilePixels = Mathf.FloorToInt((viewportPixelWidth - gapPixels * (maxRowCount - 1)) / (float)maxRowCount);
            var targetParity = viewportPixelWidth & 1;
            while (tilePixels > 1 && (tilePixels & 1) != targetParity)
            {
                tilePixels--;
            }

            return Mathf.Max(1, tilePixels);
        }
    }
}

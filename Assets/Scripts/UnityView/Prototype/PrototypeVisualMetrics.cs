using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class PrototypeVisualMetrics
    {
        public const float TargetPortraitAspect = 9f / 19.5f;
        public const float PortraitWorldHeight = 20f;
        public const float HomeNavHeightFraction = 0.10f;
        public const float HomeNavLabelSize = 0.34f;
        public const float HomeNavLabelMinSize = 0.20f;
        public const float HomeNavLabelWidthFraction = 0.92f;
        public const float HomeNavLabelFitHeightFraction = 0.58f;
        public const float HomeHeaderBelowSafePad = 0.32f;
        public const float HomeHeaderSideInset = 0.38f;
        // iPhone 16 Pro (402×874 pt): top safe-area inset 62 pt, status bar 54 pt.
        // Compact Dynamic Island is ~126×37 pt, centered, ~12 pt from the top.
        // Center HUD (coins) always clears this band, even when Screen.safeArea
        // is missing in the editor. Lives and gear share that same row.
        public const float IphonePortraitHeightPoints = 874f;
        public const float IphoneDynamicIslandTopSafePoints = 62f;
        public const float HomeHeaderLabelSize = 0.546f;
        public const float HomeHeaderLabelMinSize = 0.26f;
        public const float HomeHeaderIconSize = 1.20f;
        public const float HomeHeaderGearSize = 1.20f;
        public const float HomeHeaderRibbonHeight = 0.754f;
        public const float HomeHeaderRibbonMinWidth = 1.846f;
        public const float HomeHeaderRibbonRightPad = 0.26f;
        public const float HomeHeaderRibbonTextPad = 0.078f;
        // Fraction of the icon's visual width that sits on the cream.
        // High enough that the left capsule cap stays under the icon, not in the gap.
        public const float HomeHeaderIconOnRibbon = 0.55f;
        public const float HomeHeaderChromeToRimPad = 0.46f;
        public const float HomeHeaderRailOverlap = 0.06f;
        public const float HomeHeaderRailOverhang = 0.32f;
        public const float HomeGridPadX = 0.38f;
        public const float HomeGridGap = 0.30f;
        public const float HomeGridHeaderGap = 0.48f;
        public const float HomeGridNavGap = 0.48f;
        public const float HomeGridMaxHeightToWidth = 1f;
        public const float HomeGridLabelSize = 0.48f;
        public const float HomeGridLabelMinSize = 0.20f;
        public const float HomeGridLabelBottomInset = 0.10f;
        public const float HomeGridLabelWidthFraction = 0.78f;
        public const float HomeGridLabelFitHeightFraction = 0.22f;
        public const float HomeGridLevelLabelWidthFraction = 0.90f;
        public const float HomeGridLevelLabelMinSize = 0.20f;
        // Cropped plaque sprite UVs (Unity y-up): recessed icon pad and label shelf.
        public static readonly Vector4 HomePlaquePadMinMax = new Vector4(0.18f, 0.270f, 0.82f, 0.850f);
        public static readonly Vector4 HomePlaqueShelfMinMax = new Vector4(0.14f, 0.082f, 0.86f, 0.198f);
        public const float HomeGridIconPadFill = 0.76f;
        public const float HomeGridIconSize = 0.52f;
        public const float HomeGridIconCenterY = 0.10f;
        public const float HomeIconBounceAmplitude = 0.040f;
        public const float HomeIconBounceSeconds = 2.55f;
        public const float HomeIconRocketAmplitude = 0.052f;
        public const float HomeIconRocketSeconds = 2.35f;
        public const float HomeIconCoinSpinMinSeconds = 5f;
        public const float HomeIconCoinSpinMaxSeconds = 7f;
        public const float HomeIconCoinSpinDuration = 0.74f;
        public const float HomeIconWheelRestMinSeconds = 5f;
        public const float HomeIconWheelRestMaxSeconds = 8f;

        public const float StoreSectionLabelSize = 0.65f;
        public const float StoreSectionLabelMinSize = 0.45f;
        public const float StoreSectionLabelHeight = 0.95f;
        public const float StoreWellTopInset = 0.42f;
        public const float StoreCardGap = 0.20f;
        public const float StoreSectionGap = 0.40f;
        public const float StoreCardPad = 0.18f;
        public const float StoreCardInnerGap = 0.10f;
        public const float StoreFeaturedHeight = 2.86f;
        public const float StoreCoinPackHeight = 3.58f;
        public const float StoreRowHeight = 1.92f;
        public const float StoreBundleRowContentWidth = 1210f;
        public const float StoreBundleRowContentHeight = 512f;
        public const float StoreBundleRowHeightToWidth = StoreBundleRowContentHeight / StoreBundleRowContentWidth;
        public static readonly Vector4 StoreBundleRowSapphireMinMax = new Vector4(0.074f, 0.180f, 0.625f, 0.820f);
        public static readonly Vector4 StoreBundleRowBuyMinMax = new Vector4(0.672f, 0.359f, 0.917f, 0.641f);
        public const float StoreRestoreHeight = 0.88f;
        public const float StoreBuyPillWidth = 2.18f;
        public const float StoreBuyPillHeight = 0.74f;
        public const float StoreTitleSize = 0.26f;
        public const float StoreKitTitleSize = 0.338f;
        public const float StoreSubtitleSize = 0.20f;
        public const float StoreKitQtySize = 0.40f;
        public const float StoreBuyLabelSize = 0.26f;
        public const float StoreKitBuyLabelSize = 0.52f;
        public const float StoreKitWeeklyBuyLabelSize = 0.32f;
        public const float StoreTitleLineHeight = 0.32f;
        public const float StoreSubtitleLineHeight = 0.24f;
        public const float StoreGrantLineHeight = 0.46f;
        public const float StoreDragSlop = 0.10f;

        public const float MissionTitleSize = 0.40f;
        public const float MissionTitleMinSize = 0.22f;
        public const float MissionTitleHeight = 0.48f;
        public const float MissionTimerSize = 0.20f;
        public const float MissionTimerHeight = 0.28f;
        public const float MissionHeroHeight = 2.16f;
        public const float MissionHeroGap = 0.10f;
        public const float MissionHeroRocketSize = 1.28f;
        public static readonly Vector2 MissionTimerPillSize = new Vector2(3.46f, 0.46f);
        public const float MissionRailHeight = 2.00f;
        public const float MissionRailGap = 0.12f;
        public const float MissionRailTrackHeight = 0.34f;
        public const float MissionNodeSize = 1.10f;
        public const float MissionStageIconSize = 0.58f;
        public const float MissionStageLabelSize = 0.22f;
        public const float MissionStageLabelHeight = 0.28f;
        public const float MissionRowHeight = 1.56f;
        public const float MissionRowGap = 0.10f;
        public const float MissionPipSize = 0.42f;
        public const float MissionRowRewardSize = 0.52f;
        public const float MissionProgressBarHeight = 0.30f;
        public const float MissionBadgeSize = 0.46f;
        public static readonly Vector2 MissionClaimSize = new Vector2(1.72f, 0.56f);
        public const float ProfileTitleSize = 0.36f;
        public const float ProfileTitleHeight = 0.46f;
        public const float ProfileCardHeight = 2.00f;
        public const float ProfileChipHeight = 1.12f;
        public const float ProfileRowHeight = 0.90f;
        public const float ProfileRowGap = 0.10f;
        public const float ProfileAvatarSize = 1.10f;
        public static readonly Vector2 ProfileToggleSize = new Vector2(1.56f, 0.56f);
        public const float StatsTitleSize = 0.36f;
        public const float StatsTitleHeight = 0.46f;
        public const float StatsChipHeight = 1.00f;
        public const float StatsCardHeight = 1.36f;
        public const float StatsSectionLabelSize = 0.16f;
        public const float StatsValueSize = 0.28f;
        public const float StatsCaptionSize = 0.14f;
        public const float StatsRowGap = 0.10f;
        public const int StoreCardSortingOrder = 320;
        public const int StoreIconSortingOrder = 328;
        public const int StoreLabelSortingOrder = 332;
        public const int StoreBuySortingOrder = 336;
        public const int HomeHeaderFeltSortingOrder = 348;
        public const int HomeHeaderRailSortingOrder = 349;

        public const float FeltLampWidth = 12.4f;
        public const float FeltLampHeight = 11.0f;
        public const float FeltLampWanderXSeconds = 16f;
        public const float FeltLampWanderYSeconds = 19.5f;
        public const float FeltLampWanderXDetailSeconds = 27.5f;
        public const float FeltLampWanderYDetailSeconds = 13.2f;
        public const float FeltLampWanderInsetX = 0.40f;
        public const float FeltLampWanderInsetY = 0.70f;
        public const float HomeFeltLampOpacity = 0.46f;
        public const float PlayFeltLampOpacity = 0.22f;
        public const int FeltSheenBandCount = 0;
        public const float FeltSheenWidth = 18.5f;
        public const float FeltSheenThickness = 6.2f;
        public const float FeltSheenTravelSeconds = 11f;
        public const float FeltSheenTravelSpan = 24f;
        public const float HomeFeltSheenOpacity = 0.34f;
        public const float PlayFeltSheenOpacity = 0.16f;
        public const int FeltRipplePoolCount = 4;
        public const float FeltRippleDuration = 0.72f;
        public const float FeltRippleStartSize = 1.15f;
        public const float FeltRippleEndSize = 5.6f;
        public const float HomeFeltRippleOpacity = 0.58f;
        public const float PlayFeltRippleOpacity = 0.32f;

        public const float TileAspect = 1.49f;
        public const float TileSuitWidthFill = 0.73f;
        public const float TileSuitHeightFill = 0.84f;
        public const float PyramidColumnGap = 0f;
        public const int PyramidOddViewportGapPixels = 3;
        public const int PyramidEvenViewportGapPixels = 2;
        public const int PyramidTileVisualInsetPixels = 0;

        public const float ProgressBarWidth = 7.2f;
        public const float ProgressBarTrackHeight = 0.84f;
        public const float HudTopSafeInset = 1.945f;
        public const float TimerPlaqueWidth = 3.72f;
        public const float TimerPlaqueHeight = 1.14f;
        public const float HudLevelLabelSize = 0.24f;
        public const float HudTimerLabelSize = 0.63f;
        public const float HudLevelLabelLocalY = 0.42f;
        public const float HudTimerLabelLocalY = -0.18f;
        public const float HudTimerToProgressGap = 0.385f;
        public static readonly Vector2 EndCabinSize = new Vector2(2.84f, 0.88f);
        public static readonly Vector2 SettingsButtonSize = new Vector2(2.84f, 0.88f);
        public const float OverlayDialogWidthFraction = 0.80f;
        public const float OverlayDialogHeightToWidth = 0.76f;
        public const float OverlaySettingsWidthFraction = 0.84f;
        public const float OverlaySettingsHeightToWidth = 1088f / 787f;
        public const float OverlaySettingsTitleFracY = 0.13f;
        public const float OverlaySettingsCloseFracY = 0.88f;
        public static readonly float[] OverlaySettingsWellFracY = { 0.294f, 0.500f, 0.709f };
        public const float OverlayResultsWidthFraction = 0.82f;
        public const float OverlayResultsHeightToWidth = 1064f / 768f;
        public const float OverlayResultsCenterY = 0.90f;
        public const float OverlayResultsTitleFracY = 0.056f;
        public const float OverlayResultsRankGap = 0.42f;
        public const float OverlayResultsButtonsGap = 1.10f;
        public static readonly float[] OverlayResultsWellFracY =
        {
            0.130f, 0.268f, 0.392f, 0.488f, 0.585f, 0.680f, 0.777f, 0.873f
        };
        public const float OverlayTitleSize = 0.50f;
        public const float OverlayDialogTitleSize = 0.46f;
        public const float OverlayWellLabelSize = 0.28f;
        public const float OverlayWellValueSize = 0.34f;
        public const float OverlayFatWellValueSize = 0.40f;
        public const float OverlayBreakdownLabelSize = 0.24f;
        public const float OverlayBreakdownValueSize = 0.28f;
        public const float OverlayButtonLabelSize = 0.44f;
        public const float OverlayToggleLabelSize = 0.34f;
        public static readonly Vector2 OverlayDialogButtonSize = new Vector2(2.72f, 1.04f);
        public static readonly Vector2 OverlayToggleSize = new Vector2(2.12f, 0.92f);

        public const float DrawHoldCabinTextureWidth = 539f;
        public const float DrawHoldCabinTextureHeight = 776f;
        public const float DrawHoldWellPixelWidth = 422f;
        public const float DrawHoldWellPixelHeight = 633f;
        public const float DrawHoldWellCenterOffsetYPixels = 0f;
        public const float DrawHoldLabelSize = 0.39f;
        public const float DrawHoldLabelGap = 0.18f;
        public const float DrawHoldTileInset = 0.90f;
        public const float DrawHoldWellRestScale = 0.85f;
        public const float HoldReceiveAnimationSeconds = 0.18f;
        public const float HoldReceivePulseScale = 0.12f;
        public const float UndoButtonScale = 0.74f;

        public const float TextButtonHeight = 0.98f;
        public const float TextButtonLabelToHeight = 0.36f;
        public const float TextButtonHorizontalPadToHeight = 1.12f;
        public static readonly Vector2 HudTextButtonSize = new Vector2(2.72f, TextButtonHeight);
        public const float CapsuleButtonInnerFaceOffsetY = 0.035f;

        public const float PyramidToWasteFanGap = 0.83f;
        public const float FanSpreadAsTileWidth = 0.72f;
        public const float FanDropAsTileHeight = 0.06f;
        public const int PlayBoosterSlotCount = 3;
        public const float PlayBoosterIconSize = 0.843f;
        public const float PlayBoosterSlotSpacing = 1.022f;
        public const float PlayBoosterWellInnerPad = 0.14f;
        public const float DrawHoldEdgePad = 0.38f;
        public const float DrawHoldAboveUndoPad = 0.05f;
        public const float UndoAboveBoosterGap = 0.24f;
        public const float PyramidFillSpacingScale = 0.90f;
        public static readonly Vector2 UndoButtonSize = new Vector2(2.36f, 0.88f);

        public static Vector2 PlayBoosterWellSize
        {
            get
            {
                var width = (PlayBoosterSlotCount - 1) * PlayBoosterSlotSpacing + PlayBoosterIconSize + 0.70f;
                var height = (PlayBoosterIconSize + 0.50f) * 1.08f;
                return new Vector2(width, height);
            }
        }

        public static float PlayBoosterTrayHeight => PlayBoosterWellSize.y;
        public const float PlayBoosterTrayMinBottomPad = 0.14f;
        public const float PlayBoosterTrayBottomPadAsHeight = 0.010f;
        public const float PlayBoosterToControlsGap = 0.14f;

        public const float TileArrivalAnimationSeconds = 0.24f;
        public const float DrawSlideAnimationSeconds = 0.13f;
        public const float DrawSlideStaggerSeconds = 0.012f;
        public const float WasteFanBuryAnimationSeconds = 0.06f;
        public const float WasteRecycleSmallAnimationSeconds = 0.50f;
        public const float WasteRecycleMediumAnimationSeconds = 0.62f;
        public const float WasteRecycleLargeAnimationSeconds = 0.76f;
        public const float WasteRecycleSmallStaggerSeconds = 0.038f;
        public const float WasteRecycleMediumStaggerSeconds = 0.024f;
        public const float WasteRecycleLargeStaggerSeconds = 0.012f;
        public const float MatchSnapAnimationSeconds = 0.18f;
        public const float LastMatchSnapAnimationSeconds = 0.42f;
        public const float ClearCelebrationLastMatchSeconds = 0.45f;
        public const float ClearCelebrationSweepPresentSeconds = 0.10f;
        public const float ClearCelebrationSweepGatherSeconds = 0.20f;
        public const float ClearCelebrationSweepSeconds = 0.58f;
        public const float ClearCelebrationSweepStaggerSeconds = 0.05f;
        public const float ClearCelebrationMountainSeconds = 1.15f;
        public const float ClearCelebrationLockupSeconds = 0.80f;
        public const float ClearCelebrationHandoffSeconds = 0.55f;
        public const float MatchTargetScale = 1.12f;
        public const float TileSnapAnimationSeconds = 0.12f;
        public const float UncoverWakeSeconds = 0.30f;
        public const float UncoverWakeLift = 0.14f;
        public const float ButtonPressSquash = 0.92f;
        public const float ButtonPressOvershoot = 1.06f;
        public const float TilePressSquash = 0.92f;
        public const float TilePickupScale = 1.08f;
        public const float TilePickupLift = 0.16f;
        public const float TileDropSettleSeconds = 0.32f;
        public const float WellRestAnimationSeconds = 0.16f;
        public const float TileSelectedIdleBob = 0.028f;
        public const float TileSelectedIdleScale = 0.03f;
        public const float TimerUrgentSeconds = 30f;
        public const float TimerCriticalSeconds = 10f;
        public const float VisualInputLockSeconds = 0f;

        public static float TextButtonLabelSize(float buttonHeight)
        {
            return buttonHeight * TextButtonLabelToHeight;
        }

        public static float DrawHoldCabinWidthFor(float tileWidth)
        {
            var wellHeight = Mathf.Max(0.01f, tileWidth * DrawHoldWellRestScale * TileAspect / DrawHoldTileInset);
            return wellHeight * DrawHoldCabinTextureWidth / DrawHoldWellPixelHeight;
        }

        public static float DrawHoldCabinHeightFor(float tileWidth)
        {
            return DrawHoldCabinWidthFor(tileWidth) * DrawHoldCabinTextureHeight / DrawHoldCabinTextureWidth;
        }

        public static float DrawHoldWellWidthFor(float tileWidth)
        {
            return DrawHoldCabinWidthFor(tileWidth) * DrawHoldWellPixelWidth / DrawHoldCabinTextureWidth;
        }

        public static float DrawHoldWellHeightFor(float tileWidth)
        {
            return DrawHoldCabinHeightFor(tileWidth) * DrawHoldWellPixelHeight / DrawHoldCabinTextureHeight;
        }

        public static float DrawHoldWellOffsetYFor(float tileWidth)
        {
            return DrawHoldCabinHeightFor(tileWidth) * DrawHoldWellCenterOffsetYPixels / DrawHoldCabinTextureHeight;
        }

        public static float DrawHoldTileWidth(float playfieldTileWidth)
        {
            return playfieldTileWidth * DrawHoldWellRestScale;
        }

        public static bool UsesWellRestScale(TileZone zone)
        {
            return zone == TileZone.Hold || zone == TileZone.Stock;
        }

        public static float WellRestScale(float playfieldTileWidth)
        {
            if (playfieldTileWidth <= 0.001f)
            {
                return 1f;
            }

            return Mathf.Clamp(DrawHoldTileWidth(playfieldTileWidth) / playfieldTileWidth, 0.01f, 1f);
        }

        public static float TileWidthForZone(TileZone zone, float playfieldTileWidth)
        {
            return playfieldTileWidth;
        }

        public static float TileVisualWidthForZone(TileZone zone, float playfieldTileWidth, float playfieldVisualWidth)
        {
            return playfieldVisualWidth;
        }

        public static string CampaignLevelLabel(int levelId)
        {
            return "Level " + Mathf.Max(1, levelId);
        }

        public static float HomeGridIconFill(HomePlaqueIconIdle idle)
        {
            return 1f;
        }

        public static void HomePlaqueWellLocal(
            Vector4 minMax,
            Vector2 cell,
            out Vector3 center,
            out Vector2 size)
        {
            StoreWellLocal(minMax, cell.x, cell.y, 0f, out center, out size);
        }

        public static float HomeGridIconContainSize(Vector2 cell, HomePlaqueIconIdle idle)
        {
            HomePlaqueWellLocal(HomePlaquePadMinMax, cell, out _, out var pad);
            return Mathf.Min(pad.x, pad.y) * HomeGridIconPadFill;
        }

        public static float DynamicIslandTopWorldInset
        {
            get
            {
                return PortraitWorldHeight * (IphoneDynamicIslandTopSafePoints / IphonePortraitHeightPoints);
            }
        }

        public static float HomeHeaderCenterY(Camera camera)
        {
            return HomeHeaderCoinCenterY(camera);
        }

        public static float HomeHeaderDockBottom(float headerY)
        {
            return headerY - HomeHeaderGearSize * 0.5f - HomeHeaderChromeToRimPad;
        }

        public static float StoreKitRowHeight(float width)
        {
            return width * StoreBundleRowHeightToWidth;
        }

        public static void StoreWellLocal(
            Vector4 minMax,
            float width,
            float height,
            float padFraction,
            out Vector3 center,
            out Vector2 size)
        {
            var x0 = (minMax.x - 0.5f) * width;
            var x1 = (minMax.z - 0.5f) * width;
            var y0 = (minMax.y - 0.5f) * height;
            var y1 = (minMax.w - 0.5f) * height;
            var padX = (x1 - x0) * padFraction;
            var padY = (y1 - y0) * padFraction;
            x0 += padX;
            x1 -= padX;
            y0 += padY;
            y1 -= padY;
            center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, -0.03f);
            size = new Vector2(Mathf.Max(0.2f, x1 - x0), Mathf.Max(0.2f, y1 - y0));
        }

        public static void StoreViewport(
            float worldWidth,
            float worldHeight,
            float headerY,
            out float top,
            out float bottom,
            out float width)
        {
            var navTop = -worldHeight * 0.5f + worldHeight * HomeNavHeightFraction;
            top = HomeHeaderDockBottom(headerY);
            bottom = navTop + HomeGridNavGap * 0.35f;
            width = worldWidth - HomeGridPadX * 2f;
        }

        public static float HomeHeaderCoinCenterY(Camera camera)
        {
            var worldTop = PortraitWorldHeight * 0.5f;
            var liveInset = Mathf.Max(0f, worldTop - SafeTopWorldY(camera));
            var inset = Mathf.Max(liveInset, DynamicIslandTopWorldInset) + HomeHeaderBelowSafePad;
            return worldTop - inset - HomeHeaderIconSize * 0.5f;
        }

        public static float SafeTopWorldY(Camera camera)
        {
            var worldTop = PortraitWorldHeight * 0.5f;
            if (camera == null)
            {
                return worldTop;
            }

            var pixel = camera.pixelRect;
            if (pixel.height <= 1f)
            {
                return worldTop;
            }

            var safe = Screen.safeArea;
            var topPixel = Mathf.Min(safe.yMax, pixel.yMax);
            var viewportY = (topPixel - pixel.yMin) / pixel.height;
            var worldBottom = worldTop - PortraitWorldHeight;
            return Mathf.Lerp(worldBottom, worldTop, Mathf.Clamp01(viewportY));
        }
    }
}

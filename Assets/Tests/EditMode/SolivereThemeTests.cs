using NUnit.Framework;
using SolitaireSummit.Core;
using SolitaireSummit.UnityView.Prototype;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class SolivereThemeTests
    {
        [Test]
        public void LockedPaletteAndKitVersionDoNotDrift()
        {
            Assert.AreEqual("Solivere", SolivereTheme.ProductName);
            Assert.AreEqual("table-v2", SolivereTheme.KitVersion);
            Assert.AreEqual(22 / 255f, SolivereTheme.Felt.r, 0.002f);
            Assert.AreEqual(176 / 255f, SolivereTheme.Felt.g, 0.002f);
            Assert.AreEqual(82 / 255f, SolivereTheme.Felt.b, 0.002f);
            Assert.AreEqual(255 / 255f, SolivereTheme.Gold.r, 0.002f);
            Assert.AreEqual(198 / 255f, SolivereTheme.Gold.g, 0.002f);
            Assert.AreEqual(48 / 255f, SolivereTheme.Gold.b, 0.002f);
            Assert.AreEqual(226 / 255f, SolivereTheme.Life.r, 0.002f);
            Assert.AreEqual(140 / 255f, SolivereTheme.LifeDeep.r, 0.002f);
            Assert.AreEqual(28 / 255f, SolivereTheme.LifeDeep.g, 0.002f);
            Assert.AreEqual(38 / 255f, SolivereTheme.LifeDeep.b, 0.002f);
            Assert.AreEqual(36 / 255f, SolivereTheme.Navy.r, 0.002f);
            Assert.AreEqual(48 / 255f, SolivereTheme.Navy.g, 0.002f);
            Assert.AreEqual(124 / 255f, SolivereTheme.Navy.b, 0.002f);
            Assert.AreEqual(254 / 255f, SolivereTheme.Amber.r, 0.002f);
            Assert.AreEqual(154 / 255f, SolivereTheme.Amber.g, 0.002f);
            Assert.AreEqual(81 / 255f, SolivereTheme.Sapphire.r, 0.002f);
            Assert.AreEqual(200 / 255f, SolivereTheme.Sapphire.g, 0.002f);
            Assert.AreEqual(252 / 255f, SolivereTheme.Sapphire.b, 0.002f);
            Assert.AreEqual(0 / 255f, SolivereTheme.HeaderFelt.r, 0.002f);
            Assert.AreEqual(0 / 255f, SolivereTheme.HeaderFelt.g, 0.002f);
            Assert.AreEqual(255 / 255f, SolivereTheme.HeaderFelt.b, 0.002f);
            Assert.AreEqual(176 / 255f, SolivereTheme.Amethyst.r, 0.002f);
            Assert.AreEqual(82 / 255f, SolivereTheme.Amethyst.g, 0.002f);
            Assert.AreEqual(230 / 255f, SolivereTheme.Amethyst.b, 0.002f);
            Assert.AreEqual(48 / 255f, SolivereTheme.Spade.r, 0.002f);
            Assert.AreEqual(156 / 255f, SolivereTheme.Spade.g, 0.002f);
            Assert.AreEqual(84 / 255f, SolivereTheme.Club.r, 0.002f);
            Assert.AreEqual(204 / 255f, SolivereTheme.Club.g, 0.002f);
            Assert.AreEqual(252 / 255f, SolivereTheme.Diamond.r, 0.002f);
            Assert.AreEqual(120 / 255f, SolivereTheme.Diamond.g, 0.002f);
            Assert.AreEqual(252 / 255f, SolivereTheme.Heart.r, 0.002f);
            Assert.AreEqual(60 / 255f, SolivereTheme.Heart.g, 0.002f);
            Assert.AreEqual(144 / 255f, SolivereTheme.Fleur.r, 0.002f);
            Assert.AreEqual(84 / 255f, SolivereTheme.Fleur.g, 0.002f);
            Assert.AreEqual(252 / 255f, SolivereTheme.Star.r, 0.002f);
            Assert.AreEqual(204 / 255f, SolivereTheme.Star.g, 0.002f);
            Assert.AreEqual(0.22f, SolivereTheme.CornerRadiusFraction);
            Assert.AreEqual(125f, SolivereTheme.LightAngleDegrees);
        }

        [Test]
        public void FeltSpriteStaysOnTheTableGreen()
        {
            var sprite = PrototypeSpriteFactory.CreateFeltSprite();
            Assert.IsNotNull(sprite);
            var pixel = AverageCenterPixel(sprite.texture);
            Assert.AreEqual(SolivereTheme.Felt.r, pixel.r, 0.16f);
            Assert.AreEqual(SolivereTheme.Felt.g, pixel.g, 0.16f);
            Assert.AreEqual(SolivereTheme.Felt.b, pixel.b, 0.16f);
            Assert.Greater(pixel.g, pixel.r);
            Assert.Greater(pixel.g, pixel.b);
        }

        [Test]
        public void FeltSpriteIsFactoryEnamel()
        {
            var sprite = PrototypeSpriteFactory.CreateFeltSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("enamel_field", sprite.texture.name);
            var corner = sprite.texture.GetPixel(0, sprite.texture.height - 1);
            Assert.Greater(corner.g, corner.r);
            Assert.Greater(corner.g, corner.b);
        }

        [Test]
        public void HeaderEnamelIsTrueBlue()
        {
            var table = PrototypeSpriteFactory.CreateFeltSprite();
            var header = PrototypeSpriteFactory.CreateHeaderFeltSprite();
            Assert.IsNotNull(header);
            Assert.AreEqual("enamel_header", header.texture.name);
            Assert.AreNotSame(table, header);

            var body = AverageCenterPixel(table.texture);
            var band = AverageCenterPixel(header.texture);
            Assert.Greater(body.g, body.r);
            Assert.Greater(body.g, body.b);
            Assert.Greater(band.b, band.r);
            Assert.Greater(band.b, band.g);

            var shifted = SolivereTheme.RecolorFeltAsHeader(SolivereTheme.Felt);
            Assert.AreEqual(SolivereTheme.HeaderFelt.r, shifted.r, 0.02f);
            Assert.AreEqual(SolivereTheme.HeaderFelt.g, shifted.g, 0.02f);
            Assert.AreEqual(SolivereTheme.HeaderFelt.b, shifted.b, 0.02f);
            Assert.Greater(shifted.b, shifted.g);
        }

        [Test]
        public void HeaderFeltLampPoolIsASoftBlueLiftDisc()
        {
            var sprite = PrototypeSpriteFactory.CreateHeaderFeltLampPoolSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("felt_lamp_header", sprite.texture.name);
            var center = sprite.texture.GetPixel(sprite.texture.width / 2, sprite.texture.height / 2);
            Assert.Greater(center.a, 0.85f);
            Assert.Greater(center.b, center.r);
            Assert.Greater(center.b, center.g);
            var edge = sprite.texture.GetPixel(2, 2);
            Assert.Less(edge.a, 0.05f);
        }

        [Test]
        public void FeltLampPoolIsASoftLiftDisc()
        {
            var sprite = PrototypeSpriteFactory.CreateFeltLampPoolSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("felt_lamp", sprite.texture.name);
            var center = sprite.texture.GetPixel(sprite.texture.width / 2, sprite.texture.height / 2);
            Assert.Greater(center.a, 0.85f);
            Assert.Greater(center.g, center.r);
            Assert.Greater(center.g, center.b);
            Assert.Greater(center.r, SolivereTheme.FeltLift.r);
            var edge = sprite.texture.GetPixel(2, 2);
            Assert.Less(edge.a, 0.05f);
        }

        [Test]
        public void FeltSheenBandIsASoftLiftRamp()
        {
            var sprite = PrototypeSpriteFactory.CreateFeltSheenBandSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("felt_sheen", sprite.texture.name);
            var ridge = sprite.texture.GetPixel(sprite.texture.width / 2, sprite.texture.height / 2);
            Assert.Greater(ridge.a, 0.55f);
            Assert.Greater(ridge.g, ridge.r);
            Assert.Greater(ridge.g, ridge.b);
            var edge = sprite.texture.GetPixel(sprite.texture.width / 2, 1);
            Assert.Less(edge.a, 0.08f);
        }

        [Test]
        public void ManufacturedChromeAndDiscsUseTheLockedPalette()
        {
            Assert.IsNotNull(PrototypeSpriteFactory.CreateChromePillSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateTanRibbonSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateNavSheetSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateCoinDiscSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateLifeDiscSprite());
        }

        [Test]
        public void ChromePillIsASlicedStadiumButton()
        {
            var sprite = PrototypeSpriteFactory.CreateChromePillSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("pill", sprite.texture.name);
            Assert.Greater(sprite.border.x, 8f);
            Assert.Greater(sprite.border.y, 8f);
            var pixel = sprite.texture.GetPixel(
                (int)(sprite.rect.x + sprite.rect.width * 0.5f),
                (int)(sprite.rect.y + sprite.rect.height * 0.5f));
            Assert.Greater(pixel.a, 0.5f);
            Assert.AreEqual(SolivereTheme.Chrome.r, pixel.r, 0.12f);
            Assert.AreEqual(SolivereTheme.Chrome.g, pixel.g, 0.16f);
            Assert.AreEqual(SolivereTheme.Chrome.b, pixel.b, 0.12f);
        }

        [Test]
        public void TanRibbonIsASlicedIvoryCapsule()
        {
            var sprite = PrototypeSpriteFactory.CreateTanRibbonSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("ribbon", sprite.texture.name);
            Assert.Greater(sprite.border.x, 8f);
            Assert.Greater(sprite.border.y, 8f);
            var pixel = sprite.texture.GetPixel(
                (int)(sprite.rect.x + sprite.rect.width * 0.5f),
                (int)(sprite.rect.y + sprite.rect.height * 0.5f));
            Assert.Greater(pixel.a, 0.5f);
            Assert.AreEqual(SolivereTheme.Ivory.r, pixel.r, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.g, pixel.g, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.b, pixel.b, 0.22f);
            Assert.Less(pixel.r - pixel.b, 0.22f);
        }

        [Test]
        public void HomeTileIsABrightIvorySquareNotAGoldCapsule()
        {
            var sprite = PrototypeSpriteFactory.CreateHomeTileSprite();
            Assert.IsNotNull(sprite);
            Assert.AreEqual("plaque", sprite.texture.name);
            Assert.Less(sprite.border.x, sprite.rect.height * 0.40f);
            var rect = sprite.rect;
            var shelf = sprite.texture.GetPixel(
                (int)(rect.x + rect.width * 0.5f),
                (int)(rect.y + rect.height * 0.16f));
            Assert.AreEqual(SolivereTheme.Ivory.r, shelf.r, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.g, shelf.g, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.b, shelf.b, 0.22f);
            Assert.Less(shelf.r - shelf.b, 0.22f);

            var lift = sprite.texture.GetPixel(
                (int)(rect.x + rect.width * 0.22f),
                (int)(rect.y + rect.height * 0.78f));
            var shade = sprite.texture.GetPixel(
                (int)(rect.x + rect.width * 0.78f),
                (int)(rect.y + rect.height * 0.22f));
            Assert.Greater(lift.r + lift.g + lift.b, shade.r + shade.g + shade.b);

            var rim = sprite.texture.GetPixel(
                (int)(rect.x + rect.width * 0.03f),
                (int)(rect.y + rect.height * 0.5f));
            Assert.Greater(rim.a, 0.5f);
            Assert.Greater(rim.b, rim.r);
            Assert.Greater(rim.b, rim.g);
        }

        [Test]
        public void SpriteAlphaCentroidIsThePivotOnASolidDisc()
        {
            var sprite = PrototypeSpriteFactory.CreateSolidSprite(Color.white, 32, 32, 32f);
            var offset = PrototypeSpriteFactory.SpriteAlphaCentroidLocal(sprite);
            Assert.AreEqual(0f, offset.x, 0.02f);
            Assert.AreEqual(0f, offset.y, 0.02f);
        }

        [Test]
        public void NavBarIsOneChromeSheetWithAGoldTopRail()
        {
            var sprite = PrototypeSpriteFactory.CreateNavSheetSprite();
            Assert.IsNotNull(sprite);
            var texture = sprite.texture;
            var rect = sprite.rect;
            var face = texture.GetPixel(
                Mathf.RoundToInt(rect.x + rect.width * 0.125f),
                Mathf.RoundToInt(rect.y + rect.height * 0.45f));
            Assert.Greater(face.g, face.r);
            Assert.Greater(face.g, face.b);
            Assert.Less(face.r, 0.42f);

            var rail = texture.GetPixel(
                Mathf.RoundToInt(rect.x + rect.width * 0.125f),
                Mathf.RoundToInt(rect.y + rect.height * 0.97f));
            Assert.Greater(rail.r, rail.b);
            Assert.Greater(rail.g, 0.35f);
            Assert.Greater(rail.r, face.r);
        }

        [Test]
        public void NavPanelSpritesAreCropsOfTheSameSheet()
        {
            var sheet = PrototypeSpriteFactory.CreateNavSheetSprite();
            var rail = PrototypeSpriteFactory.CreateNavRailSprite();
            Assert.AreSame(sheet.texture, rail.texture);
            Assert.AreEqual(sheet.rect.x, rail.rect.x, 0.01f);
            Assert.AreEqual(sheet.rect.width, rail.rect.width, 0.01f);
            Assert.AreEqual(sheet.rect.yMax, rail.rect.yMax, 0.01f);

            Sprite previous = null;
            var covered = 0f;
            for (var i = 0; i < PrototypeSpriteFactory.NavPanelCount; i++)
            {
                var panel = PrototypeSpriteFactory.CreateNavPanelSprite(i);
                Assert.AreSame(sheet.texture, panel.texture);
                Assert.AreEqual(sheet.pixelsPerUnit, panel.pixelsPerUnit);
                Assert.AreEqual(sheet.rect.y, panel.rect.y, 0.01f);
                Assert.AreEqual(rail.rect.y, panel.rect.yMax, 0.01f);
                Assert.Less(panel.rect.height, sheet.rect.height);
                if (previous == null)
                {
                    Assert.AreEqual(sheet.rect.x, panel.rect.x, 0.01f);
                }
                else
                {
                    Assert.AreEqual(previous.rect.xMax, panel.rect.x, 0.01f);
                }

                covered += panel.rect.width;
                previous = panel;
            }

            Assert.AreEqual(sheet.rect.width, covered, 0.01f);
            Assert.AreEqual(sheet.rect.xMax, previous.rect.xMax, 0.01f);

            var railSample = sheet.texture.GetPixel(
                Mathf.RoundToInt(rail.rect.x + rail.rect.width * 0.125f),
                Mathf.RoundToInt(rail.rect.y + rail.rect.height * 0.55f));
            Assert.Greater(railSample.r, railSample.b);
            Assert.Greater(railSample.r, 0.32f);

            var bodySample = sheet.texture.GetPixel(
                Mathf.RoundToInt(previous.rect.x + previous.rect.width * 0.5f),
                Mathf.RoundToInt(previous.rect.y + previous.rect.height * 0.55f));
            Assert.Greater(bodySample.g, bodySample.r);
            Assert.Greater(bodySample.g, bodySample.b);
        }

        [Test]
        public void HomePlaqueIconsLoadFromTheTableKit()
        {
            Assert.AreEqual("calendar", PrototypeSpriteFactory.CreateCalendarIconSprite().texture.name);
            Assert.AreEqual("rocket", PrototypeSpriteFactory.CreateRocketIconSprite().texture.name);
            Assert.AreEqual("wheel", PrototypeSpriteFactory.CreateWheelIconSprite().texture.name);
            Assert.AreEqual("trophy", PrototypeSpriteFactory.CreateTrophyIconSprite().texture.name);
            Assert.AreEqual("store", PrototypeSpriteFactory.CreateStoreIconSprite().texture.name);
            var pouch = PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.CoinPouchId);
            Assert.AreEqual("pouch", pouch.texture.name);
            Assert.AreEqual("bag", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.CoinBagId).texture.name);
            Assert.AreEqual("chest", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.CoinChestId).texture.name);
            Assert.AreEqual("vault", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.CoinVaultId).texture.name);
            Assert.AreEqual("booster_auto", PrototypeSpriteFactory.CreateStoreSkuIconSprite("booster.auto_complete").texture.name);
            Assert.AreEqual("booster_streak", PrototypeSpriteFactory.CreateStoreSkuIconSprite("booster.streak_boost").texture.name);
            Assert.AreEqual("booster_shuffle", PrototypeSpriteFactory.CreateStoreSkuIconSprite("booster.pyramid_shuffle").texture.name);
            Assert.AreEqual("booster_time", PrototypeSpriteFactory.CreateStoreSkuIconSprite("booster.time_boost").texture.name);
            Assert.AreEqual("booster_bundle", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.TrailKitId).texture.name);
            Assert.AreEqual("coin_stack_1", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.StarterPackId).texture.name);
            Assert.AreEqual("coin_stack_2", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.BundleSatchelId).texture.name);
            Assert.AreEqual("coin_stack_3", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.BundleCaseId).texture.name);
            Assert.AreEqual("coin_stack_4", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.BundleTrunkId).texture.name);
            Assert.AreEqual("coin_stack_5", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.BundleStrongboxId).texture.name);
            Assert.AreEqual("coin_stack_1", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.WeeklyPassId).texture.name);
            Assert.AreEqual("coin_stack_2", PrototypeSpriteFactory.CreateStoreSkuIconSprite(StoreHub.WeeklyClubId).texture.name);
            var lifePack = PrototypeSpriteFactory.CreateStoreSkuIconSprite("life_pack");
            Assert.AreEqual("heart_life", lifePack.texture.name);
            Assert.AreEqual("Solivere/ui/store/pouch", PrototypeSpriteFactory.StoreSkuResourcePath(StoreHub.CoinPouchId));
            Assert.AreEqual("Solivere/ui/store/coin_stack_1", PrototypeSpriteFactory.StoreSkuResourcePath(StoreHub.StarterPackId));
            Assert.AreEqual("bundle_row", PrototypeSpriteFactory.CreateStoreBundleRowSprite().texture.name);
            Assert.AreEqual("Solivere/ui/store/booster_bundle", PrototypeSpriteFactory.StoreSkuResourcePath(StoreHub.TrailKitId));
            Assert.AreEqual("coin", PrototypeSpriteFactory.CreateCoinDiscSprite().texture.name);
            var heart = PrototypeSpriteFactory.CreateLifeDiscSprite();
            Assert.AreEqual("heart_life", heart.texture.name);
            var life = heart.texture.GetPixel(heart.texture.width / 2, heart.texture.height / 2);
            Assert.Greater(life.a, 0.5f);
            Assert.Greater(life.r, life.g);
            Assert.Greater(life.r, life.b);
            Assert.AreEqual(SolivereTheme.Life.r, life.r, 0.22f);
            Assert.AreEqual("spade_complete", PrototypeSpriteFactory.CreateShapeCompleteSprite("spade").texture.name);
            Assert.AreEqual("diamond_complete", PrototypeSpriteFactory.CreateShapeCompleteSprite("diamond").texture.name);
            Assert.AreEqual("club_complete", PrototypeSpriteFactory.CreateShapeCompleteSprite("club").texture.name);
            Assert.AreEqual(6, PrototypeSpriteFactory.ShapeCompleteCycle.Length);
            foreach (var shape in PrototypeSpriteFactory.ShapeCompleteCycle)
            {
                var complete = PrototypeSpriteFactory.CreateShapeCompleteSprite(shape);
                Assert.IsNotNull(complete, shape);
                Assert.AreEqual(shape + "_complete", complete.texture.name);
            }

            var gear = PrototypeSpriteFactory.CreateGearButtonSprite();
            Assert.IsNotNull(gear);
            Assert.AreEqual("gear_button", gear.texture.name);
        }

        [Test]
        public void OverlayPlatesLoadFromTheTableKit()
        {
            var dialog = PrototypeSpriteFactory.CreateOverlayDialogSprite();
            Assert.AreEqual("dialog", dialog.texture.name);
            Assert.Greater(dialog.border.x, 8f);
            Assert.Greater(dialog.border.y, 8f);
            Assert.AreEqual("settings", PrototypeSpriteFactory.CreateOverlaySettingsSprite().texture.name);
            Assert.AreEqual("results", PrototypeSpriteFactory.CreateOverlayResultsSprite().texture.name);
            Assert.AreEqual(0.76f, PrototypeVisualMetrics.OverlayDialogHeightToWidth);
            Assert.Greater(
                PrototypeVisualMetrics.OverlaySettingsHeightToWidth,
                1.2f);
            Assert.AreEqual(
                1064f / 768f,
                PrototypeVisualMetrics.OverlayResultsHeightToWidth);
            Assert.AreEqual(3, PrototypeVisualMetrics.OverlaySettingsWellFracY.Length);
            Assert.AreEqual(8, PrototypeVisualMetrics.OverlayResultsWellFracY.Length);
        }

        [Test]
        public void MissionBoardSpritesHaveFactoryFallbacks()
        {
            Assert.IsNotNull(PrototypeSpriteFactory.CreateMissionHeroSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateMissionNodeSprite());
            Assert.IsNotNull(PrototypeSpriteFactory.CreateMissionProgressFillSprite());
        }

        [Test]
        public void StoreSectionLabelsAreLargerAndClearTheGoldRim()
        {
            Assert.AreEqual(0.65f, PrototypeVisualMetrics.StoreSectionLabelSize, 0.001f);
            Assert.AreEqual(0.338f, PrototypeVisualMetrics.StoreKitTitleSize, 0.001f);
            Assert.AreEqual(0.40f, PrototypeVisualMetrics.StoreKitQtySize, 0.001f);
            Assert.Greater(PrototypeVisualMetrics.StoreWellTopInset, 0.3f);
            Assert.Less(PrototypeVisualMetrics.StoreKitWeeklyBuyLabelSize, PrototypeVisualMetrics.StoreKitBuyLabelSize);
        }

        [Test]
        public void StoreKitRowsFitAboutThreeInTheWell()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            var headerY = PrototypeVisualMetrics.HomeHeaderCoinCenterY(null);
            PrototypeVisualMetrics.StoreViewport(worldWidth, worldHeight, headerY, out var top, out var bottom, out var width);
            var row = PrototypeVisualMetrics.StoreKitRowHeight(width);
            var three = 3f * row + 2f * PrototypeVisualMetrics.StoreCardGap;
            var well = top - bottom;
            Assert.Greater(row, PrototypeVisualMetrics.StoreRowHeight);
            Assert.Greater(three, well * 0.70f);
            Assert.Less(three, well * 0.95f);
        }

        [Test]
        public void MissionRowLoadsFromTheTableKit()
        {
            var row = PrototypeSpriteFactory.CreateMissionRowSprite();
            Assert.IsNotNull(row);
            Assert.AreEqual("mission_row", row.texture.name);
            Assert.Greater(row.border.x, 8f);
            Assert.Greater(row.border.y, 8f);
            var pixel = row.texture.GetPixel(
                (int)(row.rect.x + row.rect.width * 0.5f),
                (int)(row.rect.y + row.rect.height * 0.5f));
            Assert.Greater(pixel.a, 0.5f);
            Assert.AreEqual(SolivereTheme.Ivory.r, pixel.r, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.g, pixel.g, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.b, pixel.b, 0.22f);
        }

        [Test]
        public void MissionHeroAndNodeLoadFromTheTableKit()
        {
            var hero = PrototypeSpriteFactory.CreateMissionHeroSprite();
            Assert.IsNotNull(hero);
            Assert.AreEqual("mission_hero", hero.texture.name);
            Assert.Greater(hero.border.x, 8f);
            var heroPixel = hero.texture.GetPixel(
                (int)(hero.rect.x + hero.rect.width * 0.5f),
                (int)(hero.rect.y + hero.rect.height * 0.5f));
            Assert.Greater(heroPixel.a, 0.5f);
            Assert.Less(heroPixel.r, 0.35f);
            Assert.Greater(heroPixel.g, heroPixel.r);

            var node = PrototypeSpriteFactory.CreateMissionNodeSprite();
            Assert.IsNotNull(node);
            Assert.AreEqual("mission_node", node.texture.name);
            var nodePixel = node.texture.GetPixel(
                (int)(node.rect.x + node.rect.width * 0.5f),
                (int)(node.rect.y + node.rect.height * 0.5f));
            Assert.Greater(nodePixel.a, 0.5f);
            Assert.AreEqual(SolivereTheme.Ivory.r, nodePixel.r, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.g, nodePixel.g, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.b, nodePixel.b, 0.22f);
        }

        [Test]
        public void RocketFlameKeepsThePaintedPlume()
        {
            var rocket = PrototypeSpriteFactory.CreateRocketIconSprite();
            Assert.IsTrue(PrototypeSpriteFactory.TrySplitRocketFlame(rocket, out var body, out var flame, out var nozzle));
            Assert.AreEqual("rocket_flame", flame.texture.name);
            Assert.Greater(flame.texture.width, 300);
            Assert.Greater(flame.texture.height, 300);
            Assert.Less(flame.texture.GetPixel(2, 2).a, 0.08f);
            Assert.Greater(nozzle.sqrMagnitude, 0.0001f);
            Assert.AreEqual(rocket.pixelsPerUnit, flame.pixelsPerUnit);

            var sample = flame.texture.GetPixel(flame.texture.width / 2, flame.texture.height / 2);
            Assert.Greater(sample.a, 0.35f);
            Assert.Greater(sample.r, sample.b);
            Assert.Greater(sample.g, sample.b);

            var bodyTip = body.texture.GetPixel(120, 140);
            Assert.Less(bodyTip.a, 0.08f);
            Assert.AreEqual(0, CountSmallOpaqueIslands(body.texture, PrototypeSpriteFactory.RocketBodySpeckMaxPixels));
        }

        private static int CountSmallOpaqueIslands(Texture2D texture, int maxPixels)
        {
            var pixels = texture.GetPixels32();
            var width = texture.width;
            var height = texture.height;
            var visited = new bool[pixels.Length];
            var queue = new System.Collections.Generic.Queue<int>();
            var count = 0;
            for (var y = 0; y < height; y++)
            {
                var row = y * width;
                for (var x = 0; x < width; x++)
                {
                    var start = row + x;
                    if (visited[start] || pixels[start].a < 12)
                    {
                        continue;
                    }

                    var size = 0;
                    visited[start] = true;
                    queue.Enqueue(start);
                    while (queue.Count > 0)
                    {
                        var index = queue.Dequeue();
                        size++;
                        var cx = index % width;
                        var cy = index / width;
                        TryVisit(pixels, visited, queue, width, height, cx - 1, cy);
                        TryVisit(pixels, visited, queue, width, height, cx + 1, cy);
                        TryVisit(pixels, visited, queue, width, height, cx, cy - 1);
                        TryVisit(pixels, visited, queue, width, height, cx, cy + 1);
                    }

                    if (size <= maxPixels)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static void TryVisit(
            Color32[] pixels,
            bool[] visited,
            System.Collections.Generic.Queue<int> queue,
            int width,
            int height,
            int x,
            int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return;
            }

            var index = y * width + x;
            if (visited[index] || pixels[index].a < 12)
            {
                return;
            }

            visited[index] = true;
            queue.Enqueue(index);
        }

        [Test]
        public void EnamelTonesUseADarkerRimThanTheFill()
        {
            var tones = (SummitEnamelTone[])System.Enum.GetValues(typeof(SummitEnamelTone));
            Assert.AreEqual(8, tones.Length);

            for (var i = 0; i < tones.Length; i++)
            {
                var recipe = SolivereType.For(tones[i]);
                Assert.AreEqual(tones[i], recipe.Tone);
                Assert.AreEqual(SolivereType.EnamelDilate, recipe.FaceDilate);
                Assert.AreEqual(SolivereType.EnamelRimWidth, recipe.OutlineWidth);
                Assert.AreEqual(SolivereType.EnamelRimSoftness, recipe.OutlineSoftness);
                Assert.AreEqual(SolivereType.EnamelBevel, recipe.FaceBevel);
                Assert.IsTrue(recipe.DropShadow);
                Assert.IsFalse(recipe.SheenLayer);
                Assert.Less(Luma(recipe.Outline), Luma(recipe.FaceTop), tones[i] + " rim should be darker than the fill.");
                Assert.Less(Luma(recipe.Outline), Luma(recipe.FaceBottom), tones[i] + " rim should be darker than the fill shade.");
                Assert.GreaterOrEqual(Luma(recipe.FaceTop), Luma(recipe.FaceBottom), tones[i] + " fill should be lit from above.");
            }

            Assert.Greater(SolivereType.EnamelRimSpread, 0.05f);
            var gold = SolivereType.Gold();
            Assert.AreEqual(SolivereTheme.Gold, gold.FaceBottom);
            Assert.AreEqual(SolivereTheme.Ink, gold.Outline);
            Assert.Greater(Luma(gold.FaceTop), Luma(SolivereTheme.Gold));
            var ink = SolivereType.Ink();
            Assert.AreEqual(SolivereTheme.Ink, ink.FaceBottom);
            Assert.Less(Luma(ink.FaceBottom), Luma(SolivereTheme.Ivory) - 0.35f);
            var navy = SolivereType.Navy();
            Assert.AreEqual(SolivereTheme.Navy, navy.FaceBottom);
            Assert.Greater(navy.FaceBottom.b, navy.FaceBottom.r);
            Assert.Greater(navy.FaceBottom.b, navy.FaceBottom.g);
            Assert.AreEqual("Solivere/fonts/Fredoka-Bold", SolivereType.FontResource);
        }

        [Test]
        public void CampaignLevelLabelUsesTitleCaseAndKeepsLargeIds()
        {
            Assert.AreEqual("Level 1", PrototypeVisualMetrics.CampaignLevelLabel(1));
            Assert.AreEqual("Level 4", PrototypeVisualMetrics.CampaignLevelLabel(4));
            Assert.AreEqual("Level 1234", PrototypeVisualMetrics.CampaignLevelLabel(1234));
            Assert.AreEqual("Level 12345", PrototypeVisualMetrics.CampaignLevelLabel(12345));
            Assert.AreEqual("Level 1", PrototypeVisualMetrics.CampaignLevelLabel(0));
        }

        [Test]
        public void HomeCoinHeaderClearsTheDynamicIslandBand()
        {
            var worldTop = PrototypeVisualMetrics.PortraitWorldHeight * 0.5f;
            var islandBottom = worldTop - PrototypeVisualMetrics.DynamicIslandTopWorldInset;
            var coinTop = PrototypeVisualMetrics.HomeHeaderCoinCenterY(null)
                + PrototypeVisualMetrics.HomeHeaderIconSize * 0.5f;
            Assert.AreEqual(islandBottom - PrototypeVisualMetrics.HomeHeaderBelowSafePad, coinTop, 0.001f);
            Assert.AreEqual(
                PrototypeVisualMetrics.HomeHeaderCoinCenterY(null),
                PrototypeVisualMetrics.HomeHeaderCenterY(null),
                0.001f);
            var dockBottom = PrototypeVisualMetrics.HomeHeaderDockBottom(
                PrototypeVisualMetrics.HomeHeaderCoinCenterY(null));
            var chromeBottom = PrototypeVisualMetrics.HomeHeaderCoinCenterY(null)
                - PrototypeVisualMetrics.HomeHeaderGearSize * 0.5f;
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderChromeToRimPad, chromeBottom - dockBottom, 0.001f);
            Assert.Greater(chromeBottom - dockBottom, 0.35f);
        }

        private static Color AverageCenterPixel(Texture2D texture, int half = 8)
        {
            var cx = texture.width / 2;
            var cy = texture.height / 2;
            var acc = Color.black;
            var count = 0;
            for (var y = cy - half; y <= cy + half; y++)
            {
                for (var x = cx - half; x <= cx + half; x++)
                {
                    acc += texture.GetPixel(x, y);
                    count++;
                }
            }

            return acc / count;
        }

        private static float Luma(Color color)
        {
            return (0.2126f * color.r) + (0.7152f * color.g) + (0.0722f * color.b);
        }

        [Test]
        public void TileBackLeavesTheIcyNavyPack()
        {
            var sprite = PrototypeSpriteFactory.CreateTileBackSprite();
            Assert.IsNotNull(sprite);
            var texture = sprite.texture;
            Assert.IsTrue(texture.isReadable);
            var field = texture.GetPixel(Mathf.RoundToInt(texture.width * 0.28f), texture.height / 2);
            Assert.Greater(field.b, 0.55f, "Tile-back field should be header-felt, not Summit ice or felt-deep.");
            Assert.Less(field.r, 0.35f);
            Assert.Less(field.g, 0.35f);
        }

        [Test]
        public void GameplayKitSpritesLoadFromApprovedResources()
        {
            Assert.IsNotNull(Resources.Load<Texture2D>(PrototypeSpriteFactory.TileBaseResource));
            Assert.IsNotNull(Resources.Load<Texture2D>(PrototypeSpriteFactory.TileBackResource));
            Assert.IsNotNull(Resources.Load<Texture2D>(PrototypeSpriteFactory.ProgressBarResource));
            var track = PrototypeSpriteFactory.CreateProgressTrackSprite();
            Assert.IsNotNull(track);
            Assert.AreNotEqual(PrototypeSpriteFactory.ProgressBarTextureWidth, track.texture.width);
            var fill = PrototypeSpriteFactory.CreateScoreProgressFillSprite();
            Assert.IsNotNull(fill);
            var pixel = fill.texture.GetPixel(fill.texture.width / 2, fill.texture.height / 2);
            Assert.Greater(pixel.g, pixel.r);
            Assert.Greater(pixel.g, pixel.b);
        }

        [Test]
        public void TileSpritesCropTransparentPaddingToTheSameWorldBox()
        {
            var face = PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBaseResource);
            var back = PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBackResource);
            Assert.IsNotNull(face);
            Assert.IsNotNull(back);
            Assert.Greater(face.rect.width / face.texture.width, 0.94f);
            Assert.Greater(back.rect.width / back.texture.width, 0.94f);
            AssertNoTableFeltFringeOnSpriteEdge(face);
            AssertNoTableFeltFringeOnSpriteEdge(back);
        }

        [Test]
        public void TileSuitsSitInsideTheRecessWithAir()
        {
            Assert.AreEqual(0.73f, PrototypeVisualMetrics.TileSuitWidthFill);
            Assert.AreEqual(0.84f, PrototypeVisualMetrics.TileSuitHeightFill);
            Assert.Less(PrototypeVisualMetrics.TileSuitWidthFill, 0.79f);
            Assert.Less(PrototypeVisualMetrics.TileSuitHeightFill, 0.91f);
        }

        private static void AssertNoTableFeltFringeOnSpriteEdge(Sprite sprite)
        {
            Assert.IsTrue(sprite.texture.isReadable);
            var rect = sprite.rect;
            var samples = new[]
            {
                new Vector2(rect.xMin + 2f, rect.center.y),
                new Vector2(rect.xMax - 3f, rect.center.y),
                new Vector2(rect.center.x, rect.yMin + 2f),
                new Vector2(rect.center.x, rect.yMax - 3f)
            };
            foreach (var sample in samples)
            {
                var pixel = sprite.texture.GetPixel(Mathf.RoundToInt(sample.x), Mathf.RoundToInt(sample.y));
                var isFelt = pixel.a > 0.06f
                    && pixel.g > 0.31f
                    && pixel.g > pixel.r + 0.12f
                    && pixel.g > pixel.b + 0.06f
                    && pixel.r < 0.40f;
                Assert.IsFalse(isFelt, "Tile sprite edge still has table-felt fringe at " + sample);
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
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
        private SoliverePrototypeController _controller;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (var controller in Object.FindObjectsByType<SoliverePrototypeController>(FindObjectsInactive.Include))
            {
                Object.Destroy(controller.gameObject);
            }

            PlayerProfileStore.DeleteAll();
            var completed = PlayerProfiles.CreateNew();
            PlayerProfiles.SetTutorialComplete(completed, true);
            PlayerProfileStore.Save(completed);
            SoliverePrototypeController.LeaderboardClientOverride = new MemoryDailyLeaderboard();

            var root = new GameObject("Prototype Flow Test Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_controller != null)
            {
                Object.Destroy(_controller.gameObject);
            }

            SoliverePrototypeController.LeaderboardClientOverride = null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator StartsOnHomeAndPlayCreatesRound()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Results Overlay"));
            Assert.IsNull(GetRound());
            Assert.IsNotNull(FindTransform("Score Counter").GetComponent<SummitEnamelText>());
            Assert.AreEqual("0", FindTransform("Score Counter").GetComponent<TextMeshPro>().text);

            ClickHomePlay();
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreEqual("4:00", GetTimerText().text);
            Assert.IsFalse(GetTimerRunning());
        }

        [UnityTest]
        public IEnumerator NewInstallStartsTutorialInsteadOfHome()
        {
            Object.Destroy(_controller.gameObject);
            yield return null;
            PlayerProfileStore.DeleteAll();
            var root = new GameObject("Tutorial First Run Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Tutorial Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.IsTrue(GetField<bool>("_tutorialMode"));
            Assert.AreEqual(RoundMode.Tutorial, GetField<RoundSession>("_roundSession").Mode);
            Assert.AreEqual("WELCOME TO THE SUMMIT", FindTransform("Tutorial Title").GetComponent<TextMeshPro>().text);
        }

        [UnityTest]
        public IEnumerator TutorialSkipMarksCompleteAndReturnsHomeWithReward()
        {
            Object.Destroy(_controller.gameObject);
            yield return null;
            PlayerProfileStore.DeleteAll();
            var root = new GameObject("Tutorial Skip Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;

            Assert.AreEqual(1000, GetField<PlayerEconomy>("_economy").Coins);
            Click("Tutorial Skip Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Tutorial Overlay"));
            Assert.IsNull(GetRound());
            Assert.IsTrue(GetField<PlayerProfile>("_profile").flags.tutorialComplete);
            Assert.AreEqual(1200, GetField<PlayerEconomy>("_economy").Coins);
        }

        [UnityTest]
        public IEnumerator StartingACampaignLevelDoesNotSpendALife()
        {
            Assert.AreEqual(5, GetField<PlayerEconomy>("_economy").Lives);

            ClickHomePlay();
            yield return null;

            Assert.IsNotNull(GetRound());
            Assert.AreEqual(RoundMode.Campaign, GetField<RoundSession>("_roundSession").Mode);
            Assert.AreEqual(5, GetField<PlayerEconomy>("_economy").Lives);
            Assert.IsTrue(GetProfile().flags.campaignRoundInProgress);
        }

        [UnityTest]
        public IEnumerator TimerUrgencyPulsesAndWarmsInFinalSeconds()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("club", TileState.Left),
                    ("heart", TileState.Complete),
                    ("star", TileState.Complete)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var timer = GetTimerText();
            var calm = GetField<Color>("_timerCalmColor");
            Assert.AreEqual(calm, timer.color);
            Assert.AreEqual(Vector3.one, timer.transform.localScale);

            SetField("_timerRunning", true);
            SetField("_remainingSeconds", 9f);
            var maxScale = 1f;
            for (var i = 0; i < 24; i++)
            {
                yield return null;
                maxScale = Mathf.Max(maxScale, timer.transform.localScale.x);
            }

            Assert.Less(timer.color.g, calm.g - 0.15f);
            Assert.Greater(timer.color.r, 0.85f);
            Assert.Greater(maxScale, 1.04f);
        }

        [UnityTest]
        public IEnumerator SecondClearShowsStreakCalloutAndWakesUncoveredTile()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("club", TileState.Left),
                    ("heart", TileState.Complete),
                    ("star", TileState.Complete)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var covered = GetView(1);
            Assert.IsTrue(round.IsBlocked(1));
            _controller.TapTile(GetView(2));
            yield return null;
            Assert.IsNull(FindNamedTransform("Streak Callout x2"));

            _controller.TapTile(GetView(3));
            yield return new WaitForSeconds(0.08f);

            Assert.AreEqual(2, round.Scoring.Streak);
            Assert.IsFalse(round.IsBlocked(1));
            Assert.IsNotNull(FindNamedTransform("Streak Callout x2"));
            Assert.Greater(covered.transform.position.y, covered.HomePosition.y + 0.02f);
        }

        [UnityTest]
        public IEnumerator PressingTileSquashesThenPickupHasNoShadow()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("club", TileState.Left),
                    ("heart", TileState.Complete),
                    ("star", TileState.Complete)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var view = GetView(2);
            view.AnimatePressDown();
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(PrototypeVisualMetrics.TilePressSquash, view.transform.localScale.x, 0.03f);

            _controller.BeginDrag(view);
            yield return null;
            Assert.AreEqual(PrototypeVisualMetrics.TilePickupScale, view.transform.localScale.x, 0.02f);
            Assert.AreEqual(0f, view.ContactShadowStrength, 0.001f);
            Assert.IsNull(view.transform.Find("Tile Contact Shadow"));
        }

        [UnityTest]
        public IEnumerator SelectedTileBreathesWhileArmed()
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

            var view = GetView(2);
            _controller.TapTile(view);
            yield return new WaitForSeconds(0.18f);

            AssertSelectedColor(view);
            Assert.Greater(view.transform.localScale.x, 1.01f);
            Assert.Greater(view.transform.position.y, view.HomePosition.y + 0.008f);
        }

        [UnityTest]
        public IEnumerator SummitButtonsUseSharedTemplateAndRuntimeText()
        {
            AssertButtonTemplate("Undo Button", "UNDO");
            AssertButtonTemplate("End Button", "END");
            AssertButtonTemplate("Settings Button", "SETTINGS");
            AssertHomeGearButton();
            AssertHomePlayTile("Home Level Button", "Level 1");
            AssertHomeLevelShapeMatchesSingularIcons();
            AssertHomePlayTile("Home Store Button", "Store");
            AssertHomePlayTile("Home Daily Puzzle Button", "Daily Puzzle");
            AssertHomePlayTile("Home Leaderboard Button", "Leaderboard");
            AssertHomePlayTile("Home Missions Button", "Missions");
            AssertHomePlayTile("Home Daily Spin Button", "Daily Spin");
            Assert.IsNull(TryFindTransform("Timer Plaque"));
            Assert.IsNotNull(FindTransform("Level Label"));
            Assert.IsNotNull(FindTransform("Timer"));

            var endSize = FindTransform("End Button").GetComponent<BoxCollider2D>().size;
            Assert.AreEqual(PrototypeVisualMetrics.EndCabinSize.x, endSize.x, 0.01f);
            Assert.AreEqual(PrototypeVisualMetrics.EndCabinSize.y, endSize.y, 0.01f);
            var settingsSize = FindTransform("Settings Button").GetComponent<BoxCollider2D>().size;
            Assert.AreEqual(PrototypeVisualMetrics.SettingsButtonSize.x, settingsSize.x, 0.01f);
            Assert.AreEqual(PrototypeVisualMetrics.SettingsButtonSize.y, settingsSize.y, 0.01f);
            Assert.AreEqual(endSize.x, settingsSize.x, 0.01f);
            Assert.AreEqual(endSize.y, settingsSize.y, 0.01f);
            var endText = FindTransform("End Button").GetComponentInChildren<TextMeshPro>(true);
            Assert.AreEqual(PrototypeVisualMetrics.TextButtonLabelSize(PrototypeVisualMetrics.EndCabinSize.y) * 10f, endText.fontSize, 0.05f);
            AssertPressSquash("Undo Button", true);
            AssertPressSquash("End Button", true);
            AssertPressSquash("Settings Button", true);
            AssertPressSquash("Home Options Button", true);
            AssertPressSquash("Home Level Button", true);
            AssertPressSquash("Home Store Button", true);
            AssertPressSquash("Home Daily Puzzle Button", true);
            AssertPressSquash("Home Leaderboard Button", true);
            AssertPressSquash("Home Missions Button", true);
            AssertPressSquash("Home Daily Spin Button", true);
            AssertPressSquash("Home Nav Tournaments", true);
            AssertPressSquash("Home Nav Home", true);
            AssertPressSquash("Home Nav Lifetime Stats", true);
            AssertPressSquash("Home Nav Profile", true);
            AssertPressSquash("Draw Hit Area", false);
            AssertPressSquash("Hold Hit Area", false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomeUsesStaticBackgroundAndCurrentLevelButton()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsNotNull(FindTransform("Home Background"));
            Assert.AreEqual("5", FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("1000", FindTransform("Home Coin Label").GetComponent<TextMeshPro>().text);
            var homeFelt = FindTransform("Home Background").GetComponent<SpriteRenderer>();
            Assert.AreEqual(Color.white, homeFelt.color);
            var feltPixel = AverageCenterPixel(homeFelt.sprite.texture);
            Assert.AreEqual("enamel_field", homeFelt.sprite.texture.name);
            Assert.AreEqual(SolivereTheme.Felt.r, feltPixel.r, 0.20f);
            Assert.AreEqual(SolivereTheme.Felt.g, feltPixel.g, 0.20f);
            Assert.AreEqual(SolivereTheme.Felt.b, feltPixel.b, 0.20f);
            Assert.IsNull(TryFindTransform("Campaign Level Map Scroll Root"));
            Assert.IsNull(TryFindTransform("Campaign Level 1"));
            Assert.IsNull(TryFindTransform("World 1 Ground Sheet 1"));
            Assert.AreEqual("Level 1", FindTransform("Home Level Button").GetComponentInChildren<TextMeshPro>(true).text);
            Assert.IsNull(TryFindTransform("Home Title"));
            Assert.IsNull(TryFindTransform("Home Streak Plaque"));
            Assert.IsNull(TryFindTransform("Home Climb Meter"));
            var headerFelt = FindTransform("Home Header Felt").GetComponent<SpriteRenderer>();
            var headerPixel = AverageCenterPixel(headerFelt.sprite.texture);
            Assert.AreEqual("enamel_header", headerFelt.sprite.texture.name);
            Assert.Greater(headerPixel.b, feltPixel.b);
            Assert.Greater(headerPixel.b, headerPixel.r);
            Assert.Greater(headerPixel.b, headerPixel.g);
            Assert.IsNull(TryFindTransform("Home Header Rail"));
            Assert.IsNull(TryFindTransform("Home Header Mask"));
            Assert.IsNull(FindTransform("Home Header Blocker").GetComponent<SpriteRenderer>());
            var headerFeltBounds = headerFelt.bounds;
            Assert.GreaterOrEqual(headerFeltBounds.max.y, PrototypeVisualMetrics.PortraitWorldHeight * 0.5f);
            var headerBottom = headerFeltBounds.min.y;
            Assert.Less(headerBottom, FindTransform("Home Coin Counter").position.y);
            Assert.Greater(headerBottom, 0f);
            Assert.AreEqual("5", FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("1000", FindTransform("Home Coin Label").GetComponent<TextMeshPro>().text);
            AssertHomeHeaderWell("Home Lives Counter", "Home Lives Ribbon", "Home Lives Icon", "Home Lives Label");
            AssertHomeHeaderWell("Home Coin Counter", "Home Coin Ribbon", "Home Coin Icon", "Home Coin Label");
            AssertHomeHeaderRow();
            AssertInvisibleHitArea("Performance HUD Toggle Hit Area");
            AssertInvisibleHitArea("Draw Hit Area");
            AssertInvisibleHitArea("Hold Hit Area");
            AssertHomeHeaderHasNoGhostPlate();

            var homeMotion = FindTransform("Home Background Motion").GetComponent<FeltTableMotion>();
            Assert.IsNotNull(homeMotion);
            var homeLamp = FindTransform("Home Background Motion").Find("Felt Lamp").GetComponent<SpriteRenderer>();
            Assert.Greater(homeLamp.color.a, PrototypeVisualMetrics.PlayFeltLampOpacity);
            Assert.AreEqual(PrototypeVisualMetrics.HomeFeltLampOpacity, homeLamp.color.a, 0.02f);
            var level = FindTransform("Home Level Button");
            var store = FindTransform("Home Store Button");
            var leaderboard = FindTransform("Home Leaderboard Button");
            var daily = FindTransform("Home Daily Puzzle Button");
            var missions = FindTransform("Home Missions Button");
            var spin = FindTransform("Home Daily Spin Button");
            Assert.Greater(store.position.x, level.position.x);
            Assert.AreEqual(level.position.y, store.position.y, 0.05f);
            Assert.AreEqual(level.position.x, daily.position.x, 0.05f);
            Assert.Greater(level.position.y, daily.position.y);
            Assert.AreEqual(store.position.x, missions.position.x, 0.05f);
            Assert.AreEqual(daily.position.y, missions.position.y, 0.05f);
            Assert.AreEqual(daily.position.x, spin.position.x, 0.05f);
            Assert.Greater(daily.position.y, spin.position.y);
            Assert.AreEqual(missions.position.x, leaderboard.position.x, 0.05f);
            Assert.AreEqual(spin.position.y, leaderboard.position.y, 0.05f);
            var gridTop = FindTransform("Home Level Button Background").GetComponent<SpriteRenderer>().bounds.max.y;
            var gridBottom = FindTransform("Home Leaderboard Button Background").GetComponent<SpriteRenderer>().bounds.min.y;
            var navTop = FindTransform("Home Nav Rail").GetComponent<SpriteRenderer>().bounds.max.y;
            Assert.AreEqual(headerBottom - gridTop, gridBottom - navTop, 0.12f);
            var chromeBottom = Mathf.Min(
                FindTransform("Home Lives Icon").GetComponent<SpriteRenderer>().bounds.min.y,
                FindTransform("Home Coin Icon").GetComponent<SpriteRenderer>().bounds.min.y,
                FindTransform("Home Options Button").GetComponentInChildren<SpriteRenderer>(true).bounds.min.y);
            Assert.Greater(chromeBottom - headerBottom, 0.12f);
            Assert.IsNull(TryFindTransform("Home Test Button"));
            Assert.IsNull(TryFindTransform("Home Nav Store"));
            Assert.IsNull(TryFindTransform("Home Something Else Button"));

            ClickHomePlay();
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreEqual(1, GetField<LevelDefinition>("_level").Id);
        }

        [UnityTest]
        public IEnumerator FeltTableRipplesOnPlaquePress()
        {
            var homeMotion = FindTransform("Home Background Motion").GetComponent<FeltTableMotion>();
            Assert.IsNotNull(homeMotion);
            Assert.AreEqual(0, homeMotion.ActiveRippleCount);

            Click("Home Daily Spin Button");
            yield return null;

            Assert.Greater(homeMotion.ActiveRippleCount, 0);

            Click("Home Nav Home");
            yield return null;
            ClickHomePlay();
            yield return null;

            var playMotion = FindTransform("Background Motion").GetComponent<FeltTableMotion>();
            Assert.IsNotNull(playMotion);
            Assert.AreEqual(0, playMotion.ActiveRippleCount);
            playMotion.PlayRipple(Vector3.zero);
            yield return null;
            Assert.Greater(playMotion.ActiveRippleCount, 0);
        }

        [UnityTest]
        public IEnumerator HomeBottomNavSwitchesHubTabsAndKeepsHomePlayOnHome()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Home Level Button"));
            Assert.IsTrue(IsActive("Home Store Button"));
            Assert.IsFalse(IsActive("Home Hub Stub"));

            var navNames = new[]
            {
                "Home Nav Home",
                "Home Nav Tournaments",
                "Home Nav Lifetime Stats",
                "Home Nav Profile"
            };
            for (var i = 0; i < navNames.Length; i++)
            {
                var tab = FindTransform(navNames[i]);
                Assert.IsNotNull(tab.GetComponent<PrototypeClickTarget>());
                Assert.AreEqual("Home Nav Bar", tab.parent.name);
            }

            Assert.IsNull(TryFindTransform("Home Nav Background"));
            Assert.IsNull(TryFindTransform("Home Nav Divider 1"));
            Assert.IsNull(FindTransform("Home Nav Rail").GetComponent<PrototypeClickTarget>());

            var homeTab = FindTransform("Home Nav Home");
            var homeFill = FindTransform("Home Nav Home Fill").GetComponent<SpriteRenderer>();
            var rail = FindTransform("Home Nav Rail").GetComponent<SpriteRenderer>();
            var navHeight = homeTab.GetComponent<BoxCollider2D>().size.y;
            var worldHeight = PrototypeVisualMetrics.PortraitWorldHeight;
            Assert.AreEqual(worldHeight * PrototypeVisualMetrics.HomeNavHeightFraction, navHeight, 0.05f);
            Assert.AreEqual(navHeight, rail.bounds.size.y + homeFill.bounds.size.y, 0.08f);
            Assert.AreEqual(rail.bounds.min.y, homeFill.bounds.max.y, 0.08f);
            Assert.AreEqual(-worldHeight * 0.5f + navHeight * 0.5f, homeTab.position.y, 0.05f);
            AssertSquashRoot("Home Nav Home", "Home Nav Home Fill");

            Assert.Less(homeTab.position.x, FindTransform("Home Nav Tournaments").position.x);

            var fillNames = new[]
            {
                "Home Nav Home Fill",
                "Home Nav Tournaments Fill",
                "Home Nav Lifetime Stats Fill",
                "Home Nav Profile Fill"
            };
            Bounds? previousFill = null;
            for (var i = 0; i < fillNames.Length; i++)
            {
                var fill = FindTransform(fillNames[i]).GetComponent<SpriteRenderer>();
                Assert.AreEqual(homeFill.sprite.texture, fill.sprite.texture);
                Assert.AreEqual(homeFill.bounds.size.y, fill.bounds.size.y, 0.05f);
                if (previousFill.HasValue)
                {
                    Assert.AreEqual(previousFill.Value.max.x, fill.bounds.min.x, 0.05f);
                }

                previousFill = fill.bounds;
            }

            var homeLabel = FindTransform("Home Nav Home Label").GetComponent<TextMeshPro>();
            Assert.Less(homeLabel.transform.position.y, homeTab.position.y);
            Assert.GreaterOrEqual(homeLabel.fontSize, PrototypeVisualMetrics.HomeNavLabelMinSize * 10f);
            Assert.Greater(homeLabel.fontSize, 2.0f);

            Click("Home Store Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.IsFalse(IsActive("Home Store Button"));
            Assert.IsFalse(IsActive("Home Leaderboard Button"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsTrue(IsActive("Store Overlay"));
            Assert.IsNotNull(FindTransform("Store Offer store.starter_pack Buy Button").GetComponent<PrototypeClickTarget>());
            StringAssert.AreEqualIgnoringCase(
                "STARTER KIT",
                FindTransform("Store Offer store.starter_pack Title").GetComponent<TextMeshPro>().text);
            Assert.IsNull(TryFindTransform("Store Offer store.bundle.trail_kit"));
            Assert.IsNull(TryFindTransform("Store Offer booster.auto_complete"));
            Assert.IsNull(TryFindTransform("Store Section BOOSTERS"));
            Assert.AreEqual(
                "bundle_row",
                FindTransform("Store Offer store.bundle.satchel Background").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "bundle_row",
                FindTransform("Store Offer store.starter_pack Background").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "bundle_row",
                FindTransform("Store Offer store.weekly.pass Background").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "bundle_row",
                FindTransform("Store Offer store.weekly.club Background").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "coin_stack_2",
                FindTransform("Store Offer store.bundle.satchel Coin").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "booster_auto",
                FindTransform("Store Offer store.bundle.satchel Auto").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "booster_streak",
                FindTransform("Store Offer store.bundle.satchel Streak").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(
                "booster_shuffle",
                FindTransform("Store Offer store.bundle.satchel Shuffle").GetComponent<SpriteRenderer>().sprite.texture.name);
            StringAssert.AreEqualIgnoringCase(
                "5K",
                FindTransform("Store Offer store.bundle.satchel Coin Qty").GetComponent<TextMeshPro>().text);
            StringAssert.AreEqualIgnoringCase(
                "2K",
                FindTransform("Store Offer store.starter_pack Coin Qty").GetComponent<TextMeshPro>().text);
            StringAssert.AreEqualIgnoringCase(
                "1K",
                FindTransform("Store Offer store.weekly.pass Coin Qty").GetComponent<TextMeshPro>().text);
            Assert.AreEqual(
                "$1.99 / Wk",
                FindTransform("Store Offer store.weekly.pass Buy").GetComponent<TextMeshPro>().text);
            var featured = FindTransform("Store Section FEATURED").GetComponent<TextMeshPro>();
            Assert.AreEqual(FontStyles.Bold, featured.fontStyle);
            Assert.GreaterOrEqual(featured.fontSize, PrototypeVisualMetrics.StoreSectionLabelMinSize * 10f);
            StringAssert.AreEqualIgnoringCase(
                "x5",
                FindTransform("Store Offer store.bundle.satchel Auto Qty").GetComponent<TextMeshPro>().text);
            StringAssert.AreEqualIgnoringCase(
                "x5",
                FindTransform("Store Offer store.bundle.satchel Streak Qty").GetComponent<TextMeshPro>().text);
            StringAssert.AreEqualIgnoringCase(
                "x5",
                FindTransform("Store Offer store.bundle.satchel Shuffle Qty").GetComponent<TextMeshPro>().text);
            StringAssert.AreEqualIgnoringCase(
                "$9.99",
                FindTransform("Store Offer store.bundle.satchel Buy").GetComponent<TextMeshPro>().text);
            Assert.IsNull(TryFindTransform("Store Offer store.bundle.satchel Icon"));
            Assert.IsNull(TryFindTransform("Store Offer store.bundle.satchel Time"));
            Assert.AreEqual(
                "x2",
                FindTransform("Store Offer store.starter_pack Auto Qty").GetComponent<TextMeshPro>().text);
            var kitHeight = FindTransform("Store Offer store.bundle.satchel Background")
                .GetComponent<SpriteRenderer>()
                .bounds.size.y;
            var well = FindTransform("Store Well Mask");
            var wellMask = well.GetComponent<SpriteMask>();
            var wellHeight = wellMask.sprite.bounds.size.y * well.lossyScale.y;
            Assert.Greater(3f * kitHeight + 2f * PrototypeVisualMetrics.StoreCardGap, wellHeight * 0.68f);
            Assert.Less(3f * kitHeight + 2f * PrototypeVisualMetrics.StoreCardGap, wellHeight * 0.98f);
            Assert.IsNotNull(FindTransform("Home Header Felt"));
            Assert.IsNotNull(FindTransform("Store Well Mask"));
            Assert.AreEqual(
                SpriteMaskInteraction.VisibleInsideMask,
                FindTransform("Store Offer store.bundle.satchel Background").GetComponent<SpriteRenderer>().maskInteraction);
            Assert.IsTrue(
                FindTransform("Store Offer store.bundle.satchel Title")
                    .GetComponent<TextMeshPro>()
                    .fontMaterial.IsKeywordEnabled(SummitEnamelText.WorldClipYKeyword));
            Assert.IsNull(TryFindTransform("Store Header Hood"));
            var headerY = FindTransform("Home Coin Counter").position.y;
            var content = FindTransform("Store Content");
            var startContentY = content.localPosition.y;
            var scroll = FindTransform("Store Overlay").GetComponent<StoreHubScroll>();
            Assert.IsNotNull(scroll);
            scroll.Begin(Vector3.zero);
            scroll.Move(new Vector3(0f, 6f, 0f));
            Assert.Greater(content.localPosition.y, startContentY);
            Assert.AreEqual(headerY, FindTransform("Home Coin Counter").position.y, 0.001f);
            Assert.AreEqual(headerY, FindTransform("Home Lives Counter").position.y, 0.001f);
            Assert.AreEqual(headerY, FindTransform("Home Options Button").position.y, 0.001f);
            scroll.End();
            scroll.ResetToTop();
            Assert.IsNotNull(FindTransform("Store Offer store.bundle.satchel"));
            Assert.IsNull(TryFindTransform("Store Offer life_pack"));
            Assert.IsNull(TryFindTransform("Store Section LIVES"));
            Assert.IsNotNull(FindTransform("Store Restore Button"));
            Assert.AreEqual("1000", FindTransform("Home Coin Label").GetComponent<TextMeshPro>().text);

            Click("Store Offer store.bundle.satchel Buy Button");
            yield return null;
            Assert.AreEqual("1000", FindTransform("Home Coin Label").GetComponent<TextMeshPro>().text);

            Click("Home Nav Tournaments");
            yield return null;
            Assert.IsFalse(IsActive("Store Overlay"));
            StringAssert.AreEqualIgnoringCase("COMPETE", FindTransform("Home Hub Stub Title").GetComponent<TextMeshPro>().text);
            StringAssert.Contains("COMING LATER", FindTransform("Home Hub Stub Body").GetComponent<TextMeshPro>().text);

            Click("Home Nav Lifetime Stats");
            yield return null;
            Assert.IsTrue(IsActive("Stats Hub"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.AreEqual("STATS", FindTransform("Stats Title").GetComponent<TextMeshPro>().text);

            Click("Home Nav Profile");
            yield return null;
            Assert.IsTrue(IsActive("Profile Hub"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.AreEqual("PROFILE", FindTransform("Profile Title").GetComponent<TextMeshPro>().text);

            Click("Home Nav Home");
            yield return null;
            Assert.IsTrue(IsActive("Home Level Button"));
            Assert.IsTrue(IsActive("Home Store Button"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Store Overlay"));
            Assert.IsTrue(IsActive("Home Daily Puzzle Button"));
            Assert.IsTrue(IsActive("Home Leaderboard Button"));
            Assert.IsTrue(IsActive("Home Missions Button"));
            Assert.IsTrue(IsActive("Home Daily Spin Button"));

            Click("Home Leaderboard Button");
            yield return null;
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.IsTrue(IsActive("Home Hub Stub"));
            StringAssert.AreEqualIgnoringCase("LEADERBOARD", FindTransform("Home Hub Stub Title").GetComponent<TextMeshPro>().text);

            Click("Home Nav Home");
            yield return null;
            Assert.IsTrue(IsActive("Home Level Button"));
            Assert.IsTrue(IsActive("Home Store Button"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
        }

        [UnityTest]
        public IEnumerator HomeShowsCoinCounterAndAccountSignInButtons()
        {
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.AreEqual("5", FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("1000", FindTransform("Home Coin Label").GetComponent<TextMeshPro>().text);

            Click("Home Options Button");
            yield return null;

            Assert.IsTrue(IsActive("Settings Overlay"));
            Assert.AreEqual("MUSIC", FindTransform("Settings Music Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("SOUND FX", FindTransform("Settings Sound Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("VIBRATIONS", FindTransform("Settings Vibrations Label").GetComponent<TextMeshPro>().text);
            Assert.IsNull(FindNamedTransform("Settings Apple Button"));
            Assert.IsNull(FindNamedTransform("Settings Google Button"));
            Assert.IsNull(FindNamedTransform("Settings Account Status"));

            Click("Settings Close Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Settings Overlay"));
        }

        [UnityTest]
        public IEnumerator HomeMissionsOpensHubAndHidesHomeGrid()
        {
            Assert.IsFalse(IsActive("Missions Hub"));
            Assert.IsFalse(IsActive("Home Missions Badge"));

            Click("Home Missions Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Missions Hub"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.IsFalse(IsActive("Home Store Button"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Store Overlay"));
            Assert.IsNull(FindNamedTransform("Missions Overlay"));
            Assert.IsNull(FindNamedTransform("Missions Close Button"));
            Assert.IsNull(FindNamedTransform("Missions Dim Scrim"));
            Assert.AreEqual("MISSIONS", FindTransform("Missions Title").GetComponent<TextMeshPro>().text);
            StringAssert.StartsWith("ENDS IN ", FindTransform("Missions Timer").GetComponent<TextMeshPro>().text);
            Assert.IsNotNull(FindTransform("Missions Hero"));
            Assert.IsNotNull(FindTransform("Missions Rail"));
            Assert.IsNotNull(FindTransform("Missions Stage 0"));
            Assert.IsNotNull(FindTransform("Missions Stage 3"));
            Assert.IsTrue(IsActive("Missions Stage 1 Reward"));
            Assert.IsFalse(string.IsNullOrEmpty(FindTransform("Missions Stage 1 Amount").GetComponent<TextMeshPro>().text));
            Assert.IsNotNull(FindTransform("Missions Progress Fill 0"));
            AssertButtonTemplate("Missions Claim 0", "CLAIM");
            Assert.IsFalse(IsActive("Missions Claim 0"));
            Assert.IsFalse(string.IsNullOrEmpty(FindTransform("Missions Objective 0").GetComponent<TextMeshPro>().text));
            Assert.AreEqual("LOCKED", FindTransform("Missions Progress 1").GetComponent<TextMeshPro>().text);
            Assert.AreEqual(
                "mission_row",
                FindTransform("Missions Row 0 Background").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.IsNotNull(FindTransform("Home Header Felt"));
            Assert.IsNotNull(FindTransform("Home Nav Home"));

            Click("Missions Stage 3");
            yield return null;
            Assert.IsTrue(IsActive("Missions Stage 3 Reward"));

            Click("Home Nav Home");
            yield return null;

            Assert.IsFalse(IsActive("Missions Hub"));
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Home Level Button"));
        }

        [UnityTest]
        public IEnumerator HomeMissionsClaimGrantsRewardAndHidesClaim()
        {
            var profile = GetProfile();
            Missions.EnsureWindow(profile, System.DateTime.UtcNow, profile.campaign.highestUnlocked);
            var tier = profile.missions.tiers[0];
            tier.progress = tier.threshold;
            tier.complete = true;

            Click("Home Missions Button");
            yield return null;

            Assert.IsTrue(IsActive("Missions Claim 0"));
            var coins = GetField<PlayerEconomy>("_economy").Coins;
            Click("Missions Claim 0");
            yield return null;

            Assert.Greater(GetField<PlayerEconomy>("_economy").Coins, coins);
            Assert.IsFalse(IsActive("Missions Claim 0"));
            Assert.AreEqual("CLAIMED", FindTransform("Missions Progress 0").GetComponent<TextMeshPro>().text);
            Assert.IsFalse(IsActive("Home Missions Badge"));

            Click("Home Nav Home");
            yield return null;
            Assert.IsFalse(IsActive("Missions Hub"));
            Assert.IsTrue(IsActive("Home Level Button"));
        }

        [UnityTest]
        public IEnumerator HomeProfileOpensHubAndTogglesMusic()
        {
            Click("Home Nav Profile");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Profile Hub"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.IsFalse(IsActive("Store Overlay"));
            Assert.IsFalse(IsActive("Missions Hub"));
            Assert.AreEqual("PROFILE", FindTransform("Profile Title").GetComponent<TextMeshPro>().text);
            Assert.IsFalse(string.IsNullOrEmpty(FindTransform("Profile Name").GetComponent<TextMeshPro>().text));
            Assert.AreEqual("GUEST", FindTransform("Profile Account").GetComponent<TextMeshPro>().text);
            StringAssert.StartsWith("LEVEL ", FindTransform("Profile Level Chip Label").GetComponent<TextMeshPro>().text);
            StringAssert.StartsWith("STREAK ", FindTransform("Profile Streak Chip Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("MUSIC", FindTransform("Profile Music Setting Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("ON", FindTransform("Profile Music Setting").GetComponentInChildren<TextMeshPro>().text);
            Assert.IsTrue(IsActive("Profile Apple Button"));
            Assert.IsTrue(IsActive("Profile Google Button"));
            Assert.IsFalse(IsActive("Profile Sign Out Button"));
            Assert.IsTrue(IsActive("Profile Delete Button"));
            Assert.IsNotNull(FindTransform("Home Header Felt"));
            Assert.IsNotNull(FindTransform("Home Nav Home"));

            Click("Profile Music Setting");
            yield return null;

            Assert.AreEqual("OFF", FindTransform("Profile Music Setting").GetComponentInChildren<TextMeshPro>().text);
            Assert.IsFalse(GetProfile().settings.music);

            Click("Home Nav Home");
            yield return null;

            Assert.IsFalse(IsActive("Profile Hub"));
            Assert.IsTrue(IsActive("Home Level Button"));
        }

        [UnityTest]
        public IEnumerator HomeStatsOpensHubAndShowsEmptyCareer()
        {
            Click("Home Nav Lifetime Stats");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Stats Hub"));
            Assert.IsFalse(IsActive("Home Hub Stub"));
            Assert.IsFalse(IsActive("Home Level Button"));
            Assert.IsFalse(IsActive("Store Overlay"));
            Assert.IsFalse(IsActive("Missions Hub"));
            Assert.IsFalse(IsActive("Profile Hub"));
            Assert.AreEqual("STATS", FindTransform("Stats Title").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("GAMES 0", FindTransform("Stats Games Chip Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("CLEARS 0", FindTransform("Stats Clears Chip Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("WIN " + StatsHub.EmptyMark, FindTransform("Stats Win Rate Chip Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual(StatsHub.EmptyMark, FindTransform("Stats Best Value").GetComponent<TextMeshPro>().text);
            Assert.AreEqual(StatsHub.EmptyMark, FindTransform("Stats Fastest Value").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("1", FindTransform("Stats Campaign Level Value").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("0", FindTransform("Stats Daily Streak Value").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("SCORES", FindTransform("Stats Scores Card Title").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("CAMPAIGN", FindTransform("Stats Campaign Card Title").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("DAILY", FindTransform("Stats Daily Card Title").GetComponent<TextMeshPro>().text);
            Assert.IsNotNull(FindTransform("Home Header Felt"));
            Assert.IsNotNull(FindTransform("Home Nav Home"));

            Click("Home Nav Home");
            yield return null;

            Assert.IsFalse(IsActive("Stats Hub"));
            Assert.IsTrue(IsActive("Home Level Button"));
        }

        [UnityTest]
        public IEnumerator SettingsOmitsAccountSignInButtons()
        {
            var profile = GetProfile();
            PlayerProfiles.CaptureAuth(profile, "player-1", "apple");

            Click("Home Options Button");
            yield return null;

            Assert.IsTrue(IsActive("Settings Overlay"));
            Assert.IsNull(FindNamedTransform("Settings Apple Button"));
            Assert.IsNull(FindNamedTransform("Settings Google Button"));
            Assert.IsNull(FindNamedTransform("Settings Account Status"));
            Assert.IsFalse(IsActive("Account Delete Overlay"));

            Click("Settings Close Button");
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomeLevelButtonOpensPlaySheetWithLevelTitle()
        {
            Assert.IsFalse(IsActive("Home Play Sheet"));

            Click("Home Level Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsTrue(IsActive("Home Play Sheet"));
            Assert.IsNull(GetRound());
            Assert.AreEqual("Level 1", FindTransform("Home Play Sheet Title").GetComponent<TextMeshPro>().text);
            Assert.IsNull(FindNamedTransform("Home Play Sheet Target"));
            Assert.IsNull(FindNamedTransform("Home Play Sheet Best"));
            Assert.IsNull(FindNamedTransform("Home Play Sheet Stars"));

            Click("Home Play Close Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Home Play Sheet"));
            Assert.IsNull(GetRound());
        }

        [UnityTest]
        public IEnumerator HomeLevelButtonTracksHighestUnlockedCampaignLevel()
        {
            SeedCampaignProgress(3, 3);
            InvokePrivate("RefreshHomeLevelButton");

            Assert.AreEqual("Level 3", FindTransform("Home Level Button").GetComponentInChildren<TextMeshPro>(true).text);

            ClickHomePlay();
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.AreEqual(3, GetField<LevelDefinition>("_level").Id);
        }

        [UnityTest]
        public IEnumerator HomeLevelButtonClampsProgressToCatalogCount()
        {
            SeedCampaignProgress(999, 999);
            InvokePrivate("RefreshHomeLevelButton");

            Assert.AreEqual(SummitLevelCatalog.LevelCount, GetField<int>("_highestUnlockedCampaignLevel"));
            Assert.AreEqual(SummitLevelCatalog.LevelCount, GetField<int>("_selectedCampaignLevelId"));
            Assert.AreEqual("Level " + SummitLevelCatalog.LevelCount, FindTransform("Home Level Button").GetComponentInChildren<TextMeshPro>(true).text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerProfileMigratesLegacyPrefsOnFirstLoad()
        {
            Object.Destroy(_controller.gameObject);
            yield return null;
            PlayerProfileStore.DeleteAll();
            PlayerPrefs.SetInt(PlayerProfileStore.CampaignHighestUnlockedKey, 7);
            PlayerPrefs.SetInt(PlayerProfileStore.CampaignBestScoreKeyPrefix + 3, 1500);
            PlayerPrefs.SetInt(PlayerProfileStore.CampaignStreakCountKey, 5);
            PlayerPrefs.SetString(PlayerProfileStore.CampaignStreakDateKey, "2026-08-19");
            PlayerPrefs.SetInt(PlayerProfileStore.SettingsSoundKey, 0);
            PlayerPrefs.SetInt(PlayerEconomyStore.InitializedKey, 1);
            PlayerPrefs.SetInt(PlayerEconomyStore.CoinsKey, 750);
            PlayerPrefs.SetInt(PlayerEconomyStore.LivesKey, 2);
            PlayerPrefs.Save();

            var root = new GameObject("Prototype Flow Test Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;

            var profile = GetProfile();
            Assert.AreEqual(7, profile.campaign.highestUnlocked);
            Assert.AreEqual(7, profile.campaign.selectedLevelId);
            Assert.AreEqual(1500, PlayerProfiles.GetBestScore(profile, 3));
            Assert.AreEqual(5, profile.daily.streakCount);
            Assert.AreEqual("2026-08-19", profile.daily.streakLastDateKey);
            Assert.IsFalse(profile.settings.sound);
            Assert.AreEqual(750, profile.economy.coins);
            Assert.AreEqual(2, GetField<PlayerEconomy>("_economy").Lives);
            Assert.AreEqual("2", FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual(
                "Level 7",
                FindTransform("Home Level Button").GetComponentInChildren<TextMeshPro>(true).text);
        }

        [UnityTest]
        public IEnumerator AbandonedCampaignRoundSpendsALifeOnNextLaunch()
        {
            var profile = GetProfile();
            Assert.AreEqual(5, GetField<PlayerEconomy>("_economy").Lives);
            PlayerProfiles.SetCampaignRoundInProgress(profile, true);
            PlayerProfileStore.Save(profile);

            Object.Destroy(_controller.gameObject);
            yield return null;

            var root = new GameObject("Prototype Flow Test Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;

            Assert.IsFalse(GetProfile().flags.campaignRoundInProgress);
            Assert.AreEqual(4, GetField<PlayerEconomy>("_economy").Lives);
            Assert.AreEqual("4", FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text);
        }

        [UnityTest]
        public IEnumerator HomeLivesRibbonShowsRegenTimerWhenOutOfLives()
        {
            var economy = GetField<PlayerEconomy>("_economy");
            var now = System.DateTime.UtcNow;
            while (economy.Lives > 0)
            {
                Assert.IsTrue(economy.TrySpendLife(now));
            }

            InvokePrivate("RefreshHomeLivesLabel");
            var text = FindTransform("Home Lives Label").GetComponent<TextMeshPro>().text;
            StringAssert.IsMatch(@"^[0-9]+:[0-9]{2}$", text);
            Assert.AreNotEqual("0", text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CorruptProfileFileRecoversFromBackup()
        {
            var original = GetProfile();
            original.campaign.highestUnlocked = 5;
            original.economy.coins = 880;
            PlayerProfiles.Clamp(original);
            PlayerProfileStore.Save(original);

            System.IO.File.WriteAllText(PlayerProfileStore.FilePath, "{ this is not a profile");
            PlayerPrefs.DeleteKey(PlayerProfileStore.ProfileJsonKey);
            PlayerPrefs.Save();

            Object.Destroy(_controller.gameObject);
            yield return null;

            var root = new GameObject("Prototype Flow Test Root");
            _controller = root.AddComponent<SoliverePrototypeController>();
            yield return null;

            var recovered = GetProfile();
            Assert.AreEqual(original.installId, recovered.installId);
            Assert.AreEqual(5, recovered.campaign.highestUnlocked);
            Assert.AreEqual(880, recovered.economy.coins);
        }

        [UnityTest]
        public IEnumerator DailyPuzzleStartsSharedSeedOncePerEasternDayAndStaysPinnedToHomeChrome()
        {
            var daily = FindTransform("Home Daily Puzzle Button");
            Assert.AreEqual("Home Overlay", daily.parent.name);
            Assert.AreEqual("Home Overlay", FindTransform("Home Level Button").parent.name);
            StringAssert.Contains("Daily Puzzle", daily.GetComponentInChildren<TextMeshPro>(true).text.Replace('\n', ' '));

            var expectedSeed = DailyPuzzleSchedule.GetSeedForUtcDate(System.DateTime.UtcNow);
            Click("Home Daily Puzzle Button");
            yield return null;

            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNotNull(GetRound());
            Assert.AreEqual(expectedSeed, System.Convert.ToInt32(GetRound().Seed));
            Assert.AreEqual(0, GetField<LevelDefinition>("_level").Id);
            Assert.IsTrue(GetField<bool>("_dailyMode"));
            Assert.AreEqual(RoundMode.Daily, GetField<RoundSession>("_roundSession").Mode);
            Assert.AreEqual(string.Empty, GetProfile().daily.playedDateKey);

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return SkipClearCelebrationIfPresent();
            Assert.AreEqual("#1 of 1", FindTransform("Results Rank").GetComponent<TextMeshPro>().text);
            Click("Results Home Button");
            yield return null;

            Assert.AreEqual(
                DailyPuzzleSchedule.FormatDateKey(System.DateTime.UtcNow),
                GetProfile().daily.playedDateKey);
            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsNull(GetRound());
            StringAssert.Contains("Check Status", FindTransform("Home Daily Puzzle Button").GetComponentInChildren<TextMeshPro>(true).text.Replace('\n', ' '));

            Click("Home Daily Puzzle Button");
            yield return null;

            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsFalse(IsActive("Home Overlay"));
            Assert.IsNull(GetRound());
            Assert.AreEqual("#1 of 1", FindTransform("Results Rank").GetComponent<TextMeshPro>().text);
            Click("Results Home Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsFalse(IsActive("Results Overlay"));
            StringAssert.Contains("Check Status", FindTransform("Home Daily Puzzle Button").GetComponentInChildren<TextMeshPro>(true).text.Replace('\n', ' '));

            Click("Home Daily Puzzle Button");
            yield return null;

            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsNull(GetRound());
        }

        [UnityTest]
        public IEnumerator TimerWaitsAtFullTimeUntilFirstMove()
        {
            ClickHomePlay();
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
        public IEnumerator SettingsDoesNotResetRoundAndTimerKeepsRunning()
        {
            ClickHomePlay();
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();

            Click("Draw Hit Area");
            yield return null;

            Click("Settings Button");
            yield return null;
            var duringSettings = GetRemainingSeconds();
            yield return new WaitForSeconds(0.35f);

            Assert.IsTrue(IsActive("Settings Overlay"));
            Assert.IsTrue(IsActive("Settings Overlay Art"));
            Assert.AreEqual("settings", FindTransform("Settings Overlay Art").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual("SETTINGS", FindTransform("Settings Title").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("MUSIC", FindTransform("Settings Music Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("SOUND FX", FindTransform("Settings Sound Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("VIBRATIONS", FindTransform("Settings Vibrations Label").GetComponent<TextMeshPro>().text);
            Assert.AreSame(round, GetRound());
            Assert.Less(GetRemainingSeconds(), duringSettings);

            var drawCount = round.CurrentDraw().Count;
            Click("Draw Hit Area");
            yield return null;
            Assert.AreEqual(drawCount, GetRound().CurrentDraw().Count);

            Click("Sound Setting");
            yield return null;

            Assert.IsFalse(GetProfile().settings.sound);
            Assert.AreEqual("OFF", FindTransform("Sound Setting").GetComponentInChildren<TextMeshPro>(true).text);

            Click("Settings Close Button");
            yield return null;

            Assert.IsFalse(IsActive("Settings Overlay"));
            Assert.AreSame(round, GetRound());
            Assert.IsFalse(GetEnded());
        }

        [UnityTest]
        public IEnumerator RenderedLayoutKeepsZonesSeparatedAndDebugOverlayToggleable()
        {
            ClickHomePlay();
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
            var boosterAuto = FindTransform("Booster Auto");
            var boosterStreak = FindTransform("Booster Streak");
            var boosterShuffle = FindTransform("Booster Shuffle");
            Assert.IsNotNull(FindTransform("Play Boosters"));
            Assert.IsNotNull(boosterAuto);
            Assert.IsNotNull(boosterStreak);
            Assert.IsNotNull(boosterShuffle);
            Assert.IsNull(TryFindTransform("Booster Time"));
            Assert.IsNull(TryFindTransform("Booster Auto Rim"));
            var boosterWell = FindTransform("Play Booster Well").GetComponent<SpriteRenderer>();
            Assert.IsNotNull(boosterWell.sprite);
            Assert.AreEqual(PrototypeSpriteFactory.CreateMissionHeroSprite(), boosterWell.sprite);
            Assert.Less(boosterAuto.position.y, FindTransform("Undo Button").position.y - 0.12f);
            Assert.Greater(boosterAuto.position.x, FindTransform("Draw Area").position.x);
            Assert.Less(boosterShuffle.position.x, FindTransform("Hold Area").position.x);
            Assert.AreEqual(boosterAuto.position.y, boosterStreak.position.y, 0.02f);
            Assert.AreEqual(boosterAuto.position.y, boosterShuffle.position.y, 0.02f);
            Assert.AreEqual(0f, boosterStreak.position.x, 0.05f);
            Assert.AreEqual(PrototypeVisualMetrics.PlayBoosterSlotSpacing, boosterStreak.position.x - boosterAuto.position.x, 0.05f);
            Assert.AreEqual(PrototypeVisualMetrics.PlayBoosterSlotSpacing, boosterShuffle.position.x - boosterStreak.position.x, 0.05f);
            Assert.IsNull(TryFindTransform("Booster Auto Count"));
            Assert.IsNull(TryFindTransform("Booster Streak Count"));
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
            Assert.AreEqual(PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth), FindTransform("Draw Stack").GetComponent<SpriteRenderer>().bounds.size.x, 0.05f);
            Assert.AreEqual(PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth) * PrototypeVisualMetrics.TileAspect, FindTransform("Draw Stack").GetComponent<SpriteRenderer>().bounds.size.y, 0.05f);
            Assert.Less(FindTransform("Draw Stack").GetComponent<SpriteRenderer>().bounds.size.x, layout.DrawHoldWellWidth);
            Assert.Less(FindTransform("Draw Stack").GetComponent<SpriteRenderer>().bounds.size.y, layout.DrawHoldWellHeight);
            Assert.AreEqual("draw_area", FindTransform("Draw Area").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual("hold_area", FindTransform("Hold Area").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual("DRAW", FindTransform("Draw Label").GetComponentInChildren<TextMeshPro>().text);
            Assert.AreEqual("HOLD", FindTransform("Hold Label").GetComponentInChildren<TextMeshPro>().text);
            Assert.Greater(FindTransform("Draw Label").position.y, FindTransform("Draw Area").GetComponent<SpriteRenderer>().bounds.max.y);
            Assert.Greater(FindTransform("Hold Label").position.y, FindTransform("Hold Area").GetComponent<SpriteRenderer>().bounds.max.y);
            Assert.IsNotNull(FindTransform("Draw Redraw Arrow"));
            var playMotion = FindTransform("Background Motion");
            Assert.IsNotNull(playMotion.GetComponent<FeltTableMotion>());
            Assert.IsNotNull(playMotion.Find("Felt Lamp"));
            Assert.IsNotNull(playMotion.Find("Felt Sheen 0"));
            Assert.IsNotNull(playMotion.Find("Felt Sheen 1"));
            Assert.IsNotNull(playMotion.Find("Felt Sheen 2"));
            var playLamp = playMotion.Find("Felt Lamp").GetComponent<SpriteRenderer>();
            Assert.AreEqual(PrototypeVisualMetrics.PlayFeltLampOpacity, playLamp.color.a, 0.02f);
            Assert.IsNull(TryFindTransform("Sky Clouds"));
            Assert.IsNull(TryFindTransform("Ice Glint 1"));
            Assert.AreEqual(-100, FindTransform("Background").GetComponent<SpriteRenderer>().sortingOrder);
            var tableFelt = FindTransform("Background").GetComponent<SpriteRenderer>().sprite.texture.GetPixel(8, 8);
            Assert.AreEqual(SolivereTheme.Felt.r, tableFelt.r, 0.18f);
            Assert.AreEqual(SolivereTheme.Felt.g, tableFelt.g, 0.18f);
            Assert.AreEqual(SolivereTheme.Felt.b, tableFelt.b, 0.18f);
            Assert.AreEqual(drawBounds.size.x, holdBounds.size.x, 0.01f);
            Assert.AreEqual(drawBounds.size.y, holdBounds.size.y, 0.01f);
            Assert.IsTrue(Object.FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None).Any(text => text.text == "DRAW"));
            Assert.IsTrue(Object.FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None).Any(text => text.text == "HOLD"));

            Click("Booster Streak");
            yield return null;
            Assert.IsFalse(FindTransform("Booster Streak").GetComponent<BoxCollider2D>().enabled);
            Assert.Less(FindTransform("Booster Streak Icon").GetComponent<SpriteRenderer>().color.a, 0.5f);
            Assert.AreEqual(25, GetRound().Scoring.StreakBoostPercent);
            Click("Booster Streak");
            yield return null;
            Assert.AreEqual(25, GetRound().Scoring.StreakBoostPercent);

            _controller.SetDebugLayoutZonesVisible(false);
            yield return null;

            Assert.IsFalse(debugZones.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator PerformanceHudIsHiddenAndToggleableForDeviceDiagnostics()
        {
            ClickHomePlay();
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
            ClickHomePlay();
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
            ClickHomePlay();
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
        public IEnumerator AreYouSureOverlayIsShorterThanItsWidth()
        {
            ClickHomePlay();
            yield return null;
            Click("End Button");
            yield return null;

            var art = FindTransform("Are You Sure Overlay Art").GetComponent<SpriteRenderer>();
            var yes = FindTransform("End Yes Button");
            var no = FindTransform("End No Button");
            Assert.AreEqual("dialog", art.sprite.texture.name);
            Assert.AreEqual("ARE YOU SURE?", FindTransform("Are You Sure Title").GetComponent<TextMeshPro>().text);
            Assert.Less(art.bounds.size.y, art.bounds.size.x * 0.82f);
            Assert.Greater(yes.position.y, no.position.y);
            Assert.Less(yes.position.y - no.position.y, 1.4f);
            Assert.Less(art.bounds.max.y - yes.position.y, 3.2f);
            Assert.Greater(art.bounds.max.y - yes.position.y, 1.2f);
        }

        [UnityTest]
        public IEnumerator AreYouSureYesAndNoButtonsReceivePointerHits()
        {
            ClickHomePlay();
            yield return new WaitForSeconds(0.85f);
            Click("End Button");
            yield return null;

            Assert.IsTrue(IsActive("End Confirmation Overlay"));
            Assert.AreEqual("End Yes Button", HitClickTargetName("End Yes Button"));
            Assert.AreEqual("End No Button", HitClickTargetName("End No Button"));
        }

        [UnityTest]
        public IEnumerator EndYesShowsResultsWithScoreBreakdown()
        {
            ClickHomePlay();
            yield return null;

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return SkipClearCelebrationIfPresent();

            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsTrue(IsActive("Score Breakdown"));
            Assert.AreEqual("results", FindTransform("Round Over Overlay Art").GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual("ROUND OVER", FindTransform("Results Title").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("TARGET SCORE", FindTransform("Results Target Label").GetComponent<TextMeshPro>().text);
            Assert.AreEqual("TIME BONUS", FindTransform("TIME BONUS Label").GetComponent<TextMeshPro>().text);
            Assert.Greater(
                FindTransform("TIME BONUS Label").position.y,
                FindTransform("Round Over Overlay Art").GetComponent<SpriteRenderer>().bounds.min.y);
            Assert.IsTrue(GetEnded());
            Assert.IsTrue(GetRound().GameFinalized);
            Assert.IsNull(FindNamedTransform("Breakdown Toggle Button"));
            Assert.IsFalse(FindTransform("Try Again Button").GetComponent<BoxCollider2D>().enabled);
            Assert.IsFalse(FindTransform("Results Home Button").GetComponent<BoxCollider2D>().enabled);

            yield return new WaitForSeconds(2.6f);
            Assert.IsTrue(FindTransform("Try Again Button").GetComponent<BoxCollider2D>().enabled);
            Assert.IsTrue(FindTransform("Results Home Button").GetComponent<BoxCollider2D>().enabled);
        }

        [UnityTest]
        public IEnumerator ResultsHomeReturnsToMenuAndTryAgainStartsFreshRound()
        {
            ClickHomePlay();
            yield return null;
            var firstRound = GetRound();

            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return SkipClearCelebrationIfPresent();
            Click("Results Home Button");
            yield return null;

            Assert.IsTrue(IsActive("Home Overlay"));
            Assert.IsNull(GetRound());

            ClickHomePlay();
            yield return null;
            Click("End Button");
            yield return null;
            Click("End Yes Button");
            yield return SkipClearCelebrationIfPresent();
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
            ClickHomePlay();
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
            ClickHomePlay();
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
            ClickHomePlay();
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
            ClickHomePlay();
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();
            var layout = GetField<PrototypeLayout>("_layout");

            Click("Draw Hit Area");
            yield return null;

            Assert.AreEqual(0, GetVisualInputLockCount());

            while (round.StockPile.Count > 0)
            {
                Click("Draw Hit Area");
                yield return null;
                var drawStack = FindTransform("Draw Stack").GetComponent<SpriteRenderer>();
                if (drawStack.enabled)
                {
                    Assert.AreEqual(
                        PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth),
                        drawStack.bounds.size.x,
                        0.08f,
                        "Draw stack width should stay at well rest size while rapidly drawing.");
                }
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
                var tileBack = PrototypeSpriteFactory.LoadTileSprite(PrototypeSpriteFactory.TileBackResource);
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
                    Assert.AreEqual(PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth), view.SpriteRenderer.bounds.size.x, 0.05f, "Recycled tile " + tileId + " should settle at well rest size.");
                    Assert.AreEqual(PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth) * PrototypeVisualMetrics.TileAspect, view.SpriteRenderer.bounds.size.y, 0.05f, "Recycled tile " + tileId + " back should match the well rest height.");
                    Assert.AreEqual(layout.TileWidth, view.TargetWorldWidth, 0.001f);
                    Assert.LessOrEqual(Vector3.Distance(view.transform.position, layout.DrawPosition), layout.TileWidth * 0.35f, "Recycled tile " + tileId + " should settle into the draw pile.");
                }
            }
        }

        [UnityTest]
        public IEnumerator HoldButtonStoresSelectedTileAndUndoRestoresIt()
        {
            ClickHomePlay();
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
        public IEnumerator HoldTileGrowsToPlayfieldSizeWhenDraggedOntoWasteMatch()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 2,
                    DrawCount = 1,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("club", TileState.Left),
                    ("heart", TileState.Right),
                    ("heart", TileState.Left)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var holdView = GetView(3);
            _controller.TapTile(holdView);
            yield return null;
            Click("Hold Hit Area");
            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + PrototypeVisualMetrics.WellRestAnimationSeconds + 0.05f);
            Assert.AreEqual(3, round.HoldTileId);

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var wasteView = GetView(2);
            Assert.IsTrue(round.IsValidMatchTarget(3, 2));

            var layout = GetField<PrototypeLayout>("_layout");
            var wellScale = PrototypeVisualMetrics.WellRestScale(layout.TileWidth);
            Assert.AreEqual(layout.TileWidth, holdView.TargetWorldWidth, 0.02f);
            Assert.AreEqual(wellScale, holdView.WellRestScale, 0.02f);
            Assert.AreEqual(wellScale, holdView.transform.localScale.x, 0.08f);

            _controller.BeginDrag(holdView);
            holdView.transform.position = wasteView.transform.position;
            _controller.UpdateDrag(holdView);
            yield return null;

            Assert.AreEqual(layout.TileWidth, holdView.TargetWorldWidth, 0.02f);
            Assert.AreEqual(PrototypeVisualMetrics.TilePickupScale, holdView.transform.localScale.x, 0.08f);

            _controller.EndDrag(holdView);
            yield return null;
            Assert.IsTrue(
                !holdView.gameObject.activeSelf || holdView.IsRemoving,
                "Hold tile should start its match pop immediately.");
            yield return new WaitForSeconds(PrototypeVisualMetrics.MatchSnapAnimationSeconds + 0.08f);

            AssertHoldMatchViewsCleared(round, holdView, wasteView, "Hold to waste fan");

            InvokePrivate("RefreshAllViews", "after hold match", null, null, null, null, false);
            yield return null;
            AssertHoldMatchViewsCleared(round, holdView, wasteView, "Hold to waste fan after refresh");
        }

        [UnityTest]
        public IEnumerator HoldTileMatchToPyramidClearsBothViews()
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
                    ("club", TileState.Left),
                    ("heart", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var holdView = GetView(4);
            var pyramidView = GetView(2);
            _controller.TapTile(holdView);
            yield return null;
            Click("Hold Hit Area");
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(4, round.HoldTileId);
            Assert.IsTrue(round.IsValidMatchTarget(4, 2));

            _controller.BeginDrag(holdView);
            holdView.transform.position = pyramidView.transform.position;
            _controller.UpdateDrag(holdView);
            yield return null;
            _controller.EndDrag(holdView);
            yield return null;
            Assert.IsTrue(
                !holdView.gameObject.activeSelf || holdView.IsRemoving,
                "Hold tile should start its match pop immediately.");
            yield return new WaitForSeconds(PrototypeVisualMetrics.MatchSnapAnimationSeconds + 0.08f);

            AssertHoldMatchViewsCleared(round, holdView, pyramidView, "Hold to pyramid");

            InvokePrivate("RefreshAllViews", "after hold pyramid match", null, null, null, null, false);
            yield return null;
            AssertHoldMatchViewsCleared(round, holdView, pyramidView, "Hold to pyramid after refresh");
        }

        [UnityTest]
        public IEnumerator HoldMatchHideSurvivesDropHomeInterrupt()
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
                    ("club", TileState.Left),
                    ("heart", TileState.Left),
                    ("spade", TileState.Right),
                    ("heart", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var holdView = GetView(4);
            var pyramidView = GetView(2);
            _controller.TapTile(holdView);
            yield return null;
            Click("Hold Hit Area");
            yield return new WaitForSeconds(0.25f);

            _controller.BeginDrag(holdView);
            holdView.transform.position = pyramidView.transform.position;
            _controller.EndDrag(holdView);
            holdView.AnimateDropHome(PrototypeVisualMetrics.TileDropSettleSeconds);
            pyramidView.AnimateDropHome(PrototypeVisualMetrics.TileDropSettleSeconds);
            yield return null;

            AssertHoldMatchViewsCleared(round, holdView, pyramidView, "Hold match after drop-home interrupt");
        }

        [UnityTest]
        public IEnumerator RapidDrawClicksDoNotWidenDrawStack()
        {
            ClickHomePlay();
            yield return new WaitForSeconds(0.85f);
            var round = GetRound();
            var drawStack = FindTransform("Draw Stack").GetComponent<SpriteRenderer>();
            var layout = GetField<PrototypeLayout>("_layout");
            var expectedWidth = PrototypeVisualMetrics.DrawHoldTileWidth(layout.TileVisualWidth);

            Assert.Greater(round.StockPile.Count, 8, "Campaign board should have enough stock to pulse the draw stack.");
            for (var i = 0; i < 8; i++)
            {
                Click("Draw Hit Area");
            }

            yield return new WaitForSeconds(0.22f);
            Assert.Greater(round.WastePile.Count, 0, "Draw clicks should deal waste tiles.");
            Assert.AreEqual(expectedWidth, drawStack.bounds.size.x, 0.05f);
            Assert.Less(drawStack.bounds.size.x, layout.DrawHoldWellWidth);
        }

        [UnityTest]
        public IEnumerator InvalidDropReturnsTileToHomeInsteadOfLeavingIt()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1, 2),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("club", TileState.Left),
                    ("heart", TileState.Left),
                    ("star", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var view = GetView(2);
            _controller.BeginDrag(view);
            view.transform.position = new Vector3(-3.2f, 3.4f, 0f);
            _controller.EndDrag(view);
            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + 0.05f);

            Assert.IsFalse(round.GetTile(2).IsRemoved);
            Assert.IsTrue(view.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(view.transform.position, view.HomePosition), 0.05f);
            Assert.AreEqual(TileZone.Board, round.GetTileZone(2));
        }

        [UnityTest]
        public IEnumerator HoldTileDroppedOnBoardReturnsToHoldWell()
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
                    ("club", TileState.Left),
                    ("heart", TileState.Left),
                    ("star", TileState.Right),
                    ("diamond", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var holdView = GetView(4);
            _controller.TapTile(holdView);
            yield return null;
            Click("Hold Hit Area");
            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + PrototypeVisualMetrics.WellRestAnimationSeconds + 0.05f);

            Assert.AreEqual(4, round.HoldTileId);
            Assert.AreEqual(TileZone.Hold, round.GetTileZone(4));
            var layout = GetField<PrototypeLayout>("_layout");
            var wellScale = PrototypeVisualMetrics.WellRestScale(layout.TileWidth);
            Assert.AreEqual(wellScale, holdView.transform.localScale.x, 0.05f);
            Assert.AreEqual(layout.TileVisualWidth, holdView.GetComponent<BoxCollider2D>().bounds.size.x, 0.08f);
            Assert.IsNull(holdView.transform.Find("Tile Contact Shadow"));

            _controller.BeginDrag(holdView);
            holdView.transform.position = new Vector3(-2.8f, 3.2f, 0f);
            _controller.EndDrag(holdView);
            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + PrototypeVisualMetrics.WellRestAnimationSeconds + 0.05f);

            Assert.AreEqual(4, round.HoldTileId, "Hold tile must stay in Hold until it is matched.");
            Assert.AreEqual(TileZone.Hold, round.GetTileZone(4));
            Assert.IsTrue(holdView.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(holdView.transform.position, holdView.HomePosition), 0.08f);
            Assert.AreEqual(layout.TileWidth, holdView.TargetWorldWidth, 0.05f);
            Assert.AreEqual(wellScale, holdView.WellRestScale, 0.02f);
            Assert.AreEqual(layout.TileVisualWidth, holdView.GetComponent<BoxCollider2D>().bounds.size.x, 0.08f);
        }

        [UnityTest]
        public IEnumerator DroppingOnWasteFanDoesNotStoreHold()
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
                    ("club", TileState.Left),
                    ("heart", TileState.Left),
                    ("star", TileState.Right),
                    ("diamond", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            Click("Draw Hit Area");
            yield return new WaitForSeconds(0.25f);
            var boardView = GetView(2);
            var wasteView = GetView(4);
            Assert.IsFalse(round.IsValidMatchTarget(2, 4));

            _controller.BeginDrag(boardView);
            boardView.transform.position = wasteView.transform.position;
            _controller.EndDrag(boardView);
            yield return new WaitForSeconds(PrototypeVisualMetrics.TileArrivalAnimationSeconds + 0.05f);

            Assert.IsFalse(round.HoldTileId.HasValue, "A miss onto the waste fan must not steal the tile into Hold.");
            Assert.AreEqual(TileZone.Board, round.GetTileZone(2));
            Assert.AreEqual(TileZone.WasteVisible, round.GetTileZone(4));
            Assert.Less(Vector3.Distance(boardView.transform.position, boardView.HomePosition), 0.08f);
        }

        [UnityTest]
        public IEnumerator TileTapClearOrMatchUpdatesScoreAndUndoRestoresIt()
        {
            ClickHomePlay();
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
        public IEnumerator DraggingOverValidMatchEnlargesTarget()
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
            var dragScale = drag.transform.localScale.x;
            var targetScaleBefore = target.transform.localScale.x;
            drag.transform.position = target.transform.position;
            _controller.UpdateDrag(drag);
            yield return null;

            Assert.Greater(target.transform.localScale.x, targetScaleBefore);
            Assert.AreEqual(dragScale, drag.transform.localScale.x, 0.01f);
            AssertUnselectedColor(target);
            AssertUnselectedColor(drag);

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
        public IEnumerator BoardClearUsesHudRemainingSecondsForTimeBonus()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 0,
                    CompleteTileCount = 0,
                    TimerLengthSeconds = 240
                },
                TileOrder(("heart", TileState.Complete)));
            var level = new LevelDefinition(
                id: 100,
                seed: "hud-time-bonus-test",
                timeLimitSeconds: 240,
                oneStarScore: 2000,
                twoStarScore: 3000,
                threeStarScore: 4000,
                difficultyScore: 1.0);
            _controller.StartRoundForTests(round, level);
            yield return null;

            SetField("_remainingSeconds", 12.01f);
            InvokePrivate("SyncRoundTimer");
            _controller.TapTile(GetView(1));
            yield return null;

            Assert.IsTrue(round.GameFinalized);
            Assert.AreEqual(130, round.Scoring.State.TimeBonus);
        }

        [UnityTest]
        public IEnumerator BoardClearPlaysSummitCelebrationThenResults()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 0,
                    CompleteTileCount = 0
                },
                TileOrder(("heart", TileState.Complete)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            _controller.TapTile(GetView(1));
            yield return null;

            Assert.IsTrue(round.GameFinalized);
            Assert.IsTrue(GetEnded());
            Assert.IsFalse(IsActive("Results Overlay"));
            Assert.IsNotNull(FindNamedTransform("Clear Celebration"));
            Assert.IsNotNull(FindNamedTransform("Clear Celebration Lockup"));

            yield return new WaitUntil(() => FindTransform("Clear Celebration Skip").GetComponent<BoxCollider2D>().enabled);
            Click("Clear Celebration Skip");
            yield return null;

            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsNull(FindNamedTransform("Clear Celebration"));
            Assert.IsTrue(IsActive("Score Breakdown"));
            Assert.IsFalse(FindTransform("Try Again Button").GetComponent<BoxCollider2D>().enabled);

            yield return new WaitForSeconds(2.6f);
            Assert.IsTrue(FindTransform("Try Again Button").GetComponent<BoxCollider2D>().enabled);
        }

        [UnityTest]
        public IEnumerator BoardClearSweepsUnusedTilesIntoScoreThenResults()
        {
            var round = GameRound.CreateFromTileOrder(
                new GameConfig
                {
                    Board = BoardLayout.Pyramid(1),
                    DrawPileCount = 2,
                    DrawCount = 1,
                    CompleteTileCount = 0
                },
                TileOrder(
                    ("heart", TileState.Complete),
                    ("spade", TileState.Left),
                    ("club", TileState.Right)));
            _controller.StartRoundForTests(round, TestLevel());
            yield return null;

            var leftoverA = GetView(2);
            var leftoverB = GetView(3);
            _controller.TapTile(GetView(1));
            yield return null;

            Assert.IsTrue(round.IsBoardCleared());
            Assert.IsFalse(round.GetTile(2).IsRemoved);
            Assert.IsFalse(round.GetTile(3).IsRemoved);
            Assert.IsFalse(IsActive("Results Overlay"));

            yield return new WaitUntil(() => leftoverA.IsRemoving || leftoverA.IsAnimating);
            Assert.IsTrue(leftoverA.gameObject.activeSelf || leftoverA.IsRemoving);
            Assert.IsTrue(leftoverB.gameObject.activeSelf || leftoverB.IsRemoving || leftoverB.IsAnimating);

            yield return SkipClearCelebrationIfPresent();
            Assert.IsTrue(IsActive("Results Overlay"));
            Assert.IsFalse(leftoverA.gameObject.activeSelf);
            Assert.IsFalse(leftoverB.gameObject.activeSelf);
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
            ClickHomePlay();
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
            yield return SkipClearCelebrationIfPresent();

            Assert.IsTrue(IsActive("Score Breakdown"));
            Assert.AreEqual("-50", GetBreakdownRedrawText().text);
        }

        private static void AssertButtonTemplate(string objectName, string label, string textureName = "button_template")
        {
            var root = FindTransform(objectName);
            var background = root.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(background, objectName + " needs a sprite.");
            Assert.IsNotNull(background.sprite, objectName + " needs a button sprite.");
            Assert.AreEqual(textureName, background.sprite.texture.name);
            Assert.AreEqual(SpriteDrawMode.Sliced, background.drawMode);
            Assert.AreEqual(background.transform.localScale.x, background.transform.localScale.y, 0.001f);
            Assert.AreEqual(
                background.sprite.rect.height * 0.5f,
                background.sprite.border.x,
                1f);
            var layers = root.GetComponentsInChildren<TextMeshPro>(true);
            Assert.AreEqual(SummitEnamelText.LayerCount, layers.Length, objectName + " should use enamel lettering layers.");
            var text = root.GetComponentInChildren<TextMeshPro>(true);
            Assert.IsNotNull(text, objectName + " needs runtime label text.");
            StringAssert.Contains(label, text.text);
        }

        private static void AssertPillButton(string objectName, string label)
        {
            AssertButtonTemplate(objectName, label, "pill");
        }

        private static void AssertHomeHeaderWell(string rootName, string ribbonName, string iconName, string labelName)
        {
            var root = FindTransform(rootName);
            var ribbon = FindTransform(ribbonName).GetComponent<SpriteRenderer>();
            var icon = FindTransform(iconName).GetComponent<SpriteRenderer>();
            var label = FindTransform(labelName).GetComponent<TextMeshPro>();
            Assert.AreEqual(root, ribbon.transform.parent);
            Assert.AreEqual(root, icon.transform.parent);
            Assert.AreEqual("ribbon", ribbon.sprite.texture.name);
            Assert.AreEqual(SpriteDrawMode.Simple, ribbon.drawMode);

            var ribbonBounds = ribbon.bounds;
            var iconBounds = icon.bounds;
            Assert.Less(iconBounds.min.x, ribbonBounds.min.x, iconName + " should hang off the left of the ribbon.");
            Assert.Greater(iconBounds.max.x, ribbonBounds.min.x + 0.08f, iconName + " should overlap the ribbon.");
            Assert.Less(iconBounds.min.y, ribbonBounds.min.y, iconName + " should hang below the ribbon.");
            Assert.Greater(iconBounds.max.y, ribbonBounds.max.y, iconName + " should hang above the ribbon.");
            Assert.Greater(label.transform.position.x, icon.transform.position.x);
            Assert.Greater(label.transform.position.x, ribbonBounds.min.x);
            Assert.Less(label.transform.position.x, ribbonBounds.max.x);

            var ink = SolivereType.Ink();
            Assert.AreEqual(ink.FaceTop, label.colorGradient.topLeft);
            Assert.AreEqual(ink.FaceBottom, label.colorGradient.bottomLeft);
        }

        private static void AssertHomeHeaderRow()
        {
            var worldWidth = PrototypeVisualMetrics.PortraitWorldHeight * PrototypeVisualMetrics.TargetPortraitAspect;
            var worldLeft = -worldWidth * 0.5f;
            var worldRight = worldWidth * 0.5f;
            var worldTop = PrototypeVisualMetrics.PortraitWorldHeight * 0.5f;
            var livesIcon = FindTransform("Home Lives Icon").GetComponent<SpriteRenderer>();
            var livesRibbon = FindTransform("Home Lives Ribbon").GetComponent<SpriteRenderer>();
            var coinIcon = FindTransform("Home Coin Icon").GetComponent<SpriteRenderer>();
            var coinRibbon = FindTransform("Home Coin Ribbon").GetComponent<SpriteRenderer>();
            var gear = FindTransform("Home Options Button").GetComponentInChildren<SpriteRenderer>(true);

            var livesLeft = Mathf.Min(livesIcon.bounds.min.x, livesRibbon.bounds.min.x);
            var livesRight = Mathf.Max(livesIcon.bounds.max.x, livesRibbon.bounds.max.x);
            var gearLeft = gear.bounds.min.x;
            var gearRight = gear.bounds.max.x;
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderSideInset, livesLeft - worldLeft, 0.08f);
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderSideInset, worldRight - gearRight, 0.08f);

            var coinMin = Mathf.Min(coinIcon.bounds.min.x, coinRibbon.bounds.min.x);
            var coinMax = Mathf.Max(coinIcon.bounds.max.x, coinRibbon.bounds.max.x);
            var livesToCoin = coinMin - livesRight;
            var coinToSettings = gearLeft - coinMax;
            Assert.Greater(livesToCoin, 0.20f);
            Assert.Greater(coinToSettings, 0.20f);
            Assert.AreEqual(livesToCoin, coinToSettings, 0.08f);

            var islandBottom = worldTop - PrototypeVisualMetrics.DynamicIslandTopWorldInset;
            var coinTop = Mathf.Max(coinIcon.bounds.max.y, coinRibbon.bounds.max.y);
            Assert.LessOrEqual(coinTop, islandBottom - PrototypeVisualMetrics.HomeHeaderBelowSafePad + 0.05f);

            Assert.AreEqual(livesIcon.transform.position.y, coinIcon.transform.position.y, 0.02f);
            Assert.AreEqual(livesIcon.transform.position.y, gear.transform.position.y, 0.02f);
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderIconSize, livesIcon.bounds.size.x, 0.12f);
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderGearSize, Mathf.Max(gear.bounds.size.x, gear.bounds.size.y), 0.12f);
        }

        private static void AssertInvisibleHitArea(string objectName)
        {
            var hit = FindTransform(objectName);
            Assert.IsNull(hit.GetComponent<SpriteRenderer>(), objectName + " should not draw a sprite.");
            Assert.IsNotNull(hit.GetComponent<BoxCollider2D>(), objectName + " needs a collider.");
            Assert.IsNotNull(hit.GetComponent<PrototypeClickTarget>(), objectName + " needs a click target.");
        }

        private static void AssertHomeHeaderHasNoGhostPlate()
        {
            var coinIcon = FindTransform("Home Coin Icon").GetComponent<SpriteRenderer>();
            var coinRibbon = FindTransform("Home Coin Ribbon").GetComponent<SpriteRenderer>();
            var coinTop = Mathf.Max(coinIcon.bounds.max.y, coinRibbon.bounds.max.y);
            var minX = Mathf.Min(coinIcon.bounds.min.x, coinRibbon.bounds.min.x) - 0.12f;
            var maxX = Mathf.Max(coinIcon.bounds.max.x, coinRibbon.bounds.max.x) + 0.12f;
            var minY = coinTop + 0.02f;
            var maxY = coinTop + 1.20f;
            var allowed = new HashSet<string>
            {
                "Home Header Felt",
                "Home Lives Ribbon",
                "Home Lives Icon",
                "Home Coin Ribbon",
                "Home Coin Icon",
                "Home Options Button Icon",
                "Home Background",
                "Felt Lamp",
                "Felt Sheen 0",
                "Felt Sheen 1",
                "Felt Sheen 2"
            };

            foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (renderer == null || !renderer.enabled || renderer.sprite == null)
                {
                    continue;
                }

                var bounds = renderer.bounds;
                if (bounds.max.x < minX || bounds.min.x > maxX || bounds.max.y < minY || bounds.min.y > maxY)
                {
                    continue;
                }

                Assert.IsTrue(
                    allowed.Contains(renderer.gameObject.name),
                    renderer.gameObject.name + " should not draw over the header above the coin well.");
            }
        }

        private static void AssertHomePlayTile(string objectName, string label)
        {
            var root = FindTransform(objectName);
            var backgroundTransform = root.Find(objectName + " Background");
            Assert.IsNotNull(backgroundTransform, objectName + " needs a background.");
            var background = backgroundTransform.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(background, objectName + " needs a sprite.");
            Assert.IsNotNull(background.sprite, objectName + " needs a tile sprite.");
            Assert.AreEqual("plaque", background.sprite.texture.name);
            Assert.AreEqual(SpriteDrawMode.Simple, background.drawMode);
            Assert.AreEqual(background.transform.localScale.x, background.transform.localScale.y, 0.001f);
            Assert.Less(background.sprite.border.x, background.sprite.rect.height * 0.40f);
            var tile = background.sprite.rect;
            var face = background.sprite.texture.GetPixel(
                (int)(tile.x + tile.width * 0.5f),
                (int)(tile.y + tile.height * 0.16f));
            Assert.AreEqual(SolivereTheme.Ivory.r, face.r, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.g, face.g, 0.22f);
            Assert.AreEqual(SolivereTheme.Ivory.b, face.b, 0.22f);
            Assert.IsNotNull(root.Find(objectName + " Icon"), objectName + " needs a plaque icon.");
            var layers = root.GetComponentsInChildren<TextMeshPro>(true);
            Assert.AreEqual(SummitEnamelText.LayerCount, layers.Length, objectName + " should use enamel lettering layers.");
            var enamel = root.GetComponentInChildren<SummitEnamelText>(true);
            Assert.IsNotNull(enamel, objectName + " needs enamel lettering.");
            var text = enamel.Face;
            Assert.IsNotNull(text, objectName + " needs runtime label text.");
            StringAssert.Contains(label, text.text);
            text.ForceMeshUpdate();
            Assert.AreEqual(1, text.textInfo.lineCount, objectName + " should stay on one line.");
            Assert.LessOrEqual(text.fontSize, PrototypeVisualMetrics.HomeGridLabelSize * 10f + 0.05f);
            Assert.GreaterOrEqual(text.fontSize, PrototypeVisualMetrics.HomeGridLabelMinSize * 10f - 0.05f);
            Assert.Less(text.transform.position.y, root.position.y - 0.12f);
            Assert.AreEqual(root.position.x, text.transform.position.x, 0.08f);
            var ink = SolivereType.Ink();
            Assert.AreEqual(ink.FaceTop, text.colorGradient.topLeft);
            Assert.AreEqual(ink.FaceBottom, text.colorGradient.bottomLeft);
            var sheen = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "Sheen");
            Assert.IsTrue(sheen == null || !sheen.gameObject.activeSelf, objectName + " tile text should not show a ghost copy.");
        }

        private static void AssertHomeGearButton()
        {
            var root = FindTransform("Home Options Button");
            Assert.IsNull(root.GetComponentInChildren<TextMeshPro>(true), "Home gear should not show SETTINGS.");
            var renderer = root.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(renderer, "Home gear needs a sprite.");
            Assert.IsNotNull(renderer.sprite, "Home gear needs the kit gear.");
            Assert.AreEqual("gear_button", renderer.sprite.texture.name);
            Assert.AreEqual(
                PrototypeVisualMetrics.HomeHeaderGearSize,
                Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y),
                0.12f);
            var collider = root.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(collider, "Home gear needs a collider.");
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderGearSize, collider.size.x, 0.02f);
            Assert.AreEqual(PrototypeVisualMetrics.HomeHeaderGearSize, collider.size.y, 0.02f);
        }

        private static void AssertHomeLevelShapeMatchesSingularIcons()
        {
            var levelIcon = FindTransform("Home Level Button Icon");
            Assert.IsNotNull(levelIcon.GetComponent<HomePlaqueIconMotion>(), "Level plaque should bounce like the other icons.");
            var art = levelIcon.Find("Art");
            Assert.IsNotNull(art, "Level plaque needs a single art child.");
            var pieces = art.GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(1, pieces.Length);
            StringAssert.Contains("_complete", pieces[0].sprite.texture.name);

            var storeArt = FindTransform("Home Store Button Icon").Find("Art").GetComponent<SpriteRenderer>();
            var storeSpan = Mathf.Max(storeArt.bounds.size.x, storeArt.bounds.size.y);
            var levelSpan = Mathf.Max(pieces[0].bounds.size.x, pieces[0].bounds.size.y);
            Assert.AreEqual(storeSpan, levelSpan, 0.08f);
        }

        private IEnumerator SkipClearCelebrationIfPresent()
        {
            var skip = FindNamedTransform("Clear Celebration Skip");
            if (skip == null)
            {
                yield return null;
                yield break;
            }

            yield return new WaitUntil(() =>
            {
                var target = FindNamedTransform("Clear Celebration Skip");
                var collider = target != null ? target.GetComponent<BoxCollider2D>() : null;
                return collider != null && collider.enabled;
            });
            Click("Clear Celebration Skip");
            yield return null;
        }

        private void ClickHomePlay()
        {
            Click("Home Level Button");
            Click("Home Play Button");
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

        private static Transform FindTransform(string objectName)
        {
            var found = FindNamedTransform(objectName);
            if (found == null)
            {
                Assert.Fail("Could not find transform named " + objectName + ".");
            }

            return found;
        }

        private static Transform FindNamedTransform(string objectName)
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

        private static void AssertPressSquash(string objectName, bool expected)
        {
            var target = FindTransform(objectName).GetComponent<PrototypeClickTarget>();
            Assert.IsNotNull(target, objectName + " needs a click target.");
            var field = typeof(PrototypeClickTarget).GetField("_squashRoot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing _squashRoot.");
            Assert.AreEqual(expected, field.GetValue(target) != null, objectName);
        }

        private static void AssertSquashRoot(string objectName, string squashRootName)
        {
            var target = FindTransform(objectName).GetComponent<PrototypeClickTarget>();
            Assert.IsNotNull(target, objectName + " needs a click target.");
            var field = typeof(PrototypeClickTarget).GetField("_squashRoot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing _squashRoot.");
            var squashRoot = field.GetValue(target) as Transform;
            Assert.IsNotNull(squashRoot, objectName + " should squash a child.");
            Assert.AreEqual(squashRootName, squashRoot.name);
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
            var method = typeof(SoliverePrototypeController).GetMethod("GetProgressScore", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing GetProgressScore.");
            return (int)method.Invoke(_controller, null);
        }

        private TextMeshPro GetTimerText()
        {
            return GetField<TextMeshPro>("_timerText");
        }

        private TextMeshPro GetBreakdownRedrawText()
        {
            return GetField<TextMeshPro>("_breakdownRedrawText");
        }

        private PrototypeTileView GetView(int tileId)
        {
            var views = GetField<Dictionary<int, PrototypeTileView>>("_viewsByTileId");
            Assert.IsTrue(views.TryGetValue(tileId, out var view), "Missing tile view for tile " + tileId + ".");
            return view;
        }

        private static void AssertHoldMatchViewsCleared(
            GameRound round,
            PrototypeTileView holdView,
            PrototypeTileView targetView,
            string context)
        {
            Assert.IsTrue(round.GetTile(holdView.TileId).IsRemoved, context + ": hold tile should be removed.");
            Assert.IsTrue(round.GetTile(targetView.TileId).IsRemoved, context + ": matched tile should be removed.");
            Assert.IsFalse(round.HoldTileId.HasValue, context + ": Hold well should be empty.");
            Assert.IsFalse(holdView.gameObject.activeSelf, context + ": hold tile view should hide.");
            Assert.IsFalse(targetView.gameObject.activeSelf, context + ": matched tile view should hide.");
        }

        private static void AssertSelectedColor(PrototypeTileView view)
        {
            Assert.AreEqual(new Color(1f, 0.95f, 0.55f, 1f), view.SpriteRenderer.color);
        }

        private static void AssertUnselectedColor(PrototypeTileView view)
        {
            Assert.AreEqual(Color.white, view.SpriteRenderer.color);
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

            return duration + Mathf.Max(0, count - 1) * stagger + PrototypeVisualMetrics.WellRestAnimationSeconds + 0.08f;
        }

        private T GetField<T>(string name)
        {
            var field = typeof(SoliverePrototypeController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name + ".");
            return (T)field.GetValue(_controller);
        }

        private PlayerProfile GetProfile()
        {
            return GetField<PlayerProfile>("_profile");
        }

        private void SeedCampaignProgress(int highestUnlocked, int selectedLevelId)
        {
            var profile = GetProfile();
            profile.campaign.highestUnlocked = highestUnlocked;
            profile.campaign.selectedLevelId = selectedLevelId;
            PlayerProfiles.Clamp(profile);
            PlayerProfileStore.Save(profile);
        }

        private void SetField(string name, object value)
        {
            var field = typeof(SoliverePrototypeController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name + ".");
            field.SetValue(_controller, value);
        }

        private void InvokePrivate(string name, params object[] args)
        {
            var method = typeof(SoliverePrototypeController).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing method " + name + ".");
            method.Invoke(_controller, args);
        }

        private string HitClickTargetName(string objectName)
        {
            var position = FindTransform(objectName).position;
            var method = typeof(SoliverePrototypeController).GetMethod("FindTopClickTargetAt", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing method FindTopClickTargetAt.");
            var target = (PrototypeClickTarget)method.Invoke(_controller, new object[] { position });
            Assert.IsNotNull(target, objectName + " should be hittable.");
            return target.name;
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

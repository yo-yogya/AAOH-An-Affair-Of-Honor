using System;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using AAOH.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHFantasyUITests
    {
        private Scene _previousScene;
        private bool _hadPreviousScene;

        [SetUp]
        public void SetUp()
        {
            _previousScene = SceneManager.GetActiveScene();
            _hadPreviousScene = _previousScene.IsValid() && !string.IsNullOrEmpty(_previousScene.path);
        }

        [TearDown]
        public void TearDown()
        {
            if (_hadPreviousScene && System.IO.File.Exists(_previousScene.path))
            {
                EditorSceneManager.OpenScene(_previousScene.path, OpenSceneMode.Single);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ChromeSprites_ExistUnderUiSpritesAndPackIntoAtlasV2()
        {
            AAOHFantasyArChromeBuilder.ChromeSprites chrome = AAOHFantasyArChromeBuilder.EnsureAllChromeAssets();
            AAOHUISpriteAtlasConfigurator.ConfigureAndPackUIAtlas();

            Assert.IsNotNull(chrome.ObsidianPanelFrame);
            Assert.IsNotNull(chrome.DetailCardFrame);
            Assert.IsNotNull(chrome.SpellCardFrame);
            Assert.IsNotNull(chrome.HexStatusBanner);
            Assert.IsNotNull(chrome.StarCrestMedallion);
            Assert.IsNotNull(chrome.BtnOrangeChamfer);
            Assert.IsNotNull(chrome.BtnEmeraldRunic);
            Assert.IsNotNull(chrome.ReadyDotIcon);
            Assert.IsNotNull(chrome.ArcaneRuneMaterial);

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AAOHUISpriteAtlasConfigurator.AtlasAssetPath);
            Assert.IsNotNull(atlas);
            Assert.GreaterOrEqual(atlas.spriteCount, 60, "SpriteAtlasV2 should pack 55 data/art icons + bronze-slate UI chrome.");
        }

        [Test]
        public void StatPreview_MatchesMasterSpecFormulaForPaths()
        {
            CombatConfigSO config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            GuildSO magma = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
            CombatPathSO aggr = AssetDatabase.LoadAssetAtPath<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Aggressive.asset");
            CombatPathSO def = AssetDatabase.LoadAssetAtPath<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Defensive.asset");
            TerrainSO volcanic = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");

            Assert.IsNotNull(config);
            Assert.IsNotNull(magma);
            Assert.IsNotNull(aggr);
            Assert.IsNotNull(def);
            Assert.IsNotNull(volcanic);

            CombatantPreviewStats aggrStats = AAOHCombatantStatPreview.Compute(config, magma, aggr, volcanic);
            CombatantPreviewStats defStats = AAOHCombatantStatPreview.Compute(config, magma, def, volcanic);

            Assert.AreEqual(900, aggrStats.MaxHealth);
            Assert.AreEqual(120, aggrStats.AttackPower);
            Assert.Less(aggrStats.Defense, config.BaseDefense);
            Assert.AreEqual(20, aggrStats.CritChancePercent);

            Assert.AreEqual(1200, defStats.MaxHealth);
            Assert.AreEqual(90, defStats.AttackPower);
            Assert.Greater(defStats.Defense, config.BaseDefense);
        }

        [Test]
        public void FloatingUnitPlate_ProjectsFrontWorldPointsAndRejectsBehindCamera()
        {
            var camGo = new GameObject("TestCam", typeof(Camera));
            var canvasGo = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var cam = camGo.GetComponent<Camera>();
                cam.transform.position = new Vector3(0f, 1.5f, -3f);
                cam.transform.LookAt(Vector3.zero);
                cam.pixelRect = new Rect(0f, 0f, 1080f, 1920f);

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var canvasRt = canvasGo.GetComponent<RectTransform>();
                canvasRt.sizeDelta = new Vector2(1080f, 1920f);

                bool frontOk = AAOHFloatingUnitPlate.ProjectWorldToParent(
                    new Vector3(0f, 1.0f, 0f), cam, canvasRt, canvas, new Vector2(80f, 100f), out Vector2 frontLocal);
                bool behindOk = AAOHFloatingUnitPlate.ProjectWorldToParent(
                    new Vector3(0f, 1.5f, -10f), cam, canvasRt, canvas, new Vector2(80f, 100f), out _);

                Assert.IsTrue(frontOk);
                Assert.IsFalse(behindOk, "Points behind camera must cull cleanly.");
                Assert.IsFalse(float.IsNaN(frontLocal.x));
                Assert.IsFalse(float.IsNaN(frontLocal.y));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void BuiltScene_CenteredSettings_GuildIconAndNameVisibility_AndBattleNavigationWork()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_AAOH/Scenes/AAOH_Battle.unity", OpenSceneMode.Additive);
            Assert.IsTrue(scene.IsValid());

            try
            {
                T FindInScene<T>(Func<T, bool> predicate = null) where T : Component
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        T[] matches = roots[i].GetComponentsInChildren<T>(true);
                        for (int j = 0; j < matches.Length; j++)
                        {
                            if (predicate == null || predicate(matches[j]))
                            {
                                return matches[j];
                            }
                        }
                    }
                    return null;
                }

                Transform FindTransformInScene(string goName) => FindInScene<Transform>(t => t.name == goName);

                // Horizontal scroll docks
                SpellBarController battleMoveBar = FindInScene<SpellBarController>(b => b.name == "BottomMoveListPanel");
                SpellBarController setupPreviewBar = FindInScene<SpellBarController>(b => b.name == "SetupSpellPreviewDock");
                Assert.IsNotNull(battleMoveBar);
                Assert.IsNotNull(setupPreviewBar);

                var battleScroll = battleMoveBar.GetComponentInChildren<ScrollRect>(true);
                Assert.IsTrue(battleScroll.horizontal && !battleScroll.vertical);
                var setupScroll = setupPreviewBar.GetComponentInChildren<ScrollRect>(true);
                Assert.IsTrue(setupScroll.horizontal && !setupScroll.vertical);

                // Centered Setup Settings Modal opens big across center of screen
                var setupUi = FindInScene<PreBattleSetupUI>();
                var setupBridge = FindInScene<AAOHSetupFantasyBridge>();
                var responsive = FindInScene<AAOHFantasyResponsiveLayout>();
                Assert.IsNotNull(setupUi);
                Assert.IsNotNull(setupBridge);
                Assert.IsNotNull(responsive);

                RectTransform setupModalRt = FindTransformInScene("SetupSettingsModal")?.GetComponent<RectTransform>();
                RectTransform battleModalRt = FindTransformInScene("BattleSettingsModal")?.GetComponent<RectTransform>();
                Assert.IsNotNull(setupModalRt);
                Assert.IsNotNull(battleModalRt);
                Assert.AreEqual(new Vector2(0.5f, 0.5f), setupModalRt.anchorMin, "Settings modal must be center-anchored.");
                Assert.AreEqual(new Vector2(0.5f, 0.5f), setupModalRt.anchorMax, "Settings modal must be center-anchored.");
                Assert.AreEqual(new Vector2(0.5f, 0.5f), battleModalRt.anchorMin, "Battle settings modal must be center-anchored.");

                var safeRt = responsive.GetComponent<RectTransform>();
                // Landscape check
                safeRt.sizeDelta = new Vector2(1920f, 1080f);
                responsive.ApplyResponsiveMetrics(force: true);
                Assert.GreaterOrEqual(setupModalRt.sizeDelta.x, 900f, "Centered Setup settings modal must cover middle on landscape.");
                Assert.GreaterOrEqual(setupModalRt.sizeDelta.y, 500f);
                Assert.GreaterOrEqual(battleModalRt.sizeDelta.x, 850f, "Centered Battle settings modal must cover middle on landscape.");

                // Portrait check
                safeRt.sizeDelta = new Vector2(1080f, 1920f);
                responsive.ApplyResponsiveMetrics(force: true);
                Assert.GreaterOrEqual(setupModalRt.sizeDelta.x, 850f, "Centered Setup settings modal must adapt to portrait width.");
                Assert.GreaterOrEqual(setupModalRt.sizeDelta.y, 900f);

                // Toggle settings open/closed
                setupBridge.SetInspectorExpanded(true);
                Assert.IsTrue(setupBridge.IsSettingsMenuOpen);
                var battleHudBridgeForPopover = FindInScene<AAOHBattleHudFantasyBridge>();
                if (battleHudBridgeForPopover != null)
                {
                    battleHudBridgeForPopover.ToggleArPopover();
                    Assert.IsFalse(setupBridge.IsSettingsMenuOpen, "Opening AR popover must close SetupSettingsModal so they never overlap.");
                    setupBridge.SetInspectorExpanded(true);
                    Assert.IsTrue(setupBridge.IsSettingsMenuOpen);
                    Transform arPopover = FindTransformInScene("ArControlsPopover");
                    Assert.IsTrue(arPopover == null || !arPopover.gameObject.activeSelf, "Opening SetupSettingsModal must close ArControlsPopover.");
                }
                setupBridge.ToggleInspectorExpanded();
                Assert.IsFalse(setupBridge.IsSettingsMenuOpen);

                // Refresh Guild data across multiple guilds & verify BOTH Icon and Name remain populated cleanly
                setupUi.CycleGuild(0);
                setupBridge.RefreshAllFromSetup(selectDefaultSpell: true);

                var quickGuildImg = FindTransformInScene("QuickGuildEmblemSlot")?.Find("GuildIcon")?.GetComponent<Image>();
                var quickGuildName = FindTransformInScene("QuickGuildName")?.GetComponent<TMP_Text>();
                var modalGuildImg = FindTransformInScene("ModalGuildEmblemBox")?.Find("GuildIcon")?.GetComponent<Image>();
                var modalGuildName = FindTransformInScene("GuildNameText")?.GetComponent<TMP_Text>();

                Assert.IsNotNull(quickGuildImg);
                Assert.IsNotNull(quickGuildName);
                Assert.IsNotNull(modalGuildImg);
                Assert.IsNotNull(modalGuildName);

                for (int g = 0; g < 5; g++)
                {
                    setupUi.CycleGuild(g);
                    setupBridge.RefreshAllFromSetup(selectDefaultSpell: false);
                    Assert.IsNotNull(quickGuildImg.sprite, $"Quick Guild icon must bind for guild index {g}.");
                    Assert.IsTrue(quickGuildImg.enabled);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(quickGuildName.text));
                    Assert.IsNotNull(modalGuildImg.sprite, $"Modal Guild icon must bind for guild index {g}.");
                    Assert.IsTrue(modalGuildImg.enabled);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(modalGuildName.text));
                }

                // Battle Leave Confirmation & Resume controls exist cleanly inside centered BattleSettingsModal
                var battleBridge = FindInScene<AAOHBattleHudFantasyBridge>();
                Assert.IsNotNull(battleBridge);
                Assert.IsNotNull(FindTransformInScene("QuickLeaveBattleBtn"));
                Assert.IsNotNull(FindTransformInScene("ResumeBattleButton"));
                Assert.IsNotNull(FindTransformInScene("LeaveBattleButton"));
                Assert.IsNotNull(FindTransformInScene("ConfirmLeaveBtn"));
                Assert.IsNotNull(FindTransformInScene("CancelLeaveBtn"));

                battleBridge.PromptLeaveBattleFromTopBar();
                Assert.IsTrue(battleBridge.IsBattleSettingsOpen);
                Assert.IsTrue(battleBridge.IsLeaveConfirmVisible);
                Assert.IsFalse(battleModalRt.gameObject.activeSelf, "Clicking LEAVE must hide BattleSettingsModal and show only the standalone leave popup.");
                battleBridge.SetBattleSettingsOpen(false, restoreTimeScale: true);
                Assert.IsFalse(battleBridge.IsBattleSettingsOpen);

                // Verify BattleModalScroll Content fits inside Viewport with zero horizontal overflow
                Transform viewportTf = FindTransformInScene("BattleModalScroll")?.Find("Viewport");
                Transform contentTf = viewportTf != null ? viewportTf.Find("Content") : null;
                Assert.IsNotNull(viewportTf);
                Assert.IsNotNull(contentTf);
                battleBridge.SetBattleSettingsOpen(true, restoreTimeScale: false);
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(battleModalRt);
                Assert.LessOrEqual(
                    contentTf.GetComponent<RectTransform>().rect.width,
                    viewportTf.GetComponent<RectTransform>().rect.width + 0.5f,
                    "BattleModalScroll Content must not overflow Viewport horizontally.");
                battleBridge.SetBattleSettingsOpen(false, restoreTimeScale: true);

                // Verify inline Sound Settings sections exist cleanly inside BOTH Setup and Battle Settings modals
                Assert.IsNotNull(setupModalRt.GetComponent<AAOHAudioOptionsSectionUI>(), "SetupSettingsModal must include AAOHAudioOptionsSectionUI.");
                Assert.IsNotNull(battleModalRt.GetComponent<AAOHAudioOptionsSectionUI>(), "BattleSettingsModal must include AAOHAudioOptionsSectionUI.");
                Assert.IsNotNull(FindTransformInScene("SetupAudioSettings"));
                Assert.IsNotNull(FindTransformInScene("BattleAudioSettings"));

                Assert.IsNotNull(FindTransformInScene("PlayerArcaneRune"));
                Assert.IsNotNull(FindTransformInScene("OpponentArcaneRune"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

using System.Collections.Generic;
using System.Reflection;
using AAOH.AR;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase3UITests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _cleanup.Count; i++)
            {
                if (_cleanup[i] != null)
                {
                    Object.DestroyImmediate(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            _cleanup.Add(obj);
            return obj;
        }

        private sealed class FixedRandom : IRandomProvider
        {
            private readonly float _value;
            public FixedRandom(float value) => _value = value;
            public float NextFloat01() => _value;
            public int NextInt(int minInclusive, int maxExclusive) => minInclusive;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        [Test]
        public void CanvasScalerAdapter_AndSafeAreaFitter_ConfigureMobileResponsiveCanvas()
        {
            var canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(MobileCanvasScalerAdapter)));
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            var adapter = canvasGo.GetComponent<MobileCanvasScalerAdapter>();
            adapter.UpdateScaler(force: true);

            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1080f, 1920f), scaler.referenceResolution);

            var safeGo = Track(new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter)));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeFitter = safeGo.GetComponent<SafeAreaFitter>();
            safeFitter.ApplySafeArea(force: true);

            var rt = safeGo.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(rt.anchorMin.x, 0f);
            Assert.GreaterOrEqual(rt.anchorMin.y, 0f);
            Assert.LessOrEqual(rt.anchorMax.x, 1f);
            Assert.LessOrEqual(rt.anchorMax.y, 1f);
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);
        }

        [Test]
        public void SpellButtonUI_EnforcesMin120TouchTarget_RadialCooldown_AndTapVsInspect()
        {
            var btnGo = Track(new GameObject("SpellButton", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(CanvasGroup)));
            var rt = btnGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(60f, 60f); // Intentionally tiny to test enforcement

            var overlayGo = Track(new GameObject("RadialOverlay", typeof(RectTransform), typeof(Image)));
            overlayGo.transform.SetParent(btnGo.transform, false);
            var radialImg = overlayGo.GetComponent<Image>();

            var cdTextGo = Track(new GameObject("CdText", typeof(RectTransform), typeof(TextMeshProUGUI)));
            cdTextGo.transform.SetParent(btnGo.transform, false);
            var cdText = cdTextGo.GetComponent<TextMeshProUGUI>();

            var button = btnGo.AddComponent<SpellButtonUI>();
            SetPrivateField(button, "radialCooldownOverlay", radialImg);
            SetPrivateField(button, "cooldownCounterText", cdText);
            SetPrivateField(button, "buttonCanvasGroup", btnGo.GetComponent<CanvasGroup>());
            button.EnforceMinimumTouchTarget();

            var layout = btnGo.GetComponent<LayoutElement>();
            Assert.GreaterOrEqual(layout.minWidth, 120f);
            Assert.GreaterOrEqual(layout.minHeight, 120f);
            Assert.GreaterOrEqual(rt.sizeDelta.x, 120f);
            Assert.GreaterOrEqual(rt.sizeDelta.y, 120f);

            var tooltipGo = Track(new GameObject("Tooltip", typeof(RectTransform), typeof(CanvasGroup), typeof(SpellTooltipPanel)));
            var tooltipNameGo = Track(new GameObject("TooltipName", typeof(RectTransform), typeof(TextMeshProUGUI)));
            tooltipNameGo.transform.SetParent(tooltipGo.transform, false);
            var tooltip = tooltipGo.GetComponent<SpellTooltipPanel>();
            SetPrivateField(tooltip, "canvasGroup", tooltipGo.GetComponent<CanvasGroup>());
            SetPrivateField(tooltip, "spellNameText", tooltipNameGo.GetComponent<TextMeshProUGUI>());

            var barGo = Track(new GameObject("SpellBar", typeof(RectTransform), typeof(SpellBarController)));
            btnGo.transform.SetParent(barGo.transform, false);
            var bar = barGo.GetComponent<SpellBarController>();
            SetPrivateField(bar, "buttonContainer", barGo.transform);
            SetPrivateField(bar, "tooltipPanel", tooltip);

            // Ensure bar caches the child button if added after Awake
            typeof(SpellBarController).GetMethod("CacheExistingChildSlots", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(bar, null);

            SpellSO asteroid = Track(SpellSO.CreateTransient(
                "VOLCANIC_ASTEROID", "Volcanic Asteroid", GuildType.Magma, CombatElement.Fire,
                energyCost: 31, cooldownTurns: 2, baseDamage: 140));

            SpellSO tapped = null;
            bar.Initialize(new[] { asteroid }, s => { tapped = s; return true; });

            // On cooldown 1/2 -> radial fill = 0.5 and tap blocked
            button.RefreshState(canCast: false, remainingCooldownTurns: 1, currentActorEnergy: 100);
            Assert.AreEqual(Image.Type.Filled, radialImg.type);
            Assert.AreEqual(Image.FillMethod.Radial360, radialImg.fillMethod);
            Assert.That(radialImg.fillAmount, Is.EqualTo(0.5f).Within(0.01f));
            Assert.AreEqual("1", cdText.text);
            Assert.IsFalse(button.SimulateTap());

            // Hold-to-inspect opens tooltip even while on cooldown
            button.SimulateHoldInspect(true);
            Assert.IsTrue(tooltipGo.activeSelf);
            Assert.IsTrue(tooltipNameGo.GetComponent<TextMeshProUGUI>().text.Contains("Volcanic Asteroid"));
            button.SimulateHoldInspect(false);
            Assert.IsFalse(tooltipGo.activeSelf);

            // Ready to cast -> tap fires callback
            button.RefreshState(canCast: true, remainingCooldownTurns: 0, currentActorEnergy: 100);
            Assert.AreEqual(0f, radialImg.fillAmount);
            Assert.IsTrue(button.SimulateTap());
            Assert.AreEqual(asteroid, tapped);
        }

        [Test]
        public void FloatingCombatTextPool_AndBattleHUDController_RespondToPhase2Events()
        {
            // Pool test
            var poolGo = Track(new GameObject("PopupPool", typeof(RectTransform), typeof(FloatingCombatTextPool)));
            var itemPrefabGo = Track(new GameObject("PopupPrefab", typeof(RectTransform), typeof(CanvasGroup), typeof(FloatingCombatTextItem)));
            var itemTmpGo = Track(new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)));
            itemTmpGo.transform.SetParent(itemPrefabGo.transform, false);
            var itemPrefab = itemPrefabGo.GetComponent<FloatingCombatTextItem>();
            SetPrivateField(itemPrefab, "labelText", itemTmpGo.GetComponent<TextMeshProUGUI>());
            itemPrefabGo.SetActive(false);

            var playerAnchor = Track(new GameObject("PlayerAnchor", typeof(RectTransform))).GetComponent<RectTransform>();
            var oppAnchor = Track(new GameObject("OppAnchor", typeof(RectTransform))).GetComponent<RectTransform>();
            playerAnchor.SetParent(poolGo.transform, false);
            oppAnchor.SetParent(poolGo.transform, false);

            var pool = poolGo.GetComponent<FloatingCombatTextPool>();
            SetPrivateField(pool, "itemPrefab", itemPrefab);
            SetPrivateField(pool, "spawnLayer", poolGo.GetComponent<RectTransform>());
            SetPrivateField(pool, "initialPoolSize", 6);
            SetPrivateField(pool, "playerPopupAnchor", playerAnchor);
            SetPrivateField(pool, "opponentPopupAnchor", oppAnchor);
            pool.Prewarm();

            Assert.AreEqual(6, pool.AvailableCount);
            Assert.AreEqual(0, pool.ActiveCount);

            // HUD wiring test
            var hudGo = Track(new GameObject("BattleHUD", typeof(RectTransform), typeof(BattleHUDController)));
            var hud = hudGo.GetComponent<BattleHUDController>();

            var pHpSlider = Track(new GameObject("PHp", typeof(RectTransform), typeof(Slider))).GetComponent<Slider>();
            var pEnSlider = Track(new GameObject("PEn", typeof(RectTransform), typeof(Slider))).GetComponent<Slider>();
            var oHpSlider = Track(new GameObject("OHp", typeof(RectTransform), typeof(Slider))).GetComponent<Slider>();
            var oEnSlider = Track(new GameObject("OEn", typeof(RectTransform), typeof(Slider))).GetComponent<Slider>();
            var turnTxt = Track(new GameObject("TurnTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            var modalGo = Track(new GameObject("ResultModal", typeof(RectTransform), typeof(BattleResultModalUI)));
            var modalTitle = Track(new GameObject("ModalTitle", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            var modal = modalGo.GetComponent<BattleResultModalUI>();
            SetPrivateField(modal, "titleText", modalTitle);

            SetPrivateField(hud, "playerHealthBar", pHpSlider);
            SetPrivateField(hud, "playerEnergyBar", pEnSlider);
            SetPrivateField(hud, "opponentHealthBar", oHpSlider);
            SetPrivateField(hud, "opponentEnergyBar", oEnSlider);
            SetPrivateField(hud, "turnBannerText", turnTxt);
            SetPrivateField(hud, "floatingTextPool", pool);
            SetPrivateField(hud, "resultModal", modal);

            CombatConfigSO config = Track(CombatConfigSO.CreateTransient());
            SpellSO nuke = Track(SpellSO.CreateTransient(
                "NUKE", "Nuke", GuildType.Magma, CombatElement.Fire,
                energyCost: 10, cooldownTurns: 0, baseDamage: 1200));
            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Magma, CombatElement.Null,
                energyCost: 0, cooldownTurns: 0, baseDamage: 40, isFallbackSpell: true));
            GuildSO magma = Track(GuildSO.CreateTransient(
                "MAGMA", GuildType.Magma, "Magma", "Molten", Color.red,
                new[] { CombatElement.Fire }, 0.25f, startingSpells: new[] { nuke }, fallbackSpell: struggle));
            CombatPathSO balanced = Track(CombatPathSO.CreateTransient("BALANCED", CombatPathType.Balanced, "Balanced", Color.green));
            TerrainSO terrain = Track(TerrainSO.CreateTransient("VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins", CombatElement.Fire));

            var manager = new CombatManager();
            hud.BindCombatManager(manager, s => manager.TryExecuteAction(CombatantId.Player, s).Accepted);

            manager.StartMatch(new MatchSetup(config, terrain, null, magma, balanced, magma, balanced,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.50f)));
            Assert.AreEqual(1000f, pHpSlider.maxValue);
            Assert.AreEqual(1000f, pHpSlider.value);
            Assert.IsTrue(turnTxt.text.Contains("YOUR TURN"));

            TurnActionResult res = manager.TryExecuteAction(CombatantId.Player, nuke);
            Assert.IsTrue(res.Accepted);
            Assert.AreEqual(BattleOutcome.PlayerVictory, manager.State.Outcome);
            Assert.GreaterOrEqual(pool.ActiveCount, 1);
            Assert.IsTrue(modalGo.activeSelf);
            Assert.AreEqual("VICTORY", modalTitle.text);
        }

        [Test]
        public void PreBattleSetupUI_CyclesGuildsPathsTerrains_AndEmitsValidMatchSetup()
        {
            CombatConfigSO config = Track(CombatConfigSO.CreateTransient());
            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Magma, CombatElement.Null, 0, 0, 40, isFallbackSpell: true));
            SpellSO fireball = Track(SpellSO.CreateTransient(
                "FIREBALL", "Fireball", GuildType.Magma, CombatElement.Fire, 12, 0, 60));
            SpellSO surf = Track(SpellSO.CreateTransient(
                "SURF", "Surf", GuildType.Aqua, CombatElement.Water, 12, 0, 60));

            GuildSO magma = Track(GuildSO.CreateTransient(
                "MAGMA", GuildType.Magma, "Magma", "Molten", Color.red,
                new[] { CombatElement.Fire }, 0.25f, startingSpells: new[] { fireball }, fallbackSpell: struggle));
            GuildSO aqua = Track(GuildSO.CreateTransient(
                "AQUA", GuildType.Aqua, "Aqua", "Tidal", Color.cyan,
                new[] { CombatElement.Water }, 0.25f, startingSpells: new[] { surf }, fallbackSpell: struggle));

            CombatPathSO agg = Track(CombatPathSO.CreateTransient("AGGRESSIVE", CombatPathType.Aggressive, "Aggressive", Color.red));
            CombatPathSO bal = Track(CombatPathSO.CreateTransient("BALANCED", CombatPathType.Balanced, "Balanced", Color.green));
            CombatPathSO def = Track(CombatPathSO.CreateTransient("DEFENSIVE", CombatPathType.Defensive, "Defensive", Color.blue));
            CombatPathConfigSO pathCfg = Track(CombatPathConfigSO.CreateTransient(new[] { agg, bal, def }, bal));

            TerrainSO volcanic = Track(TerrainSO.CreateTransient("VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins", CombatElement.Fire));
            TerrainSO flooded = Track(TerrainSO.CreateTransient("FLOODED_TEMPLE", TerrainType.FloodedTemple, "Flooded Temple", CombatElement.Water));

            var setupGo = Track(new GameObject("PreBattleSetup", typeof(RectTransform), typeof(PreBattleSetupUI)));
            var setupUi = setupGo.GetComponent<PreBattleSetupUI>();
            var guildText = Track(new GameObject("GuildTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            var terrainText = Track(new GameObject("TerrainTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();

            SetPrivateField(setupUi, "combatConfig", config);
            SetPrivateField(setupUi, "pathConfig", pathCfg);
            SetPrivateField(setupUi, "guilds", new List<GuildSO> { magma, aqua });
            SetPrivateField(setupUi, "terrains", new List<TerrainSO> { volcanic, flooded });
            SetPrivateField(setupUi, "guildNameText", guildText);
            SetPrivateField(setupUi, "terrainNameText", terrainText);

            MatchSetup emitted = null;
            setupUi.OnMatchSetupConfirmed += m => emitted = m;

            setupUi.CycleGuild(1); // Magma -> Aqua
            setupUi.SelectPath(CombatPathType.Aggressive);
            setupUi.CycleTerrain(1); // Volcanic -> Flooded
            setupUi.ConfirmAndStartBattle();

            Assert.IsNotNull(emitted);
            Assert.AreEqual(aqua, emitted.PlayerGuild);
            Assert.AreEqual(agg, emitted.PlayerPath);
            Assert.AreEqual(flooded, emitted.Terrain);
            Assert.AreEqual("Aqua", guildText.text);
            Assert.AreEqual("Flooded Temple", terrainText.text);
        }

        [Test]
        public void Phase3_MasterSpec_ShieldBadge_RealTimeToggle_AndSetupIcons_WorkCleanly()
        {
            CombatConfigSO config = Track(CombatConfigSO.CreateTransient());
            StatusEffectSO cloakStatus = Track(StatusEffectSO.CreateTransient(
                "FIRE_CLOAK", "Fire Cloak", StatusEffectCategory.Shield, false, 3,
                StatusTickTiming.None, StatusStackRule.RefreshDuration, 1));
            var cloakSo = new UnityEditor.SerializedObject(cloakStatus);
            cloakSo.FindProperty("shieldAmount").intValue = 120;
            cloakSo.FindProperty("reactiveThornsDamage").intValue = 35;
            cloakSo.ApplyModifiedPropertiesWithoutUndo();

            SpellSO fireCloak = Track(SpellSO.CreateTransient(
                "FIRE_CLOAK", "Fire Cloak", GuildType.Magma, CombatElement.Fire,
                energyCost: 30, cooldownTurns: 3, baseDamage: 0,
                appliedStatusEffect: cloakStatus, statusTarget: StatusTargetType.Self, statusApplyChance: 1.0f));

            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Gambit, CombatElement.Null,
                energyCost: 0, cooldownTurns: 0, baseDamage: 65, isFallbackSpell: true));

            GuildSO magma = Track(GuildSO.CreateTransient(
                "MAGMA", GuildType.Magma, "Magma", "Molten Core", Color.red,
                new[] { CombatElement.Fire }, 0.15f, startingSpells: new[] { fireCloak }, fallbackSpell: struggle));

            CombatPathSO agg = Track(CombatPathSO.CreateTransient("AGGRESSIVE", CombatPathType.Aggressive, "Aggressive", Color.red));
            CombatPathSO bal = Track(CombatPathSO.CreateTransient("BALANCED", CombatPathType.Balanced, "Balanced", Color.green));
            CombatPathSO def = Track(CombatPathSO.CreateTransient("DEFENSIVE", CombatPathType.Defensive, "Defensive", Color.blue));
            CombatPathConfigSO pathCfg = Track(CombatPathConfigSO.CreateTransient(new[] { agg, bal, def }, bal));

            TerrainSO volcanic = Track(TerrainSO.CreateTransient("VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins", CombatElement.Fire));

            // Setup UI: Real-Time mode toggle + icons
            var setupGo = Track(new GameObject("PreBattleSetupRT", typeof(RectTransform), typeof(PreBattleSetupUI)));
            var setupUi = setupGo.GetComponent<PreBattleSetupUI>();
            var pacingTxt = Track(new GameObject("PacingTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            var guildIconImg = Track(new GameObject("GuildIcon", typeof(RectTransform), typeof(Image))).GetComponent<Image>();
            var terrainThumbImg = Track(new GameObject("TerrainThumb", typeof(RectTransform), typeof(Image))).GetComponent<Image>();

            SetPrivateField(setupUi, "combatConfig", config);
            SetPrivateField(setupUi, "pathConfig", pathCfg);
            SetPrivateField(setupUi, "guilds", new List<GuildSO> { magma });
            SetPrivateField(setupUi, "terrains", new List<TerrainSO> { volcanic });
            SetPrivateField(setupUi, "pacingModeText", pacingTxt);
            SetPrivateField(setupUi, "guildIconImage", guildIconImg);
            SetPrivateField(setupUi, "terrainThumbnailImage", terrainThumbImg);

            setupUi.TogglePacingMode();
            Assert.IsTrue(pacingTxt.text.Contains("Real-Time"));
            MatchSetup rtSetup = setupUi.BuildMatchSetup();
            Assert.AreEqual(CombatPacingMode.RealTime, rtSetup.PacingMode);
            Assert.IsTrue(terrainThumbImg.enabled);

            // Battle HUD: Shield badge + Pacing toggle
            var hudGo = Track(new GameObject("BattleHUDShield", typeof(RectTransform), typeof(BattleHUDController)));
            var hud = hudGo.GetComponent<BattleHUDController>();
            var shieldTxt = Track(new GameObject("PlayerShieldTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            var hudPacingTxt = Track(new GameObject("HudPacingTxt", typeof(RectTransform), typeof(TextMeshProUGUI))).GetComponent<TextMeshProUGUI>();
            SetPrivateField(hud, "playerShieldText", shieldTxt);
            SetPrivateField(hud, "pacingToggleText", hudPacingTxt);

            var mgr = new CombatManager();
            hud.BindCombatManager(mgr, s => mgr.TryExecuteAction(CombatantId.Player, s).Accepted);
            mgr.StartMatch(rtSetup);

            Assert.AreEqual("RT", hudPacingTxt.text);
            Assert.IsFalse(shieldTxt.gameObject.activeSelf);

            Assert.IsTrue(mgr.TryExecuteAction(CombatantId.Player, fireCloak).Accepted);
            Assert.IsTrue(shieldTxt.gameObject.activeSelf);
            Assert.AreEqual("SHD 120", shieldTxt.text);

            hud.TogglePacingMode();
            Assert.AreEqual(CombatPacingMode.TurnBased, mgr.PacingMode);
            Assert.AreEqual("TB", hudPacingTxt.text);
        }

        [Test]
        public void SubCanvases_CooldownEnabledToggle_AndSpellBarPrewarm_OptimizeRuntimeUI()
        {
            // 1. SpellButtonUI uses enabled instead of SetActive for CooldownCounterText & SetText for cost/CD
            var slotGo = Track(new GameObject("OptSlot", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(CanvasGroup)));
            var cdGo = Track(new GameObject("CdTxt", typeof(RectTransform), typeof(TextMeshProUGUI)));
            cdGo.transform.SetParent(slotGo.transform, false);
            var cdTxt = cdGo.GetComponent<TextMeshProUGUI>();

            var costGo = Track(new GameObject("CostTxt", typeof(RectTransform), typeof(TextMeshProUGUI)));
            costGo.transform.SetParent(slotGo.transform, false);
            var costTxt = costGo.GetComponent<TextMeshProUGUI>();

            var btn = slotGo.AddComponent<SpellButtonUI>();
            SetPrivateField(btn, "cooldownCounterText", cdTxt);
            SetPrivateField(btn, "energyCostText", costTxt);

            SpellSO fireball = Track(SpellSO.CreateTransient(
                "FIREBALL", "Fireball", GuildType.Magma, CombatElement.Fire,
                energyCost: 25, cooldownTurns: 2, baseDamage: 125));
            btn.Bind(fireball);
            Assert.IsTrue(cdGo.activeSelf);
            Assert.IsFalse(cdTxt.enabled);
            Assert.AreEqual("25 EN • 2t CD", costTxt.text);

            btn.RefreshState(false, 2, 1f, 20, 3, 4.5f, 100, CombatPacingMode.RealTime);
            Assert.IsTrue(cdGo.activeSelf);
            Assert.IsTrue(cdTxt.enabled);
            Assert.AreEqual("1.0s", cdTxt.text);
            Assert.AreEqual("20 EN • 3t CD", costTxt.text);

            btn.RefreshState(true, 0, 0f, 20, 3, 4.5f, 100, CombatPacingMode.RealTime);
            Assert.IsTrue(cdGo.activeSelf);
            Assert.IsFalse(cdTxt.enabled);

            // 2. SpellBarController pre-warms 8 slots cleanly
            var barGo = Track(new GameObject("PrewarmBar", typeof(RectTransform), typeof(SpellBarController)));
            var bar = barGo.GetComponent<SpellBarController>();
            SetPrivateField(bar, "buttonContainer", barGo.transform);
            SetPrivateField(bar, "spellButtonPrefab", btn);
            typeof(SpellBarController).GetMethod("PrewarmSlots", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(bar, null);
            Assert.AreEqual(8, bar.Slots.Count);
            for (int i = 0; i < bar.Slots.Count; i++)
            {
                Track(bar.Slots[i].gameObject);
                Assert.IsFalse(bar.Slots[i].gameObject.activeSelf);
            }

            // 3. AAOH_Battle scene splits AAOH_Canvas into dedicated nested sub-Canvases
            Scene battleScene = EditorSceneManager.OpenScene("Assets/_AAOH/Scenes/AAOH_Battle.unity", OpenSceneMode.Additive);
            try
            {
                GameObject FindInBattleScene(string goName)
                {
                    GameObject[] roots = battleScene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        Transform[] children = roots[i].GetComponentsInChildren<Transform>(includeInactive: true);
                        for (int j = 0; j < children.Length; j++)
                        {
                            if (children[j].name == goName)
                            {
                                return children[j].gameObject;
                            }
                        }
                    }
                    return null;
                }

                GameObject staticModal = FindInBattleScene("StaticModalCanvas");
                GameObject staticHudBg = FindInBattleScene("StaticHudBackgroundCanvas");
                GameObject dynamicVitals = FindInBattleScene("DynamicVitalsCanvas");
                GameObject moveList = FindInBattleScene("BottomMoveListPanel");
                GameObject floatingText = FindInBattleScene("FloatingCombatTextLayer");

                Assert.IsNotNull(staticModal?.GetComponent<Canvas>());
                Assert.IsNotNull(staticModal?.GetComponent<GraphicRaycaster>());
                Assert.IsNotNull(staticModal.transform.Find("PreBattleSetupPanel"));
                Assert.IsNotNull(staticModal.transform.Find("BattleResultModal"));

                Assert.IsNotNull(staticHudBg?.GetComponent<Canvas>());
                Assert.IsNull(staticHudBg.GetComponent<GraphicRaycaster>());

                Assert.IsNotNull(dynamicVitals?.GetComponent<Canvas>());
                Assert.IsNotNull(dynamicVitals?.GetComponent<GraphicRaycaster>());

                Assert.IsNotNull(moveList?.GetComponent<Canvas>());
                Assert.IsNotNull(moveList?.GetComponent<GraphicRaycaster>());

                Assert.IsNotNull(floatingText?.GetComponent<Canvas>());
                Assert.IsNull(floatingText.GetComponent<GraphicRaycaster>(), "FloatingCombatTextLayer must NOT have a GraphicRaycaster.");
            }
            finally
            {
                EditorSceneManager.CloseScene(battleScene, removeScene: true);
            }
        }

        [Test]
        public void SpriteAtlas_PacksUiIconsAndSprites_WithV2Enabled_AndAll55IconsBindInUI()
        {
            Assert.AreEqual(
                SpritePackerMode.SpriteAtlasV2,
                EditorSettings.spritePackerMode,
                "EditorSettings.spritePackerMode must be enabled (SpriteAtlasV2).");

            const string atlasPath = "Assets/_AAOH/UI/AAOH_UI_Atlas.spriteatlasv2";
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            Assert.IsNotNull(atlas, $"Expected SpriteAtlas asset at '{atlasPath}'.");

            SpriteAtlasImporter importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            Assert.IsNotNull(importer, $"Expected SpriteAtlasImporter at '{atlasPath}'.");
            Assert.IsTrue(importer.includeInBuild, "UI SpriteAtlas must be included in builds.");
            Assert.IsFalse(importer.packingSettings.enableTightPacking, "Tight packing must be disabled for 9-sliced UI_Card borders.");

            Assert.GreaterOrEqual(atlas.spriteCount, 48, "Expected >= 48 packed sprites (30 Spells + 10 Status + 5 Guilds + 3 UI Sprites).");

            // Verify 3 UI sprites in atlas
            string[] uiSpritePaths =
            {
                "Assets/_AAOH/UI/Sprites/UI_Card.png",
                "Assets/_AAOH/UI/Sprites/UI_Circle.png",
                "Assets/_AAOH/UI/Sprites/UI_Rect.png"
            };
            foreach (string uiPath in uiSpritePaths)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(uiPath);
                Assert.IsNotNull(s, $"Missing UI sprite at '{uiPath}'.");
                Assert.IsTrue(atlas.CanBindTo(s), $"Sprite '{uiPath}' failed atlas CanBindTo.");
            }

            // Load all canonical Guilds (5), Terrains (10), Spells (30), StatusEffects (10) => 55 art assets
            var guilds = new List<GuildSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:GuildSO", new[] { "Assets/_AAOH/DataAssets/Guilds" }))
            {
                guilds.Add(AssetDatabase.LoadAssetAtPath<GuildSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            var terrains = new List<TerrainSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:TerrainSO", new[] { "Assets/_AAOH/DataAssets/Terrains" }))
            {
                terrains.Add(AssetDatabase.LoadAssetAtPath<TerrainSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            var spells = new List<SpellSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpellSO", new[] { "Assets/_AAOH/DataAssets/Spells" }))
            {
                spells.Add(AssetDatabase.LoadAssetAtPath<SpellSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            var statuses = new List<StatusEffectSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:StatusEffectSO", new[] { "Assets/_AAOH/DataAssets/StatusEffects" }))
            {
                statuses.Add(AssetDatabase.LoadAssetAtPath<StatusEffectSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            Assert.AreEqual(5, guilds.Count);
            Assert.AreEqual(10, terrains.Count);
            Assert.AreEqual(30, spells.Count);
            Assert.AreEqual(10, statuses.Count);

            // 1. PreBattleSetupUI binds all 5 Guild icons (in atlas) + 10 Terrain banners
            var setupGo = Track(new GameObject("SetupIconCheck", typeof(RectTransform), typeof(PreBattleSetupUI)));
            var setupUi = setupGo.GetComponent<PreBattleSetupUI>();
            var guildImg = Track(new GameObject("GuildImg", typeof(RectTransform), typeof(Image))).GetComponent<Image>();
            var terrainImg = Track(new GameObject("TerrainImg", typeof(RectTransform), typeof(Image))).GetComponent<Image>();
            SetPrivateField(setupUi, "guilds", guilds);
            SetPrivateField(setupUi, "terrains", terrains);
            SetPrivateField(setupUi, "guildIconImage", guildImg);
            SetPrivateField(setupUi, "terrainThumbnailImage", terrainImg);

            for (int i = 0; i < guilds.Count; i++)
            {
                Assert.IsNotNull(guilds[i].Icon, $"Guild '{guilds[i].GuildId}' icon is null.");
                Assert.IsTrue(atlas.CanBindTo(guilds[i].Icon), $"Guild '{guilds[i].GuildId}' icon not packed in atlas.");
                setupUi.CycleGuild(1);
                Assert.IsNotNull(guildImg.sprite);
            }

            for (int i = 0; i < terrains.Count; i++)
            {
                Assert.IsNotNull(terrains[i].Thumbnail, $"Terrain '{terrains[i].TerrainId}' thumbnail is null.");
                setupUi.CycleTerrain(1);
                Assert.IsNotNull(terrainImg.sprite);
            }

            // 2. SpellButtonUI binds all 30 Spell icons (all packed in atlas)
            var slotPrefab = AssetDatabase.LoadAssetAtPath<SpellButtonUI>("Assets/_AAOH/Prefabs/UI/SpellButton_Slot.prefab");
            Assert.IsNotNull(slotPrefab);
            SpellButtonUI slotInstance = Track(Object.Instantiate(slotPrefab));
            var slotIconImg = slotInstance.transform.Find("SpellIcon")?.GetComponent<Image>();
            Assert.IsNotNull(slotIconImg);
            for (int i = 0; i < spells.Count; i++)
            {
                Assert.IsNotNull(spells[i].Icon, $"Spell '{spells[i].SpellId}' icon is null.");
                Assert.IsTrue(atlas.CanBindTo(spells[i].Icon), $"Spell '{spells[i].SpellId}' icon not packed in atlas.");
                slotInstance.Bind(spells[i]);
                Assert.AreEqual(spells[i].Icon, slotIconImg.sprite);
            }

            // 3. StatusBadgeBarUI binds all 10 Status Effect icons (all packed in atlas)
            var badgePrefab = AssetDatabase.LoadAssetAtPath<StatusBadgeItemUI>("Assets/_AAOH/Prefabs/UI/StatusBadge_Item.prefab");
            Assert.IsNotNull(badgePrefab);
            var badgeBarGo = Track(new GameObject("StatusBarCheck", typeof(RectTransform), typeof(StatusBadgeBarUI)));
            var badgeBar = badgeBarGo.GetComponent<StatusBadgeBarUI>();
            SetPrivateField(badgeBar, "badgeContainer", badgeBarGo.transform);
            SetPrivateField(badgeBar, "badgePrefab", badgePrefab);

            var instances = new List<ActiveStatusInstance>(statuses.Count);
            for (int i = 0; i < statuses.Count; i++)
            {
                Assert.IsNotNull(statuses[i].Icon, $"Status '{statuses[i].StatusId}' icon is null.");
                Assert.IsTrue(atlas.CanBindTo(statuses[i].Icon), $"Status '{statuses[i].StatusId}' icon not packed in atlas.");
                instances.Add(new ActiveStatusInstance(statuses[i], CombatantId.Player, durationTurnsOverride: 2));
            }

            badgeBar.Refresh(instances);
            StatusBadgeItemUI[] renderedBadges = badgeBarGo.GetComponentsInChildren<StatusBadgeItemUI>(includeInactive: false);
            Assert.AreEqual(10, renderedBadges.Length);
            for (int i = 0; i < renderedBadges.Length; i++)
            {
                Track(renderedBadges[i].gameObject);
                var badgeIcon = renderedBadges[i].transform.Find("StatusIcon")?.GetComponent<Image>();
                Assert.IsNotNull(badgeIcon?.sprite, "StatusBadgeItemUI icon sprite should be populated.");
            }
        }

        [Test]
        public void Phase3_CleanUX_Pagination_CollapsibleAR_StateCues_AndFades()
        {
            // 1. SpellBarController auto-hides pagination controls when _totalPages <= 1 and reveals them when > 1
            var prevBtnGo = Track(new GameObject("PrevBtn", typeof(RectTransform), typeof(Image), typeof(Button)));
            var nextBtnGo = Track(new GameObject("NextBtn", typeof(RectTransform), typeof(Image), typeof(Button)));
            var pageTxtGo = Track(new GameObject("PageTxt", typeof(RectTransform), typeof(TextMeshProUGUI)));
            var barGo = Track(new GameObject("PaginationBar", typeof(RectTransform), typeof(SpellBarController)));

            var prevBtn = prevBtnGo.GetComponent<Button>();
            var nextBtn = nextBtnGo.GetComponent<Button>();
            var pageTxt = pageTxtGo.GetComponent<TextMeshProUGUI>();
            var bar = barGo.GetComponent<SpellBarController>();

            var slotPrefab = AssetDatabase.LoadAssetAtPath<SpellButtonUI>("Assets/_AAOH/Prefabs/UI/SpellButton_Slot.prefab");
            Assert.IsNotNull(slotPrefab);

            SetPrivateField(bar, "buttonContainer", barGo.transform);
            SetPrivateField(bar, "spellButtonPrefab", slotPrefab);
            SetPrivateField(bar, "previousPageButton", prevBtn);
            SetPrivateField(bar, "nextPageButton", nextBtn);
            SetPrivateField(bar, "pageIndicatorText", pageTxt);
            SetPrivateField(bar, "spellsPerPage", 4);

            SpellSO spell = Track(SpellSO.CreateTransient(
                "IGNITE", "Ignite", GuildType.Magma, CombatElement.Fire,
                energyCost: 30, cooldownTurns: 2, baseDamage: 100));

            bar.Initialize(new[] { spell, spell, spell, spell }, _ => true);
            Assert.IsFalse(prevBtnGo.activeSelf);
            Assert.IsFalse(nextBtnGo.activeSelf);
            Assert.IsFalse(pageTxtGo.activeSelf);

            bar.Initialize(new[] { spell, spell, spell, spell, spell }, _ => true);
            Assert.IsTrue(prevBtnGo.activeSelf);
            Assert.IsTrue(nextBtnGo.activeSelf);
            Assert.IsTrue(pageTxtGo.activeSelf);
            Assert.AreEqual("1/2", pageTxt.text);

            for (int i = 0; i < bar.Slots.Count; i++)
            {
                Track(bar.Slots[i].gameObject);
            }

            // 2. SpellButtonUI elemental accent bar + ON CD vs LOW EN cues
            SpellButtonUI cuedSlot = bar.Slots[0];
            var accentImg = cuedSlot.transform.Find("ElementAccentBar")?.GetComponent<Image>();
            var stateBadgeTxt = cuedSlot.transform.Find("StateBadgeText")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(accentImg, "SpellButton_Slot prefab should include ElementAccentBar.");
            Assert.IsNotNull(stateBadgeTxt, "SpellButton_Slot prefab should include StateBadgeText.");
            Assert.AreEqual(spell.AccentColor, accentImg.color);

            cuedSlot.RefreshState(canCast: false, remainingCooldownTurns: 2, currentActorEnergy: 100);
            Assert.IsTrue(stateBadgeTxt.enabled);
            Assert.AreEqual("ON CD", stateBadgeTxt.text);

            cuedSlot.RefreshState(canCast: false, remainingCooldownTurns: 0, currentActorEnergy: 10);
            Assert.IsTrue(stateBadgeTxt.enabled);
            Assert.AreEqual("LOW EN", stateBadgeTxt.text);

            cuedSlot.RefreshState(canCast: true, remainingCooldownTurns: 0, currentActorEnergy: 100);
            Assert.IsFalse(stateBadgeTxt.enabled);

            // 3. ArenaHudBridge collapses expanded placement controls into corner Unlock Arena pill when Locked
            var bridgeGo = Track(new GameObject("HudBridge", typeof(ArenaHudBridge)));
            var bridge = bridgeGo.GetComponent<ArenaHudBridge>();
            var expandedGroup = Track(new GameObject("ExpandedPlacementControls", typeof(RectTransform)));
            var lockBtnGo = Track(new GameObject("LockBtn", typeof(RectTransform), typeof(Image), typeof(Button)));
            var lockTxtGo = Track(new GameObject("LockTxt", typeof(RectTransform), typeof(TextMeshProUGUI)));

            SetPrivateField(bridge, "expandedControlsGroup", expandedGroup);
            SetPrivateField(bridge, "lockArenaButton", lockBtnGo.GetComponent<Button>());
            SetPrivateField(bridge, "lockArenaButtonText", lockTxtGo.GetComponent<TextMeshProUGUI>());

            var handlePlacement = typeof(ArenaHudBridge).GetMethod("HandlePlacementStateChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handlePlacement);

            handlePlacement.Invoke(bridge, new object[] { ArenaPlacementState.PlacedAdjustable });
            Assert.IsTrue(expandedGroup.activeSelf);
            Assert.AreEqual("Lock Arena", lockTxtGo.GetComponent<TextMeshProUGUI>().text);

            handlePlacement.Invoke(bridge, new object[] { ArenaPlacementState.Locked });
            Assert.IsFalse(expandedGroup.activeSelf);
            Assert.AreEqual("Unlock Arena", lockTxtGo.GetComponent<TextMeshProUGUI>().text);

            // 4. Smooth 0.15s CanvasGroup alpha transitions without coroutines
            var tooltipGo = Track(new GameObject("FadeTooltip", typeof(RectTransform), typeof(CanvasGroup), typeof(SpellTooltipPanel)));
            var tooltipCg = tooltipGo.GetComponent<CanvasGroup>();
            var tooltip = tooltipGo.GetComponent<SpellTooltipPanel>();
            SetPrivateField(tooltip, "canvasGroup", tooltipCg);
            tooltip.Hide();
            tooltip.Show(spell);
            Assert.IsTrue(tooltipGo.activeSelf);
            Assert.AreEqual(0f, tooltipCg.alpha, 0.001f);
            tooltip.StepTransition(0.075f);
            Assert.That(tooltipCg.alpha, Is.EqualTo(0.5f).Within(0.02f));
            tooltip.StepTransition(0.08f);
            Assert.AreEqual(1f, tooltipCg.alpha, 0.001f);

            tooltip.HideAnimated();
            Assert.IsTrue(tooltipGo.activeSelf);
            tooltip.StepTransition(0.16f);
            Assert.IsFalse(tooltipGo.activeSelf);
            Assert.AreEqual(0f, tooltipCg.alpha, 0.001f);

            var modalGo = Track(new GameObject("FadeModal", typeof(RectTransform), typeof(CanvasGroup), typeof(BattleResultModalUI)));
            var modalCg = modalGo.GetComponent<CanvasGroup>();
            var modal = modalGo.GetComponent<BattleResultModalUI>();
            SetPrivateField(modal, "canvasGroup", modalCg);
            modal.Hide();
            modal.Show(new BattleEndedEvent(BattleOutcome.PlayerVictory, CombatantId.Player, 3, 5, "Win", 1000, 0));
            Assert.AreEqual(0f, modalCg.alpha, 0.001f);
            modal.StepTransition(0.16f);
            Assert.AreEqual(1f, modalCg.alpha, 0.001f);

            var setupGo = Track(new GameObject("FadeSetup", typeof(RectTransform), typeof(CanvasGroup), typeof(PreBattleSetupUI)));
            var setupCg = setupGo.GetComponent<CanvasGroup>();
            var setup = setupGo.GetComponent<PreBattleSetupUI>();
            SetPrivateField(setup, "canvasGroup", setupCg);
            setup.Hide();
            setup.Show();
            Assert.AreEqual(0f, setupCg.alpha, 0.001f);
            setup.StepTransition(0.16f);
            Assert.AreEqual(1f, setupCg.alpha, 0.001f);
        }

        [Test]
        public void PlayerImpactFeedbackUI_FlashesVignette_AppliesArSafeRecoil_AndRestoresCleanly()
        {
            var arenaGo = Track(new GameObject("ArenaRoot"));
            arenaGo.transform.position = new Vector3(1.25f, 0.40f, -0.80f);

            var impactGo = Track(new GameObject("PlayerImpactHost", typeof(PlayerImpactFeedbackUI)));
            var impact = impactGo.GetComponent<PlayerImpactFeedbackUI>();
            impact.ConfigureReferences(null, arenaGo.transform);

            var fireSpell = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIREBALL.asset");
            Assert.IsNotNull(fireSpell);

            impact.PlayPlayerImpact(fireSpell, damageAmount: 140, shieldAbsorbed: 0, isCritical: true);
            Assert.IsTrue(impact.IsVignetteActive);
            Assert.Greater(impact.CurrentVignetteAlpha, 0.35f);

            impact.StepFeedback(0.05f);
            Assert.Greater(impact.CurrentRecoilOffsetWorld.sqrMagnitude, 0f);
            Assert.Greater(Vector3.Distance(arenaGo.transform.position, new Vector3(1.25f, 0.40f, -0.80f)), 0.001f);

            impact.StepFeedback(0.50f);
            Assert.IsFalse(impact.IsVignetteActive);
            Assert.AreEqual(0f, impact.CurrentVignetteAlpha, 0.001f);
            Assert.That(Vector3.Distance(arenaGo.transform.position, new Vector3(1.25f, 0.40f, -0.80f)), Is.LessThan(0.0001f));

            // Full shield block also triggers cyan flash & ClearImmediate snaps zero recoil mid-impact
            impact.PlayPlayerImpact(fireSpell, damageAmount: 0, shieldAbsorbed: 90, isCritical: false);
            impact.StepFeedback(0.04f);
            Assert.IsTrue(impact.IsVignetteActive);
            impact.ClearImmediate();
            Assert.IsFalse(impact.IsVignetteActive);
            Assert.AreEqual(0f, impact.CurrentVignetteAlpha, 0.001f);
            Assert.That(Vector3.Distance(arenaGo.transform.position, new Vector3(1.25f, 0.40f, -0.80f)), Is.LessThan(0.0001f));
        }

        [Test]
        public void PreBattleSetupUI_EvaluatesAndFormatsGuildTerrainSynergy()
        {
            GuildSO magma = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
            GuildSO aqua = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset");
            TerrainSO volcanic = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            TerrainSO nexus = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_NullNexus.asset");

            Assert.IsNotNull(magma);
            Assert.IsNotNull(aqua);
            Assert.IsNotNull(volcanic);
            Assert.IsNotNull(nexus);

            Assert.AreEqual(20, PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(magma, volcanic));
            Assert.AreEqual(-15, PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(aqua, volcanic));
            Assert.AreEqual(0, PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(magma, nexus));

            StringAssert.Contains("BOOSTED +20%", PreBattleSetupUI.FormatSynergyRichBadge(magma, volcanic, "YOU"));
            StringAssert.Contains("WEAKENED -15%", PreBattleSetupUI.FormatSynergyRichBadge(aqua, volcanic, "FOE"));
            StringAssert.Contains("NEUTRAL", PreBattleSetupUI.FormatSynergyRichBadge(magma, nexus));
        }
    }
}

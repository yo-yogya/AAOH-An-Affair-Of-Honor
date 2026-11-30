using System.Collections.Generic;
using System.Reflection;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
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
    }
}

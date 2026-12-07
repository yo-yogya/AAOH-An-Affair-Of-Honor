using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHBattleLogAndHpBarTests
    {
        private readonly List<UnityEngine.Object> _cleanup = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                _cleanup.Add(obj);
            }
            return obj;
        }

        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Missing canonical asset at '{path}'.");
            return asset;
        }

        [Test]
        public void BattleLogConfig_DefaultValues_MatchMasterSpec()
        {
            BattleLogConfigSO cfg = Track(BattleLogConfigSO.CreateTransient());

            Assert.AreEqual(BattleLogTextSpeed.Medium, cfg.DefaultTextSpeed);

            cfg.GetSpeedTimings(BattleLogTextSpeed.Slow, out int slowChar, out int slowHold);
            Assert.AreEqual(50, slowChar);
            Assert.AreEqual(1000, slowHold);

            cfg.GetSpeedTimings(BattleLogTextSpeed.Medium, out int medChar, out int medHold);
            Assert.AreEqual(30, medChar);
            Assert.AreEqual(800, medHold);

            cfg.GetSpeedTimings(BattleLogTextSpeed.Fast, out int fastChar, out int fastHold);
            Assert.AreEqual(15, fastChar);
            Assert.AreEqual(500, fastHold);

            cfg.GetSpeedTimings(BattleLogTextSpeed.Instant, out int instChar, out int instHold);
            Assert.AreEqual(0, instChar);
            Assert.AreEqual(300, instHold);

            Assert.AreEqual("Foe ", cfg.FoePrefix);
            Assert.IsTrue(cfg.UppercaseNamesAndMoves);
            Assert.AreEqual(2, cfg.MaxVisibleLines);
            Assert.AreEqual(0.15f, cfg.PreAnimationPauseSeconds, 0.001f);
            Assert.AreEqual(0.20f, cfg.PanelSwapPauseSeconds, 0.001f);
            Assert.AreEqual(20f, cfg.FailsafeTurnTimeoutSeconds, 0.001f);
            Assert.AreEqual(600, cfg.HpDrainBaseMs);
            Assert.AreEqual(2400, cfg.HpDrainScaleMs);
            Assert.AreEqual(1800, cfg.HpDrainMaxMs);
            Assert.AreEqual(0.50f, cfg.HpGreenAboveRatio, 0.001f);
            Assert.AreEqual(0.20f, cfg.HpYellowAboveRatio, 0.001f);
        }

        [Test]
        public void SmoothHpBar_DurationFormula_PixelStepping_AndLiveColors_MatchSpec()
        {
            BattleLogConfigSO cfg = Track(BattleLogConfigSO.CreateTransient());

            // §8.2 Exact Drain Duration Formula: clamp(600 + 2400 * (dmg / max), 600, 1800)
            Assert.AreEqual(0f, cfg.ComputeHpDrainDurationSeconds(0, 1000), 0.0001f);
            Assert.AreEqual(0.72f, cfg.ComputeHpDrainDurationSeconds(50, 1000), 0.001f);   // 5%  -> 720 ms
            Assert.AreEqual(1.20f, cfg.ComputeHpDrainDurationSeconds(250, 1000), 0.001f);  // 25% -> 1200 ms
            Assert.AreEqual(1.80f, cfg.ComputeHpDrainDurationSeconds(500, 1000), 0.001f);  // 50% -> 1800 ms
            Assert.AreEqual(1.80f, cfg.ComputeHpDrainDurationSeconds(900, 1000), 0.001f);  // clamped at 1800 ms

            // §8.3 Pixel quantization helper
            Assert.AreEqual(0f, SmoothHpBar.ComputePixelSteppedRatio(0f, 1000, 100), 0.0001f);
            Assert.AreEqual(1f, SmoothHpBar.ComputePixelSteppedRatio(1000f, 1000, 100), 0.0001f);
            float midQuant = SmoothHpBar.ComputePixelSteppedRatio(503.4f, 1000, 100);
            Assert.AreEqual(0.50f, midQuant, 0.0001f);

            // Live Slider + Fill Image + ValueText linear stepping & Green->Yellow->Red transitions
            var canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            var barGo = Track(new GameObject("HealthSlider", typeof(RectTransform), typeof(Slider), typeof(SmoothHpBar)));
            barGo.transform.SetParent(canvasGo.transform, false);
            var trackRt = barGo.GetComponent<RectTransform>();
            trackRt.sizeDelta = new Vector2(200f, 20f);

            var fillGo = Track(new GameObject("Fill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(barGo.transform, false);
            var fillImg = fillGo.GetComponent<Image>();

            var txtGo = Track(new GameObject("ValueText", typeof(RectTransform), typeof(TextMeshProUGUI)));
            txtGo.transform.SetParent(barGo.transform, false);
            var valueText = txtGo.GetComponent<TMP_Text>();

            var slider = barGo.GetComponent<Slider>();
            slider.fillRect = fillGo.GetComponent<RectTransform>();

            var smooth = barGo.GetComponent<SmoothHpBar>();
            smooth.ConfigureBindings(slider, fillImg, valueText, cfg, applyThresholdColors: true, displayNumbers: true);
            smooth.InitializeImmediate(1000, 1000, cfg);

            Assert.AreEqual(cfg.HpGreenColor, smooth.LastAppliedColor);
            Assert.AreEqual("1000/1000", valueText.text);

            // Animate 1000 -> 150 (850 dmg = 85% -> clamped 1.8s linear)
            bool finished = false;
            bool started = smooth.AnimateTo(150, 1000, () => finished = true);
            Assert.IsTrue(started);
            Assert.IsFalse(finished);

            // At 0.90s (halfway linearly: ~575 HP -> still Green > 50%)
            smooth.Step(0.90f);
            Assert.IsFalse(finished);
            Assert.AreEqual(cfg.HpGreenColor, smooth.LastAppliedColor);

            // Cross 50% threshold (at 1.15s: 1000 - (1.15/1.8)*850 = ~457 HP -> Yellow <= 50% & > 20%)
            smooth.Step(0.25f);
            Assert.AreEqual(cfg.HpYellowColor, smooth.LastAppliedColor);

            // Cross 20% threshold (at 1.75s: 1000 - (1.75/1.8)*850 = ~174 HP -> Red <= 20%)
            smooth.Step(0.60f);
            Assert.AreEqual(cfg.HpRedColor, smooth.LastAppliedColor);

            // Complete drain -> lands cleanly on 150
            smooth.Step(0.20f);
            Assert.IsTrue(finished);
            Assert.AreEqual(150, smooth.DisplayedHp);
            Assert.AreEqual("150/1000", valueText.text);

            // Clamping below 0 -> exact 0; Healing above max -> exact maxHp & Green
            smooth.AnimateTo(-500, 1000);
            smooth.Step(2.0f);
            Assert.AreEqual(0, smooth.DisplayedHp);
            Assert.AreEqual(0f, smooth.LastAppliedNormalizedRatio, 0.0001f);
            Assert.AreEqual(cfg.HpRedColor, smooth.LastAppliedColor);

            smooth.AnimateTo(1400, 1000);
            smooth.Step(2.0f);
            Assert.AreEqual(1000, smooth.DisplayedHp);
            Assert.AreEqual(1f, smooth.LastAppliedNormalizedRatio, 0.0001f);
            Assert.AreEqual(cfg.HpGreenColor, smooth.LastAppliedColor);
        }

        [Test]
        public void BattleLogMessageFormatter_FormatsNamesStatusesStatsWeatherAndFaints()
        {
            BattleLogConfigSO cfg = Track(BattleLogConfigSO.CreateTransient());
            SpellSO fireball = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIREBALL.asset");
            SpellSO surf = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_SURF.asset");
            StatusEffectSO burn = LoadAsset<StatusEffectSO>("Assets/_AAOH/DataAssets/StatusEffects/Status_BURN.asset");
            StatusEffectSO freeze = LoadAsset<StatusEffectSO>("Assets/_AAOH/DataAssets/StatusEffects/Status_FREEZE.asset");

            Assert.AreEqual("Foe BLASTOISE", BattleLogMessageFormatter.FormatCombatantName(cfg, CombatantId.Opponent, "Blastoise"));
            Assert.AreEqual("Foe AQUA", BattleLogMessageFormatter.FormatCombatantName(cfg, CombatantId.Opponent, "Opponent (Aqua)"));
            Assert.AreEqual("MAGMA", BattleLogMessageFormatter.FormatCombatantName(cfg, CombatantId.Player, "Player (Magma)"));

            Assert.AreEqual("MAGMA used FIREBALL!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.MoveUsed,
                ActorId = CombatantId.Player,
                ActorDisplayName = "Player (Magma)",
                RequestedSpell = fireball
            }));

            Assert.AreEqual("Foe BLASTOISE used SURF!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.MoveUsed,
                ActorId = CombatantId.Opponent,
                ActorDisplayName = "Blastoise",
                RequestedSpell = surf
            }));

            Assert.AreEqual("MAGMA's attack missed!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.Miss,
                ActorId = CombatantId.Player,
                ActorDisplayName = "Player (Magma)"
            }));

            Assert.AreEqual("It doesn't affect Foe AQUA...", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.NoEffect,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Opponent (Aqua)"
            }));

            Assert.AreEqual("A critical hit!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry { Kind = CombatLogEventKind.CriticalHit }));
            Assert.AreEqual("It's super effective!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry { Kind = CombatLogEventKind.Effectiveness, TypeEffectiveness = 1.25f }));
            Assert.AreEqual("It's not very effective...", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry { Kind = CombatLogEventKind.Effectiveness, TypeEffectiveness = 0.85f }));
            Assert.AreEqual(string.Empty, BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry { Kind = CombatLogEventKind.Effectiveness, TypeEffectiveness = 1.0f }));

            Assert.AreEqual("Foe AQUA was burned!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatusInflicted,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Opponent (Aqua)",
                StatusEffect = burn
            }));

            Assert.AreEqual("Foe AQUA is already burned!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatusAlreadyActive,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Opponent (Aqua)",
                StatusEffect = burn
            }));

            Assert.AreEqual("Foe AQUA is hurt by its burn!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatusTickDamage,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Opponent (Aqua)",
                StatusEffect = burn
            }));

            Assert.AreEqual("Foe AQUA is frozen solid! It can't move!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.ActionPrevented,
                ActorId = CombatantId.Opponent,
                ActorDisplayName = "Opponent (Aqua)",
                StatusEffect = freeze
            }));

            Assert.AreEqual("Foe AQUA's Defense fell!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatChanged,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Opponent (Aqua)",
                StatName = "Defense",
                StatStageDelta = -1
            }));

            Assert.AreEqual("MAGMA's Defense sharply rose!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatChanged,
                TargetId = CombatantId.Player,
                TargetDisplayName = "Player (Magma)",
                StatName = "Defense",
                StatStageDelta = 2
            }));

            Assert.AreEqual("MAGMA's Defense won't go higher!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.StatChanged,
                TargetId = CombatantId.Player,
                TargetDisplayName = "Player (Magma)",
                StatName = "Defense",
                StatStageDelta = 1,
                StatAtCap = true
            }));

            Assert.AreEqual("Verdant Wilds restores health!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.TerrainHeal,
                TerrainName = "Verdant Wilds"
            }));

            Assert.AreEqual("Foe BLASTOISE fainted!", BattleLogMessageFormatter.FormatEntry(cfg, new CombatLogEntry
            {
                Kind = CombatLogEventKind.Faint,
                TargetId = CombatantId.Opponent,
                TargetDisplayName = "Blastoise"
            }));
        }

        [Test]
        public void BattleLogPanelUI_PaginationTypewriterFastForwardAndWaitCursor_WorkCorrectly()
        {
            BattleLogConfigSO cfg = Track(BattleLogConfigSO.CreateTransient());
            var canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            var panelGo = Track(new GameObject("LogPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(BattleLogPanelUI)));
            panelGo.transform.SetParent(canvasGo.transform, false);

            var msgGo = Track(new GameObject("MsgText", typeof(RectTransform), typeof(TextMeshProUGUI)));
            msgGo.transform.SetParent(panelGo.transform, false);
            msgGo.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 120f);
            var tmp = msgGo.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 28f;

            var cursorGo = Track(new GameObject("CursorText", typeof(RectTransform), typeof(TextMeshProUGUI)));
            cursorGo.transform.SetParent(panelGo.transform, false);
            var cursorTmp = cursorGo.GetComponent<TextMeshProUGUI>();
            cursorTmp.text = "▼";

            var panel = panelGo.GetComponent<BattleLogPanelUI>();
            panel.SetTextSpeed(BattleLogTextSpeed.Medium);

            var fieldType = typeof(BattleLogPanelUI);
            fieldType.GetField("config", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(panel, cfg);
            fieldType.GetField("canvasGroup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(panel, panelGo.GetComponent<CanvasGroup>());
            fieldType.GetField("messageText", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(panel, tmp);
            fieldType.GetField("waitCursorText", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(panel, cursorTmp);

            // Narrow width forces >2 lines -> paginated cleanly without throwing or overflowing
            bool done = false;
            panel.ShowMessage(
                "Foe AQUA used a remarkably long elemental spell across the battlefield arena!",
                waitForInput: true,
                onComplete: () => done = true);

            Assert.GreaterOrEqual(panel.PageCount, 2, "Expected narrow 2-line TMP panel to split long line into >= 2 pages.");
            Assert.IsTrue(panel.IsTyping);

            // Typewriter stepping (Medium = 30 ms/char)
            panel.Step(0.095f);
            Assert.GreaterOrEqual(panel.CurrentVisibleCharacters, 3);
            Assert.IsFalse(done);

            // First confirm during typing finishes typing immediately cleanly without skipping
            panel.HandleConfirmOrTap();
            Assert.IsFalse(panel.IsTyping);
            Assert.IsTrue(panel.IsWaitingForInput);
            Assert.IsFalse(done);

            // Second confirm advances to page 2 -> instant/fast finish remaining pages
            panel.HandleConfirmOrTap();
            while (panel.IsBusy && !done)
            {
                panel.HandleConfirmOrTap();
            }
            Assert.IsTrue(done);
        }

        [Test]
        public void CombatManager_PresentationHooks_ProduceBitForBitIdenticalCombatOutcomesAndMath()
        {
            CombatConfigSO config = LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            SpellDatabaseSO spellDb = LoadAsset<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            TerrainSO terrain = LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            GuildSO magma = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset");
            CombatPathSO agg = LoadAsset<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Aggressive.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Balanced.asset");

            string baselineLog = RunDeterministicMatchAndRecordSummary(
                config, terrain, spellDb, magma, agg, aqua, bal, seed: 424242, attachPresentationHooks: false, out _);

            int hookCalls = 0;
            string hookedLog = RunDeterministicMatchAndRecordSummary(
                config, terrain, spellDb, magma, agg, aqua, bal, seed: 424242, attachPresentationHooks: true, out hookCalls);

            Assert.Greater(hookCalls, 0);
            Assert.AreEqual(baselineLog, hookedLog, "Presentation batch recording & hooks must NEVER alter combat math, RNG, order, or outcomes.");
        }

        private static string RunDeterministicMatchAndRecordSummary(
            CombatConfigSO config,
            TerrainSO terrain,
            SpellDatabaseSO spellDb,
            GuildSO pGuild,
            CombatPathSO pPath,
            GuildSO oGuild,
            CombatPathSO oPath,
            int seed,
            bool attachPresentationHooks,
            out int presentationCalls)
        {
            var sb = new System.Text.StringBuilder(2048);
            var cm = new CombatManager();
            int calls = 0;

            if (attachPresentationHooks)
            {
                cm.OnActionPresentationPending = (batch, cont) =>
                {
                    calls++;
                    cont?.Invoke();
                    return true;
                };
                cm.OnPhaseTransitionPresentationPending = (batch, cont) =>
                {
                    calls++;
                    cont?.Invoke();
                    return true;
                };
            }

            cm.OnSpellCast += e => sb.Append($"CAST:{e.Caster}:{e.ResolvedSpell.SpellId}:miss={e.DidMiss}:crit={e.WasCritical}|");
            cm.OnDamageDealt += e => sb.Append($"DMG:{e.Attacker}->{e.Defender}:{e.DamageAmount}:{e.DefenderHealthAfter}|");
            cm.OnHealApplied += e => sb.Append($"HEAL:{e.Target}:{e.HealAmount}:{e.HealthAfter}|");
            cm.OnBattleEnded += e => sb.Append($"END:{e.Outcome}:R={e.TotalRounds}:T={e.TotalTurns}:P={e.PlayerFinalHealth}:O={e.OpponentFinalHealth}|");

            var setup = new MatchSetup(
                config, terrain, spellDb, pGuild, pPath, oGuild, oPath,
                randomSeed: seed, pacingMode: CombatPacingMode.TurnBased);
            cm.StartMatch(setup);

            var aiP = new AICombatController(new SystemRandomProvider(seed + 11));
            var aiO = new AICombatController(new SystemRandomProvider(seed + 29));
            int safety = 0;
            while (cm.IsMatchActive && safety < 200)
            {
                safety++;
                CombatantId active = cm.State.ActiveCombatantId;
                SpellSO spell = (active == CombatantId.Player ? aiP : aiO).SelectBestSpell(cm.State, active);
                Assert.IsNotNull(spell);
                cm.TryExecuteAction(active, spell);
            }

            presentationCalls = calls;
            return sb.ToString();
        }
    }
}

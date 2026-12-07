using System;
using UnityEngine;

namespace AAOH.Data
{
    public enum BattleLogTextSpeed
    {
        Slow = 0,
        Medium = 1,
        Fast = 2,
        Instant = 3
    }

    [Serializable]
    public struct BattleLogMessageTable
    {
        [Header("7.1 Move Flow")]
        public string moveUsedTemplate;
        public string bluffBecameMoveTemplate;
        public string missTemplate;
        public string noEffectTemplate;
        public string moveFailedTemplate;
        public string criticalHitTemplate;
        public string superEffectiveTemplate;
        public string notVeryEffectiveTemplate;
        public string preventedMoveFrozenTemplate;
        public string preventedMoveGenericTemplate;
        public string shieldAbsorbedTemplate;
        public string shieldGrantedTemplate;
        public string recoilDamageTemplate;
        public string thornsDamageTemplate;
        public string bluffBackfireTemplate;
        public string energyGainedTemplate;

        [Header("7.2 Status Conditions")]
        public string burnInflictedTemplate;
        public string burnAlreadyHasTemplate;
        public string burnTickTemplate;
        public string burnCuredTemplate;

        public string freezeInflictedTemplate;
        public string freezeAlreadyHasTemplate;
        public string freezeBrokenTemplate;

        public string chillInflictedTemplate;
        public string chillAlreadyHasTemplate;

        public string shockInflictedTemplate;
        public string shockAlreadyHasTemplate;
        public string shockFumbleTemplate;

        public string blindInflictedTemplate;
        public string blindAlreadyHasTemplate;

        public string suffocateInflictedTemplate;
        public string suffocateAlreadyHasTemplate;
        public string suffocateTickTemplate;

        public string rootInflictedTemplate;
        public string rootAlreadyHasTemplate;

        public string bluffReadyTemplate;
        public string fireCloakTemplate;
        public string purifyCleanseTemplate;

        public string genericStatusInflictedTemplate;
        public string genericStatusAlreadyHasTemplate;
        public string genericStatusTickTemplate;
        public string genericStatusCuredTemplate;
        public string genericStatusDispelledTemplate;
        public string effectExpiredTemplate;

        [Header("7.3 Stat Changes")]
        public string statRoseTemplate;
        public string statSharplyRoseTemplate;
        public string statFellTemplate;
        public string statHarshlyFellTemplate;
        public string statMaxedTemplate;
        public string statMinnedTemplate;

        [Header("7.4 Terrain / Field Effects")]
        public string terrainStartsTemplate;
        public string terrainHealTemplate;
        public string terrainHazardTemplate;
        public string terrainEndsTemplate;

        [Header("7.5 HP & Fainting")]
        public string healTemplate;
        public string faintTemplate;

        public static BattleLogMessageTable CreateDefault()
        {
            return new BattleLogMessageTable
            {
                moveUsedTemplate = "{A} used {MOVE}!",
                bluffBecameMoveTemplate = "It became {MOVE}!",
                missTemplate = "{A}'s attack missed!",
                noEffectTemplate = "It doesn't affect {T}...",
                moveFailedTemplate = "But it failed!",
                criticalHitTemplate = "A critical hit!",
                superEffectiveTemplate = "It's super effective!",
                notVeryEffectiveTemplate = "It's not very effective...",
                preventedMoveFrozenTemplate = "{A} is frozen solid! It can't move!",
                preventedMoveGenericTemplate = "{A} is incapacitated! It can't move!",
                shieldAbsorbedTemplate = "{T}'s shield absorbed the hit!",
                shieldGrantedTemplate = "{T} raised a protective shield!",
                recoilDamageTemplate = "{A} is damaged by recoil!",
                thornsDamageTemplate = "{A} was hurt by {T}'s Fire Cloak!",
                bluffBackfireTemplate = "Bluff backfired on {A}!",
                energyGainedTemplate = "{T} gained {AMOUNT} Energy!",

                burnInflictedTemplate = "{T} was burned!",
                burnAlreadyHasTemplate = "{T} is already burned!",
                burnTickTemplate = "{T} is hurt by its burn!",
                burnCuredTemplate = "{T} was cured of its burn!",

                freezeInflictedTemplate = "{T} was frozen solid!",
                freezeAlreadyHasTemplate = "{T} is already frozen!",
                freezeBrokenTemplate = "{T} thawed out!",

                chillInflictedTemplate = "{T} was chilled!",
                chillAlreadyHasTemplate = "{T} is already chilled!",

                shockInflictedTemplate = "{T} was shocked!",
                shockAlreadyHasTemplate = "{T} is already shocked!",
                shockFumbleTemplate = "{T} lost focus from shock!",

                blindInflictedTemplate = "{T} was blinded!",
                blindAlreadyHasTemplate = "{T} is already blinded!",

                suffocateInflictedTemplate = "{T} began suffocating!",
                suffocateAlreadyHasTemplate = "{T} is already suffocating!",
                suffocateTickTemplate = "{T} is hurt by suffocation!",

                rootInflictedTemplate = "{T} was rooted in place!",
                rootAlreadyHasTemplate = "{T} is already rooted!",

                bluffReadyTemplate = "{T} prepared a tricky Bluff!",
                fireCloakTemplate = "{T} became cloaked in flames!",
                purifyCleanseTemplate = "{T} was purified!",

                genericStatusInflictedTemplate = "{T} was afflicted with {EFFECT}!",
                genericStatusAlreadyHasTemplate = "{T} is already affected by {EFFECT}!",
                genericStatusTickTemplate = "{T} is hurt by {EFFECT}!",
                genericStatusCuredTemplate = "{T} was cured of its {EFFECT}!",
                genericStatusDispelledTemplate = "{T}'s {EFFECT} was dispelled!",
                effectExpiredTemplate = "{T}'s {EFFECT} wore off!",

                statRoseTemplate = "{T}'s {STAT} rose!",
                statSharplyRoseTemplate = "{T}'s {STAT} sharply rose!",
                statFellTemplate = "{T}'s {STAT} fell!",
                statHarshlyFellTemplate = "{T}'s {STAT} harshly fell!",
                statMaxedTemplate = "{T}'s {STAT} won't go higher!",
                statMinnedTemplate = "{T}'s {STAT} won't go lower!",

                terrainStartsTemplate = "{TERRAIN} surges with power!",
                terrainHealTemplate = "{TERRAIN} restores health!",
                terrainHazardTemplate = "{TERRAIN} batters the arena!",
                terrainEndsTemplate = "The {TERRAIN} effect subsided.",

                healTemplate = "{T} regained health!",
                faintTemplate = "{T} fainted!"
            };
        }
    }

    /// <summary>
    /// Centralized configuration for Pokémon-style sequential Battle Log narration and pixel-stepped HP bars.
    /// Zero magic numbers in presentation or formatting scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleLogConfig", menuName = "AAOH/Data/Battle Log Config", order = 8)]
    public sealed class BattleLogConfigSO : ScriptableObject
    {
        [Header("Text Speed (ms per char / ms auto-hold)")]
        [SerializeField] private BattleLogTextSpeed defaultTextSpeed = BattleLogTextSpeed.Medium;
        [Min(0)] [SerializeField] private int slowMsPerChar = 50;
        [Min(50)] [SerializeField] private int slowAutoHoldMs = 1000;
        [Min(0)] [SerializeField] private int mediumMsPerChar = 30;
        [Min(50)] [SerializeField] private int mediumAutoHoldMs = 800;
        [Min(0)] [SerializeField] private int fastMsPerChar = 15;
        [Min(50)] [SerializeField] private int fastAutoHoldMs = 500;
        [Min(0)] [SerializeField] private int instantMsPerChar = 0;
        [Min(50)] [SerializeField] private int instantAutoHoldMs = 300;

        [Header("Log Panel Rules & Timings")]
        [Min(1)] [SerializeField] private int maxVisibleLines = 2;
        [Min(0)] [SerializeField] private int preAnimationPauseMs = 150;
        [Min(0)] [SerializeField] private int panelSwapPauseMs = 200;
        [Min(0.5f)] [SerializeField] private float waitCursorBlinkHz = 2.2f;
        [Min(2f)] [SerializeField] private float failsafeTurnTimeoutSeconds = 20f;
        [Range(0.01f, 0.1f)] [SerializeField] private float maxFrameDtSeconds = 0.05f;
        [Range(0.01f, 0.25f)] [SerializeField] private float postExitInputGuardSeconds = 0.08f;

        [Header("Enemy & Player Naming (§6)")]
        [SerializeField] private string foePrefix = "Foe ";
        [SerializeField] private bool uppercaseNamesAndMoves = true;
        [SerializeField] private bool simplifyDefaultCombatantLabels = true;
        [SerializeField] private string fallbackFoeName = "Wizard";

        [Header("Effectiveness Thresholds (§7.1)")]
        [Range(1.01f, 2f)] [SerializeField] private float superEffectiveMinMultiplier = 1.05f;
        [Range(0.1f, 0.99f)] [SerializeField] private float notVeryEffectiveMaxMultiplier = 0.95f;

        [Header("Smooth HP Bar Timing & Motion (§8)")]
        [Min(100)] [SerializeField] private int hpDrainBaseMs = 600;
        [Min(0)] [SerializeField] private int hpDrainScaleMs = 2400;
        [Min(100)] [SerializeField] private int hpDrainMaxMs = 1800;
        [Min(16)] [SerializeField] private int fallbackPixelWidthSteps = 96;

        [Header("Smooth HP Bar Colour Thresholds (§8.4)")]
        [Range(0.05f, 0.95f)] [SerializeField] private float hpGreenAboveRatio = 0.50f;
        [Range(0.05f, 0.95f)] [SerializeField] private float hpYellowAboveRatio = 0.20f;
        [SerializeField] private Color hpGreenColor = new Color(0.18f, 0.88f, 0.44f, 1f);
        [SerializeField] private Color hpYellowColor = new Color(0.96f, 0.78f, 0.22f, 1f);
        [SerializeField] private Color hpRedColor = new Color(0.92f, 0.28f, 0.24f, 1f);

        [Header("Message Catalogue (§7)")]
        [SerializeField] private BattleLogMessageTable messages = BattleLogMessageTable.CreateDefault();

        public BattleLogTextSpeed DefaultTextSpeed => defaultTextSpeed;
        public int MaxVisibleLines => Mathf.Max(1, maxVisibleLines);
        public float PreAnimationPauseSeconds => Mathf.Max(0f, preAnimationPauseMs / 1000f);
        public float PanelSwapPauseSeconds => Mathf.Max(0f, panelSwapPauseMs / 1000f);
        public float WaitCursorBlinkHz => Mathf.Max(0.5f, waitCursorBlinkHz);
        public float FailsafeTurnTimeoutSeconds => Mathf.Max(2f, failsafeTurnTimeoutSeconds);
        public float MaxFrameDtSeconds => Mathf.Max(0.01f, maxFrameDtSeconds);
        public float PostExitInputGuardSeconds => Mathf.Max(0.01f, postExitInputGuardSeconds);

        public string FoePrefix => foePrefix ?? "Foe ";
        public bool UppercaseNamesAndMoves => uppercaseNamesAndMoves;
        public bool SimplifyDefaultCombatantLabels => simplifyDefaultCombatantLabels;
        public string FallbackFoeName => string.IsNullOrWhiteSpace(fallbackFoeName) ? "Wizard" : fallbackFoeName;

        public float SuperEffectiveMinMultiplier => superEffectiveMinMultiplier;
        public float NotVeryEffectiveMaxMultiplier => notVeryEffectiveMaxMultiplier;

        public int HpDrainBaseMs => hpDrainBaseMs;
        public int HpDrainScaleMs => hpDrainScaleMs;
        public int HpDrainMaxMs => Mathf.Max(hpDrainBaseMs, hpDrainMaxMs);
        public int FallbackPixelWidthSteps => Mathf.Max(16, fallbackPixelWidthSteps);

        public float HpGreenAboveRatio => hpGreenAboveRatio;
        public float HpYellowAboveRatio => hpYellowAboveRatio;
        public Color HpGreenColor => hpGreenColor;
        public Color HpYellowColor => hpYellowColor;
        public Color HpRedColor => hpRedColor;

        public ref readonly BattleLogMessageTable Messages => ref messages;

        public void GetSpeedTimings(BattleLogTextSpeed speed, out int msPerChar, out int autoHoldMs)
        {
            switch (speed)
            {
                case BattleLogTextSpeed.Slow:
                    msPerChar = slowMsPerChar;
                    autoHoldMs = slowAutoHoldMs;
                    break;
                case BattleLogTextSpeed.Fast:
                    msPerChar = fastMsPerChar;
                    autoHoldMs = fastAutoHoldMs;
                    break;
                case BattleLogTextSpeed.Instant:
                    msPerChar = instantMsPerChar;
                    autoHoldMs = instantAutoHoldMs;
                    break;
                default:
                    msPerChar = mediumMsPerChar;
                    autoHoldMs = mediumAutoHoldMs;
                    break;
            }
        }

        public float ComputeHpDrainDurationSeconds(int deltaHp, int maxHp)
        {
            if (deltaHp <= 0 || maxHp <= 0)
            {
                return 0f;
            }

            float fraction = Mathf.Clamp01((float)Mathf.Abs(deltaHp) / Mathf.Max(1, maxHp));
            int ms = Mathf.Clamp(
                Mathf.RoundToInt(hpDrainBaseMs + (hpDrainScaleMs * fraction)),
                hpDrainBaseMs,
                Mathf.Max(hpDrainBaseMs, hpDrainMaxMs));
            return ms / 1000f;
        }

        public Color ResolveHpColor(float normalizedRatio)
        {
            if (normalizedRatio > hpGreenAboveRatio)
            {
                return hpGreenColor;
            }

            if (normalizedRatio > hpYellowAboveRatio)
            {
                return hpYellowColor;
            }

            return hpRedColor;
        }

        public static BattleLogConfigSO CreateTransient()
        {
            var cfg = CreateInstance<BattleLogConfigSO>();
            cfg.messages = BattleLogMessageTable.CreateDefault();
            return cfg;
        }
    }
}

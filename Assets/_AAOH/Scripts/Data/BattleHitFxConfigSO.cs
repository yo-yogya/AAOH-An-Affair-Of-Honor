using UnityEngine;

namespace AAOH.Data
{
    public enum ReduceFlashingMode
    {
        Auto = 0,
        Off = 1,
        On = 2
    }

    /// <summary>
    /// Centralized ScriptableObject configuration for retro Pokémon-inspired pixel-art battle hit animations (§10).
    /// Zero magic numbers in effect code; every timing, palette, amplitude, limit, and heavy threshold lives here.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleHitFxConfig", menuName = "AAOH/Data/Battle Hit FX Config", order = 6)]
    public sealed class BattleHitFxConfigSO : ScriptableObject
    {
        [Header("Stage Durations (ms) — Spec §4 & §10")]
        [Min(100)] [SerializeField] private int normalStrikeMs = 2000;
        [Min(100)] [SerializeField] private int normalOverlayMs = 2000;
        [Min(100)] [SerializeField] private int lightningStrikeMs = 2000;
        [Min(100)] [SerializeField] private int lightningOverlayMs = 3000;
        [Min(100)] [SerializeField] private int fireStrikeMs = 3000;
        [Min(100)] [SerializeField] private int fireOverlayMs = 3000;
        [Min(100)] [SerializeField] private int waterStrikeMs = 3000;
        [Min(100)] [SerializeField] private int waterOverlayMs = 3000;
        [Min(100)] [SerializeField] private int lightStrikeMs = 3000;
        [Min(100)] [SerializeField] private int lightOverlayMs = 3000;
        [Min(100)] [SerializeField] private int heavyOverlayMs = 4000;

        [Header("Stage 3 Blink — Spec §9")]
        [Min(100)] [SerializeField] private int blinkTotalMs = 2000;
        [Min(16)] [SerializeField] private int blinkOffMs = 60;
        [Min(16)] [SerializeField] private int blinkOnMs = 60;
        [Range(0f, 1f)] [SerializeField] private float heavyBlinkGlitchChance = 0.30f;
        [Range(0f, 1f)] [SerializeField] private float heavyBlinkNegativeChance = 0.10f;
        [Min(1)] [SerializeField] private int heavyBlinkMaxConsecutiveGlitches = 2;
        [Range(1, 3)] [SerializeField] private int heavyBlinkMaxSlices = 3;
        [Min(1)] [SerializeField] private int heavyBlinkSliceMinHeightPx = 2;
        [Min(2)] [SerializeField] private int heavyBlinkSliceMaxHeightPx = 6;
        [Min(1)] [SerializeField] private int heavyBlinkSliceMaxShiftPx = 6;
        [Min(0.5f)] [SerializeField] private float reduceFlashingBlinkHz = 2.0f;
        [Range(0.1f, 0.9f)] [SerializeField] private float reduceFlashingBlinkMinAlpha = 0.30f;

        [Header("Pixel Grid & Loop Limits — Spec §6 & §10")]
        [Min(1)] [SerializeField] private int fxTickHz = 15;
        [Min(16)] [SerializeField] private int maxParticles = 150;
        [Min(10)] [SerializeField] private int maxDtMs = 50;
        [Min(64)] [SerializeField] private int logicalShortAxisPx = 160;
        [SerializeField] private Vector2 defenderVirtualTexels = new Vector2(32f, 48f);
        [Min(0.002f)] [SerializeField] private float worldMetersPerLogicalPixel = 0.028f;

        [Header("Vibration Amplitudes (logical px) — Spec §7 & §10")]
        [Min(0)] [SerializeField] private int normalShakePx = 3;
        [Min(0)] [SerializeField] private int lightningShakePx = 2;
        [Min(0)] [SerializeField] private int fireShakePx = 2;
        [Min(0)] [SerializeField] private int waterShakePx = 1;
        [Min(0)] [SerializeField] private int lightShakePx = 1;
        [Min(0)] [SerializeField] private int heavyShakePx = 5;
        [Min(0)] [SerializeField] private int playerAreaBlinkShakePx = 3;
        [Min(0)] [SerializeField] private int reduceFlashingMaxShakePx = 2;

        [Header("Heavy Hit Detection & Takeover — Spec §8 & §11.3")]
        [Tooltip("Strongest existing DamageClass tier in AAOH (SuperHeavy = 200+ power moves).")]
        [SerializeField] private DamageClass heavyDamageClassThreshold = DamageClass.SuperHeavy;
        [Tooltip("Power threshold matching AAOH's strongest existing move tier (Solar Beam 200, Death Light 210, Volcanic Asteroid 220, Royal Inferno 240).")]
        [Min(1)] [SerializeField] private int heavyPowerMin = 200;
        [Range(0.05f, 1f)] [SerializeField] private float fallbackDamagePctOfMaxHp = 0.30f;
        [Min(330)] [SerializeField] private int treatmentStepMs = 330;
        [Min(1f)] [SerializeField] private float heavyParticleRateMultiplier = 1.5f;
        [Range(0.75f, 0.98f)] [SerializeField] private float heavyHoldEndFraction = 0.90f;

        [Header("Backdrop Bands & Blackout — Spec §6.3 & §8")]
        [SerializeField] private bool backdropBandsEnabled = true;
        [Min(1)] [SerializeField] private int backdropBandPx = 3;
        [Min(0)] [SerializeField] private int backdropFadeMs = 150;
        [SerializeField] private float backdropWaveAmpPx = 2.0f;
        [SerializeField] private float backdropWaveHz = 0.8f;
        [SerializeField] private Color backdropBandColorA = new Color32(0x90, 0x91, 0x94, 0xFF);
        [SerializeField] private Color backdropBandColorB = new Color32(0x80, 0x7A, 0x87, 0xFF);
        [Range(0f, 0.2f)] [SerializeField] private float backdropElementTintMix = 0.18f;
        [SerializeField] private Color fireBackdropTint = new Color32(0xFF, 0x7A, 0x24, 0xFF);
        [SerializeField] private Color waterBackdropTint = new Color32(0x40, 0x90, 0xFF, 0xFF);
        [SerializeField] private Color lightBackdropTint = new Color32(0xFF, 0xFA, 0xE6, 0xFF);
        [Range(0f, 0.30f)] [SerializeField] private float maxBackdropPulseLift = 0.15f;
        [Range(0f, 0.30f)] [SerializeField] private float lightBackdropMaxLift = 0.30f;
        [SerializeField] private Color blackoutBackdropColor = new Color32(0x05, 0x05, 0x05, 0xFF);
        [SerializeField] private Color blackoutScanlineColor = new Color32(0x1F, 0x27, 0x19, 0xFF);
        [Min(2)] [SerializeField] private int blackoutScanlinePeriodRows = 3;
        [SerializeField] private Color blackoutPlatformColor = new Color32(0x0A, 0x07, 0x08, 0xFF);
        [SerializeField] private Color blackoutPlatformRimColor = new Color32(0x2E, 0x0A, 0x0C, 0xFF);

        [Header("Symmetry & Accessibility — Spec §11.6 & §12")]
        [SerializeField] private bool applyToPlayerAsDefender = false;
        [SerializeField] private ReduceFlashingMode reduceFlashing = ReduceFlashingMode.Auto;

        [Header("Element Palettes — Spec §7 & §8")]
        [SerializeField] private Color[] normalPalette =
        {
            new Color32(0xFF, 0xFF, 0xFF, 0xFF),
            new Color32(0xF8, 0xF8, 0xD8, 0xFF),
            new Color32(0xB0, 0xB0, 0xB8, 0xFF),
            new Color32(0x40, 0x40, 0x48, 0xFF)
        };

        [SerializeField] private Color[] lightningPalette =
        {
            new Color32(0xFF, 0xF8, 0xB0, 0xFF),
            new Color32(0xEE, 0xDC, 0x10, 0xFF),
            new Color32(0xD8, 0xA8, 0x28, 0xFF)
        };

        [SerializeField] private Color[] lightningHotspotRamp =
        {
            new Color32(0x30, 0xD4, 0xA4, 0xFF),
            new Color32(0x5B, 0xD5, 0x91, 0xFF),
            new Color32(0x9C, 0xD4, 0x7B, 0xFF),
            new Color32(0xF0, 0xC0, 0x50, 0xFF),
            new Color32(0xE8, 0x60, 0x9C, 0xFF)
        };

        [SerializeField] private Color[] firePalette =
        {
            new Color32(0xD8, 0x3A, 0x14, 0xFF),
            new Color32(0xEE, 0x7D, 0x3C, 0xFF),
            new Color32(0xF7, 0xA0, 0x51, 0xFF),
            new Color32(0xFF, 0xDA, 0x7B, 0xFF),
            new Color32(0xFF, 0xF1, 0xB0, 0xFF)
        };

        [SerializeField] private Color[] waterPalette =
        {
            new Color32(0xFF, 0xFF, 0xFF, 0xFF),
            new Color32(0xE8, 0xF4, 0xFF, 0xFF),
            new Color32(0xA8, 0xD0, 0xF8, 0xFF),
            new Color32(0x48, 0x90, 0xE0, 0xFF),
            new Color32(0x1C, 0x58, 0xC0, 0xFF)
        };

        [SerializeField] private Color[] lightPalette =
        {
            new Color32(0xFF, 0xFF, 0xFF, 0xFF),
            new Color32(0xFF, 0xF8, 0xD8, 0xFF),
            new Color32(0xF8, 0xE0, 0x70, 0xFF),
            new Color32(0xE8, 0xB0, 0x30, 0xFF)
        };

        [SerializeField] private Color[] pseudocolourRamp =
        {
            new Color32(0x0C, 0x0C, 0x20, 0xFF),
            new Color32(0x0F, 0x2B, 0x5F, 0xFF),
            new Color32(0x59, 0x6A, 0xAB, 0xFF),
            new Color32(0x8A, 0x5C, 0xD8, 0xFF),
            new Color32(0x9D, 0xB1, 0xDC, 0xFF),
            new Color32(0xF8, 0xF8, 0xD8, 0xFF)
        };

        [SerializeField] private Color heavyOutlineColor = new Color32(0xF8, 0xF8, 0xD8, 0xFF);

        // Public Accessors
        public int NormalStrikeMs => normalStrikeMs;
        public int NormalOverlayMs => normalOverlayMs;
        public int LightningStrikeMs => lightningStrikeMs;
        public int LightningOverlayMs => lightningOverlayMs;
        public int FireStrikeMs => fireStrikeMs;
        public int FireOverlayMs => fireOverlayMs;
        public int WaterStrikeMs => waterStrikeMs;
        public int WaterOverlayMs => waterOverlayMs;
        public int LightStrikeMs => lightStrikeMs;
        public int LightOverlayMs => lightOverlayMs;
        public int HeavyOverlayMs => heavyOverlayMs;

        public int BlinkTotalMs => blinkTotalMs;
        public int BlinkOffMs => blinkOffMs;
        public int BlinkOnMs => blinkOnMs;
        public float HeavyBlinkGlitchChance => heavyBlinkGlitchChance;
        public float HeavyBlinkNegativeChance => heavyBlinkNegativeChance;
        public int HeavyBlinkMaxConsecutiveGlitches => heavyBlinkMaxConsecutiveGlitches;
        public int HeavyBlinkMaxSlices => heavyBlinkMaxSlices;
        public int HeavyBlinkSliceMinHeightPx => heavyBlinkSliceMinHeightPx;
        public int HeavyBlinkSliceMaxHeightPx => heavyBlinkSliceMaxHeightPx;
        public int HeavyBlinkSliceMaxShiftPx => heavyBlinkSliceMaxShiftPx;
        public float ReduceFlashingBlinkHz => reduceFlashingBlinkHz;
        public float ReduceFlashingBlinkMinAlpha => reduceFlashingBlinkMinAlpha;

        public int FxTickHz => fxTickHz;
        public int MaxParticles => maxParticles;
        public int MaxDtMs => maxDtMs;
        public int LogicalShortAxisPx => logicalShortAxisPx;
        public Vector2 DefenderVirtualTexels => defenderVirtualTexels;
        public float WorldMetersPerLogicalPixel => worldMetersPerLogicalPixel;

        public int NormalShakePx => normalShakePx;
        public int LightningShakePx => lightningShakePx;
        public int FireShakePx => fireShakePx;
        public int WaterShakePx => waterShakePx;
        public int LightShakePx => lightShakePx;
        public int HeavyShakePx => heavyShakePx;
        public int PlayerAreaBlinkShakePx => playerAreaBlinkShakePx;
        public int ReduceFlashingMaxShakePx => reduceFlashingMaxShakePx;

        public DamageClass HeavyDamageClassThreshold => heavyDamageClassThreshold;
        public int HeavyPowerMin => heavyPowerMin;
        public float FallbackDamagePctOfMaxHp => fallbackDamagePctOfMaxHp;
        public int TreatmentStepMs => treatmentStepMs;
        public float HeavyParticleRateMultiplier => heavyParticleRateMultiplier;
        public float HeavyHoldEndFraction => heavyHoldEndFraction;

        public bool BackdropBandsEnabled => backdropBandsEnabled;
        public int BackdropBandPx => backdropBandPx;
        public int BackdropFadeMs => backdropFadeMs;
        public float BackdropWaveAmpPx => backdropWaveAmpPx;
        public float BackdropWaveHz => backdropWaveHz;
        public Color BackdropBandColorA => backdropBandColorA;
        public Color BackdropBandColorB => backdropBandColorB;
        public float BackdropElementTintMix => backdropElementTintMix;
        public Color FireBackdropTint => fireBackdropTint;
        public Color WaterBackdropTint => waterBackdropTint;
        public Color LightBackdropTint => lightBackdropTint;
        public float MaxBackdropPulseLift => maxBackdropPulseLift;
        public float LightBackdropMaxLift => lightBackdropMaxLift;
        public Color BlackoutBackdropColor => blackoutBackdropColor;
        public Color BlackoutScanlineColor => blackoutScanlineColor;
        public int BlackoutScanlinePeriodRows => blackoutScanlinePeriodRows;
        public Color BlackoutPlatformColor => blackoutPlatformColor;
        public Color BlackoutPlatformRimColor => blackoutPlatformRimColor;

        public bool ApplyToPlayerAsDefender => applyToPlayerAsDefender;
        public ReduceFlashingMode ReduceFlashing => reduceFlashing;

        public Color[] NormalPalette => normalPalette;
        public Color[] LightningPalette => lightningPalette;
        public Color[] LightningHotspotRamp => lightningHotspotRamp;
        public Color[] FirePalette => firePalette;
        public Color[] WaterPalette => waterPalette;
        public Color[] LightPalette => lightPalette;
        public Color[] PseudocolourRamp => pseudocolourRamp;
        public Color HeavyOutlineColor => heavyOutlineColor;

        public static BattleHitFxConfigSO CreateTransient()
        {
            return CreateInstance<BattleHitFxConfigSO>();
        }
    }
}

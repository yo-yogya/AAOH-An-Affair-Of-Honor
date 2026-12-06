using AAOH.Core;
using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    public enum HitFxElement
    {
        Normal = 0,
        Lightning = 1,
        Fire = 2,
        Water = 3,
        Light = 4
    }

    public enum HitFxStage
    {
        None = 0,
        Strike = 1,
        Overlay = 2,
        Blink = 3
    }

    public enum HitFxBackdropMode
    {
        Normal = 0,
        Bands = 1,
        Blackout = 2
    }

    public enum DefenderColourMode
    {
        None = 0,
        Negative = 1,
        Pseudocolour = 2,
        White = 3
    }

    public struct HitFxHotspotCircle
    {
        public Vector2 UvCenter;
        public float UvRadiusSq;
        public bool Active;
    }

    public struct HitFxGlitchSlice
    {
        public float YMin;
        public float YMax;
        public int ShiftPx;
        public bool Active;
    }

    /// <summary>
    /// Transient render state for the defender sprite (or attacker lunge offset), reset strictly in Cleanup().
    /// Never mutates underlying Texture/Sprite assets (§6.5).
    /// </summary>
    public sealed class DefenderRenderState
    {
        public int OffsetXPx;
        public int OffsetYPx;
        public int AttackerOffsetXPx;
        public int AttackerOffsetYPx;
        public int BattlefieldShakeXPx;
        public int BattlefieldShakeYPx;
        public bool Visible = true;
        public float FadeAlpha = 1f;
        public Color TintColour = Color.white;
        public float TintAlpha;
        public bool TintAdditive;
        public DefenderColourMode ColourMode = DefenderColourMode.None;
        public bool Outline;
        public float ShimmerAmpPx;
        public float ShimmerPhase;
        public float SquashPx;
        public bool HotspotEnabled;
        public int HotspotStep;
        public readonly HitFxHotspotCircle[] HotspotCircles = new HitFxHotspotCircle[4];
        public bool GlitchNegative;
        public readonly HitFxGlitchSlice[] GlitchSlices = new HitFxGlitchSlice[3];

        public void Reset()
        {
            OffsetXPx = 0;
            OffsetYPx = 0;
            AttackerOffsetXPx = 0;
            AttackerOffsetYPx = 0;
            BattlefieldShakeXPx = 0;
            BattlefieldShakeYPx = 0;
            Visible = true;
            FadeAlpha = 1f;
            TintColour = Color.white;
            TintAlpha = 0f;
            TintAdditive = false;
            ColourMode = DefenderColourMode.None;
            Outline = false;
            ShimmerAmpPx = 0f;
            ShimmerPhase = 0f;
            SquashPx = 0f;
            HotspotEnabled = false;
            HotspotStep = 0;
            GlitchNegative = false;
            for (int i = 0; i < HotspotCircles.Length; i++)
            {
                HotspotCircles[i] = default;
            }
            for (int i = 0; i < GlitchSlices.Length; i++)
            {
                GlitchSlices[i] = default;
            }
        }
    }

    public struct HitFxPlayRequest
    {
        public CombatantId Attacker;
        public CombatantId Defender;
        public HitFxElement Element;
        public bool Heavy;
        public SpellSO SourceSpell;
        public int DamageDealt;
        public int DefenderMaxHealth;
    }

    public readonly struct LogicalRect
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;

        public int CenterX => X + Width / 2;
        public int CenterY => Y + Height / 2;
        public int Right => X + Width;
        public int Top => Y + Height;

        public LogicalRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = Mathf.Max(8, width);
            Height = Mathf.Max(8, height);
        }
    }

    public sealed class HitFxRuntimeContext
    {
        public BattleHitFxConfigSO Config;
        public HitFxPixelCanvas Canvas;
        public HitFxParticlePool Particles;
        public HitFxBackdropRenderer Backdrop;
        public DefenderRenderState DefenderState;

        public CombatantId AttackerSide;
        public CombatantId DefenderSide;
        public HitFxElement Element;
        public bool IsHeavy;
        public bool ReduceFlashing;
        public bool DefenderHasSprite;
        public bool AttackerHasSprite;
        public float StageDurationSeconds;
        public float StageElapsedSeconds;
        public int CurrentTickIndex;
        public bool TickJustAdvanced;

        public Vector2Int AttackerAnchorPx;
        public Vector2Int DefenderAnchorPx;
        public LogicalRect DefenderBoxPx;
        public LogicalRect AttackerBoxPx;

        private uint _rngState = 0x12345678u;

        public void SeedRng(uint seed)
        {
            _rngState = seed == 0u ? 0x6D2B79F5u : seed;
        }

        public float NextFloat()
        {
            uint x = _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return (x & 0x00FFFFFFu) / 16777216f;
        }

        public int NextRangeInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + Mathf.FloorToInt(NextFloat() * (maxExclusive - minInclusive));
        }

        public float NextRangeFloat(float minInclusive, float maxInclusive)
        {
            return minInclusive + NextFloat() * (maxInclusive - minInclusive);
        }

        public float NormalizedTime => StageDurationSeconds > 0.0001f
            ? Mathf.Clamp01(StageElapsedSeconds / StageDurationSeconds)
            : 1f;
    }

    public interface IHitFxStageEffect
    {
        void Start(HitFxRuntimeContext ctx);
        void Update(HitFxRuntimeContext ctx, float dt);
        void Draw(HitFxRuntimeContext ctx);
        void Cleanup(HitFxRuntimeContext ctx);
    }
}

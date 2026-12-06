using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Light attack FX (§7.5):
    /// Stage 1 (3.0 s): Growing white+gold orb + rotating 4-pt sparkle -> straight ease-in beam shoot (3-tick fade) -> flare.
    /// Stage 2 (3.0 s): 3 concentric rings + 8 burst rays, 3 whiteout pulses (2 ticks each, <= 3/s),
    /// 10-12 radiating rays rotating 15 deg per 4 ticks, 6-10 twinkling + stars, +-1 px @ 12 Hz, capped <= +30% lift.
    /// </summary>
    public sealed class LightHitFxEffect : IHitFxStageEffect
    {
        private readonly bool _isStrike;
        private readonly float[] _pulseTriggerFrac = { 0f, 0.267f, 0.533f }; // 0.0 / 0.8 / 1.6 s

        private int _nextPulseIdx;
        private int _whiteoutTicksRemaining;
        private bool _burstSpawned;
        private float _sparkleSpawnAccum;
        private int _beamTicksRemaining;

        public LightHitFxEffect(bool isStrike)
        {
            _isStrike = isStrike;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _nextPulseIdx = 0;
            _whiteoutTicksRemaining = 0;
            _burstSpawned = false;
            _sparkleSpawnAccum = 0f;
            _beamTicksRemaining = 0;
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                if (n >= 0.40f && n < 0.867f)
                {
                    _beamTicksRemaining = 3;
                }
                else if (ctx.TickJustAdvanced && _beamTicksRemaining > 0)
                {
                    _beamTicksRemaining--;
                }
                return;
            }

            // Stage 2: Overlay (3.0 s default)
            if (!_burstSpawned)
            {
                _burstSpawned = true;
                SpawnContactBurst(ctx);
            }

            // Three whiteout pulses (~130 ms / 2 ticks each, max 3/s)
            if (_nextPulseIdx < _pulseTriggerFrac.Length && n >= _pulseTriggerFrac[_nextPulseIdx])
            {
                _nextPulseIdx++;
                if (ctx.DefenderHasSprite && !ctx.IsHeavy)
                {
                    if (!ctx.ReduceFlashing)
                    {
                        _whiteoutTicksRemaining = 2;
                    }
                    else
                    {
                        ctx.DefenderState.TintColour = cfg.LightPalette[1];
                        ctx.DefenderState.TintAlpha = 0.25f;
                        ctx.DefenderState.TintAdditive = false;
                    }
                }
                ctx.Backdrop?.TriggerPulse(0.24f, 0.22f, cfg.LightBackdropMaxLift);
            }

            if (ctx.TickJustAdvanced && _whiteoutTicksRemaining > 0)
            {
                _whiteoutTicksRemaining--;
            }

            if (ctx.DefenderHasSprite && !ctx.IsHeavy)
            {
                if (!ctx.ReduceFlashing)
                {
                    ctx.DefenderState.ColourMode = _whiteoutTicksRemaining > 0
                        ? DefenderColourMode.White
                        : DefenderColourMode.None;
                }
                else if (n >= 0.70f)
                {
                    ctx.DefenderState.TintAlpha = 0f;
                }
            }

            // Twinkling 4-point stars over 0.3-2.8 s (0.10..0.933)
            if (n >= 0.10f && n <= 0.933f)
            {
                _sparkleSpawnAccum += dt;
                float interval = ctx.IsHeavy ? 0.18f : 0.26f;
                if (_sparkleSpawnAccum >= interval)
                {
                    _sparkleSpawnAccum = 0f;
                    LogicalRect box = ctx.DefenderBoxPx;
                    ctx.Particles.Spawn(new HitFxParticle
                    {
                        Shape = HitFxParticleShape.Sparkle,
                        X = box.X + ctx.NextRangeInt(2, box.Width - 1),
                        Y = box.Y + ctx.NextRangeInt(2, box.Height - 1),
                        Lifetime = 0.48f,
                        SizePx = ctx.NextRangeInt(3, 8),
                        ColorA = cfg.LightPalette[0],
                        ColorB = cfg.LightPalette[2],
                        ColorC = cfg.LightPalette[3]
                    }, cfg.MaxParticles);
                }
            }

            // Gentle +-1 px @ 12 Hz vibrate over 0..0.6 s (0..0.20)
            if (!ctx.IsHeavy)
            {
                if (n < 0.20f)
                {
                    int amp = Mathf.Min(cfg.LightShakePx, ctx.ReduceFlashing ? cfg.ReduceFlashingMaxShakePx : cfg.LightShakePx);
                    int shake = Mathf.RoundToInt(Mathf.Sin(ctx.StageElapsedSeconds * 12f * Mathf.PI * 2f) * amp);
                    if (ctx.DefenderHasSprite) ctx.DefenderState.OffsetXPx = shake;
                    else ctx.DefenderState.BattlefieldShakeXPx = shake;
                }
                else
                {
                    ctx.DefenderState.OffsetXPx = 0;
                    ctx.DefenderState.BattlefieldShakeXPx = 0;
                }
            }
        }

        public void Draw(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            Color32 white = cfg.LightPalette[0];
            Color32 warmWhite = cfg.LightPalette[1];
            Color32 gold = cfg.LightPalette[2];
            Color32 deepGold = cfg.LightPalette[3];
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                if (n < 0.40f)
                {
                    float t = n / 0.40f;
                    int r = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, 5f, Mathf.Floor(t * 4f) / 4f)), 1, 5);
                    int ox = ctx.AttackerAnchorPx.x;
                    int oy = ctx.AttackerAnchorPx.y + 4;
                    ctx.Canvas.DrawCircleOutline(ox, oy, r + 2, gold);
                    ctx.Canvas.DrawFilledCircle(ox, oy, r, white);
                    bool diag = ((ctx.CurrentTickIndex / 2) & 1) == 1;
                    ctx.Canvas.DrawSparkle4Pt(ox, oy, r + 4, diag, warmWhite, white);
                    return;
                }

                if (n < 0.867f)
                {
                    float travelU = (n - 0.40f) / 0.467f;
                    float easeIn = travelU * travelU;
                    int sx = ctx.AttackerAnchorPx.x;
                    int sy = ctx.AttackerAnchorPx.y + 4;
                    int cx = Mathf.RoundToInt(Mathf.Lerp(sx, ctx.DefenderAnchorPx.x, easeIn));
                    int cy = Mathf.RoundToInt(Mathf.Lerp(sy, ctx.DefenderAnchorPx.y, easeIn));

                    // Fading 3-tick golden/white beam behind orb
                    ctx.Canvas.DrawLine(sx, sy, cx, cy, gold, 3);
                    ctx.Canvas.DrawLine(sx, sy, cx, cy, white, 1);
                    ctx.Canvas.DrawFilledCircle(cx, cy, 4, white);
                    return;
                }

                // Arrival 30% halo flare
                int fx = ctx.DefenderAnchorPx.x;
                int fy = ctx.DefenderAnchorPx.y;
                if (_beamTicksRemaining > 0)
                {
                    ctx.Canvas.DrawLine(ctx.AttackerAnchorPx.x, ctx.AttackerAnchorPx.y + 4, fx, fy, deepGold, 2);
                }
                ctx.Canvas.DrawCircleOutline(fx, fy, 8, gold);
                ctx.Canvas.DrawFilledCircle(fx, fy, 5, white);
                return;
            }

            // Stage 2: 10-12 rotating thin rays in 15 deg steps every 4 ticks (0..2.6 s -> 0..0.867)
            if (n < 0.867f)
            {
                int rayCount = 11;
                float stepDeg = (ctx.CurrentTickIndex / 4) * 15f;
                int maxRayLen = Mathf.Clamp(Mathf.RoundToInt(ctx.DefenderBoxPx.Height * 0.75f), 16, 40);
                float lenScale = n > 0.72f ? (1f - (n - 0.72f) / 0.147f) : 1f;
                int rayLen = Mathf.Max(4, Mathf.RoundToInt(maxRayLen * lenScale));
                int cx = ctx.DefenderAnchorPx.x;
                int cy = ctx.DefenderAnchorPx.y;

                for (int i = 0; i < rayCount; i++)
                {
                    float rad = (stepDeg + (360f * i) / rayCount) * Mathf.Deg2Rad;
                    int rx = cx + Mathf.RoundToInt(Mathf.Cos(rad) * rayLen);
                    int ry = cy + Mathf.RoundToInt(Mathf.Sin(rad) * rayLen);
                    ctx.Canvas.DrawLine(cx, cy, rx, ry, (i & 1) == 0 ? white : gold, 1);
                }
            }
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.Reset();
        }

        private static void SpawnContactBurst(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int maxR = Mathf.Max(14, Mathf.RoundToInt(ctx.DefenderBoxPx.Width * 0.65f));
            for (int r = 0; r < 3; r++)
            {
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Ring,
                    X = ctx.DefenderAnchorPx.x,
                    Y = ctx.DefenderAnchorPx.y,
                    Lifetime = 0.25f + r * 0.12f,
                    Param = maxR + r * 6,
                    ColorA = cfg.LightPalette[0],
                    ColorB = cfg.LightPalette[1],
                    ColorC = cfg.LightPalette[2]
                }, cfg.MaxParticles);
            }

            int burstCount = Mathf.RoundToInt(8 * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < burstCount; i++)
            {
                float angle = (Mathf.PI * 2f * i) / burstCount;
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Ray,
                    X = ctx.DefenderAnchorPx.x,
                    Y = ctx.DefenderAnchorPx.y,
                    Vx = Mathf.Cos(angle) * 45f,
                    Vy = Mathf.Sin(angle) * 45f,
                    Lifetime = 0.30f,
                    SizePx = 2,
                    TailPx = 16,
                    Param = angle,
                    ColorA = cfg.LightPalette[0],
                    ColorB = cfg.LightPalette[2],
                    ColorC = cfg.LightPalette[3]
                }, cfg.MaxParticles);
            }
        }
    }
}

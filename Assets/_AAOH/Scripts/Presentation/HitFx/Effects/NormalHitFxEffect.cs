using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Normal attack FX (§7.1):
    /// Stage 1 (2.0 s): Attacker wind-up + 3-step lunge + dust (or converging white pixel charge fallback).
    /// Stage 2 (2.0 s): Triple 8-point white burst star (100% / 70% / 45%), debris, white flash, stepped return, +-3 px vibrate.
    /// </summary>
    public sealed class NormalHitFxEffect : IHitFxStageEffect
    {
        private readonly bool _isStrike;
        private readonly float[] _starTriggerFrac = { 0f, 0.25f, 0.50f };
        private readonly float[] _starSizeMult = { 1.0f, 0.70f, 0.45f };

        private int _nextStarIdx;
        private float _activeStarAge;
        private int _activeStarRadiusPx;
        private int _flashTicksRemaining;
        private bool _dustSpawned;
        private float _sparkleTimer;
        private readonly Vector2[] _chargeAngles = new Vector2[8];

        public NormalHitFxEffect(bool isStrike)
        {
            _isStrike = isStrike;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _nextStarIdx = 0;
            _activeStarAge = 99f;
            _activeStarRadiusPx = 0;
            _flashTicksRemaining = 0;
            _dustSpawned = false;
            _sparkleTimer = 0f;

            if (_isStrike)
            {
                for (int i = 0; i < _chargeAngles.Length; i++)
                {
                    float angle = (Mathf.PI * 2f * i) / _chargeAngles.Length;
                    _chargeAngles[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                if (ctx.AttackerHasSprite)
                {
                    int lungeRangePx = Mathf.Max(8, Mathf.RoundToInt(ctx.DefenderBoxPx.Width * 0.45f));
                    int dirToDefX = ctx.DefenderAnchorPx.x >= ctx.AttackerAnchorPx.x ? 1 : -1;
                    int dirToDefY = ctx.DefenderAnchorPx.y >= ctx.AttackerAnchorPx.y ? 1 : -1;

                    if (n < 0.4f)
                    {
                        ctx.DefenderState.AttackerOffsetXPx = -dirToDefX * 4;
                        ctx.DefenderState.AttackerOffsetYPx = 0;
                    }
                    else if (n < 0.8f)
                    {
                        float stepT = (n - 0.4f) / 0.4f;
                        int step = Mathf.Clamp(Mathf.FloorToInt(stepT * 3f) + 1, 1, 3);
                        float frac = step / 3f;
                        ctx.DefenderState.AttackerOffsetXPx = Mathf.RoundToInt(dirToDefX * lungeRangePx * frac);
                        ctx.DefenderState.AttackerOffsetYPx = Mathf.RoundToInt(dirToDefY * (lungeRangePx * 0.35f) * frac);
                    }
                    else
                    {
                        ctx.DefenderState.AttackerOffsetXPx = dirToDefX * lungeRangePx;
                        ctx.DefenderState.AttackerOffsetYPx = Mathf.RoundToInt(dirToDefY * (lungeRangePx * 0.35f));
                        if (!_dustSpawned)
                        {
                            _dustSpawned = true;
                            SpawnDust(ctx, ctx.AttackerAnchorPx);
                        }
                    }
                }
                else
                {
                    // Fallback per §7.1: pixels converge cleanly at attacker cast origin before impact dust
                    if (n >= 0.8f && !_dustSpawned)
                    {
                        _dustSpawned = true;
                        SpawnDust(ctx, ctx.DefenderAnchorPx);
                    }
                }
                return;
            }

            // Stage 2: Overlay (2.0 s default)
            if (ctx.AttackerHasSprite)
            {
                if (n < 0.3f)
                {
                    float backT = 1f - Mathf.Floor((n / 0.3f) * 3f) / 3f;
                    int lungeRangePx = Mathf.Max(8, Mathf.RoundToInt(ctx.DefenderBoxPx.Width * 0.45f));
                    int dirToDefX = ctx.DefenderAnchorPx.x >= ctx.AttackerAnchorPx.x ? 1 : -1;
                    ctx.DefenderState.AttackerOffsetXPx = Mathf.RoundToInt(dirToDefX * lungeRangePx * backT);
                }
                else
                {
                    ctx.DefenderState.AttackerOffsetXPx = 0;
                    ctx.DefenderState.AttackerOffsetYPx = 0;
                }
            }

            if (_nextStarIdx < _starTriggerFrac.Length && n >= _starTriggerFrac[_nextStarIdx])
            {
                float mult = _starSizeMult[_nextStarIdx];
                _nextStarIdx++;

                int baseStarDia = Mathf.Clamp(Mathf.RoundToInt(ctx.DefenderBoxPx.Width * 0.48f), 16, 28);
                _activeStarRadiusPx = Mathf.Max(4, Mathf.RoundToInt((baseStarDia * 0.5f) * mult));
                _activeStarAge = 0f;

                if (!ctx.ReduceFlashing)
                {
                    _flashTicksRemaining = 2;
                }
                else
                {
                    ctx.DefenderState.TintColour = cfg.NormalPalette[0];
                    ctx.DefenderState.TintAlpha = 0.25f;
                    ctx.DefenderState.TintAdditive = false;
                }

                SpawnDebris(ctx);
            }

            if (_activeStarRadiusPx > 0)
            {
                _activeStarAge += dt;
                float starLifeSec = 8f / Mathf.Max(1, cfg.FxTickHz); // 3 grow + 2 hold + 3 shrink
                if (_activeStarAge > starLifeSec)
                {
                    _activeStarRadiusPx = 0;
                }
            }

            if (ctx.TickJustAdvanced && _flashTicksRemaining > 0)
            {
                _flashTicksRemaining--;
            }

            if (!ctx.ReduceFlashing)
            {
                if (_flashTicksRemaining > 0)
                {
                    ctx.DefenderState.TintColour = cfg.NormalPalette[0];
                    ctx.DefenderState.TintAlpha = 0.50f;
                    ctx.DefenderState.TintAdditive = true;
                }
                else
                {
                    ctx.DefenderState.TintAlpha = 0f;
                    ctx.DefenderState.TintAdditive = false;
                }
            }
            else if (n >= 0.65f)
            {
                ctx.DefenderState.TintAlpha = 0f;
            }

            // Vibrate +-3 px horizontal at 20 Hz, linear decay 0..0.75 (0..1.5 s)
            if (n < 0.75f && !ctx.IsHeavy)
            {
                float decay = 1f - (n / 0.75f);
                int amp = cfg.NormalShakePx;
                if (ctx.ReduceFlashing) amp = Mathf.Min(amp, cfg.ReduceFlashingMaxShakePx);
                int shake = Mathf.RoundToInt(Mathf.Sin(ctx.StageElapsedSeconds * 20f * Mathf.PI * 2f) * amp * decay);
                if (ctx.DefenderHasSprite) ctx.DefenderState.OffsetXPx = shake;
                else ctx.DefenderState.BattlefieldShakeXPx = shake;
            }
            else if (!ctx.IsHeavy)
            {
                ctx.DefenderState.OffsetXPx = 0;
                ctx.DefenderState.BattlefieldShakeXPx = 0;
            }

            // Calm tail cream sparkle pixels (1.5-2.0 s)
            if (n >= 0.75f)
            {
                _sparkleTimer += dt;
                if (_sparkleTimer >= 0.14f)
                {
                    _sparkleTimer = 0f;
                    Color32 cream = cfg.NormalPalette[1];
                    ctx.Particles.Spawn(new HitFxParticle
                    {
                        Shape = HitFxParticleShape.Pixel,
                        X = ctx.DefenderAnchorPx.x + ctx.NextRangeInt(-8, 9),
                        Y = ctx.DefenderAnchorPx.y + ctx.NextRangeInt(-8, 9),
                        Vx = 0f,
                        Vy = 10f,
                        Lifetime = 0.25f,
                        SizePx = 2,
                        ColorA = cream,
                        ColorB = cfg.NormalPalette[2],
                        ColorC = cfg.NormalPalette[3]
                    }, cfg.MaxParticles);
                }
            }
        }

        public void Draw(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            Color32 white = cfg.NormalPalette[0];
            Color32 cream = cfg.NormalPalette[1];
            Color32 outline = cfg.NormalPalette[3];

            if (_isStrike)
            {
                if (!ctx.AttackerHasSprite)
                {
                    float n = ctx.NormalizedTime;
                    if (n < 0.8f)
                    {
                        float gatherFrac = n / 0.8f;
                        int radius = Mathf.RoundToInt(Mathf.Lerp(26f, 2f, gatherFrac));
                        for (int i = 0; i < _chargeAngles.Length; i++)
                        {
                            int px = ctx.AttackerAnchorPx.x + Mathf.RoundToInt(_chargeAngles[i].x * radius);
                            int py = ctx.AttackerAnchorPx.y + Mathf.RoundToInt(_chargeAngles[i].y * radius);
                            ctx.Canvas.FillRect(px - 1, py - 1, 2, 2, (i & 1) == 0 ? white : cream);
                        }
                    }
                    else
                    {
                        float travelT = (n - 0.8f) / 0.2f;
                        int cx = Mathf.RoundToInt(Mathf.Lerp(ctx.AttackerAnchorPx.x, ctx.DefenderAnchorPx.x, travelT));
                        int cy = Mathf.RoundToInt(Mathf.Lerp(ctx.AttackerAnchorPx.y, ctx.DefenderAnchorPx.y, travelT));
                        ctx.Canvas.DrawPlusFlare(cx, cy, 4, outline, white);
                    }
                }
                return;
            }

            if (_activeStarRadiusPx > 0)
            {
                float tick = _activeStarAge * Mathf.Max(1, cfg.FxTickHz);
                float scale;
                if (tick < 3f) scale = (tick + 1f) / 3f;
                else if (tick < 5f) scale = 1f;
                else scale = Mathf.Clamp01(1f - (tick - 5f) / 3f);

                int r = Mathf.Max(2, Mathf.RoundToInt(_activeStarRadiusPx * scale));
                ctx.Canvas.Draw8PointStar(ctx.DefenderAnchorPx.x, ctx.DefenderAnchorPx.y, r, white, outline);
            }
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.Reset();
        }

        private static void SpawnDebris(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int count = Mathf.RoundToInt(ctx.NextRangeInt(4, 7) * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < count; i++)
            {
                float angle = ctx.NextRangeFloat(0f, Mathf.PI * 2f);
                float spd = ctx.NextRangeFloat(60f, 100f);
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Pixel,
                    X = ctx.DefenderAnchorPx.x,
                    Y = ctx.DefenderAnchorPx.y,
                    Vx = Mathf.Cos(angle) * spd,
                    Vy = Mathf.Sin(angle) * spd,
                    Lifetime = 0.30f,
                    SizePx = 2,
                    ColorA = cfg.NormalPalette[0],
                    ColorB = cfg.NormalPalette[1],
                    ColorC = cfg.NormalPalette[2]
                }, cfg.MaxParticles);
            }
        }

        private static void SpawnDust(HitFxRuntimeContext ctx, Vector2Int origin)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int count = Mathf.RoundToInt(6 * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < count; i++)
            {
                float vx = ctx.NextRangeFloat(-26f, 26f);
                float vy = ctx.NextRangeFloat(10f, 34f);
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Pixel,
                    X = origin.x + ctx.NextRangeInt(-6, 7),
                    Y = origin.y - 4,
                    Vx = vx,
                    Vy = vy,
                    Lifetime = 0.35f,
                    SizePx = 2,
                    ColorA = cfg.NormalPalette[1],
                    ColorB = cfg.NormalPalette[2],
                    ColorC = cfg.NormalPalette[3]
                }, cfg.MaxParticles);
            }
        }
    }
}

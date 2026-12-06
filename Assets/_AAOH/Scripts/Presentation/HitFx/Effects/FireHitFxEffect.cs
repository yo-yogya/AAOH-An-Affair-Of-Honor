using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Fire attack FX (§7.3 — REF-5):
    /// Stage 1 (3.0 s): Embers spiral ahead of attacker -> arcing fireball with rising flame trail -> edge swell.
    /// Stage 2 (3.0 s): Burst ring + 3-lane horizontal flame streaks left -> right across defender (REF-5),
    /// +-1 px heat row shimmer (0-2.0 s), stepped orange heat tint (~2.5 Hz), +-2 px 15 Hz vibrate (0-0.8 s).
    /// </summary>
    public sealed class FireHitFxEffect : IHitFxStageEffect
    {
        private readonly bool _isStrike;
        private readonly float[] _emberAngles = new float[10];
        private int _lastBallBucket = -1;
        private int _ballJaggedSeed;
        private float _flameSpawnAccum;
        private bool _burstSpawned;

        public FireHitFxEffect(bool isStrike)
        {
            _isStrike = isStrike;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _lastBallBucket = -1;
            _ballJaggedSeed = 0;
            _flameSpawnAccum = 0f;
            _burstSpawned = false;
            for (int i = 0; i < _emberAngles.Length; i++)
            {
                _emberAngles[i] = (Mathf.PI * 2f * i) / _emberAngles.Length;
            }
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                if (ctx.TickJustAdvanced && n >= 0.267f && n < 0.867f)
                {
                    if (_lastBallBucket != ctx.CurrentTickIndex)
                    {
                        _lastBallBucket = ctx.CurrentTickIndex;
                        _ballJaggedSeed = ctx.NextRangeInt(0, 100);
                    }

                    Vector2 ballPos = ComputeFireballPos(ctx, (n - 0.267f) / 0.60f);
                    ctx.Particles.Spawn(new HitFxParticle
                    {
                        Shape = HitFxParticleShape.FlameTeardrop,
                        X = ballPos.x + ctx.NextRangeInt(-2, 3),
                        Y = ballPos.y + ctx.NextRangeInt(-2, 3),
                        Vx = ctx.NextRangeFloat(-6f, 6f),
                        Vy = 22f,
                        Lifetime = 0.40f,
                        SizePx = ctx.NextRangeInt(3, 6),
                        TailPx = 2,
                        ColorA = cfg.FirePalette[3],
                        ColorB = cfg.FirePalette[1],
                        ColorC = cfg.FirePalette[0]
                    }, cfg.MaxParticles);
                }
                return;
            }

            // Stage 2: Overlay (3.0 s default)
            if (!_burstSpawned)
            {
                _burstSpawned = true;
                SpawnBurst(ctx);
            }

            // Spawn horizontal left -> right flame streaks across 3-4 height lanes (REF-5)
            float baseRate = n < 0.5f ? 30f : Mathf.Lerp(30f, 0f, (n - 0.5f) / 0.5f);
            if (ctx.IsHeavy) baseRate *= cfg.HeavyParticleRateMultiplier;

            _flameSpawnAccum += dt * baseRate;
            LogicalRect box = ctx.DefenderBoxPx;
            while (_flameSpawnAccum >= 1f)
            {
                _flameSpawnAccum -= 1f;
                int lane = ctx.NextRangeInt(0, 4);
                float laneFrac = 0.18f + lane * 0.21f;
                int spawnY = box.Y + Mathf.RoundToInt(box.Height * laneFrac) + ctx.NextRangeInt(-2, 3);
                int spawnX = box.X - 6 + ctx.NextRangeInt(-3, 4);

                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.FlameTeardrop,
                    X = spawnX,
                    Y = spawnY,
                    Vx = ctx.NextRangeFloat(120f, 180f),
                    Vy = ctx.NextRangeFloat(-8f, 10f),
                    Lifetime = ctx.NextRangeFloat(0.35f, 0.55f),
                    SizePx = ctx.NextRangeInt(4, 7),
                    TailPx = ctx.NextRangeInt(3, 5),
                    ColorA = cfg.FirePalette[3], // yellow core
                    ColorB = cfg.FirePalette[1], // orange body
                    ColorC = cfg.FirePalette[0]  // dark red border/tail
                }, cfg.MaxParticles);
            }

            // Heat shimmer (+-1 px slow sine row offset for 0..2.0 s)
            if (ctx.DefenderHasSprite && n < 0.667f)
            {
                ctx.DefenderState.ShimmerAmpPx = 1.0f;
                ctx.DefenderState.ShimmerPhase += dt * 10f;
            }
            else
            {
                ctx.DefenderState.ShimmerAmpPx = 0f;
            }

            // Stepped orange heat tint (0 -> 0.25 -> 0 @ ~2.5 Hz)
            if (!ctx.IsHeavy)
            {
                float pulse = Mathf.Sin(ctx.StageElapsedSeconds * 2.5f * Mathf.PI * 2f);
                ctx.DefenderState.TintColour = cfg.FirePalette[1];
                ctx.DefenderState.TintAdditive = false;
                ctx.DefenderState.TintAlpha = (!ctx.ReduceFlashing && pulse > 0f) ? 0.25f : (ctx.ReduceFlashing && n < 0.6f ? 0.25f : 0f);
            }

            // Vibrate +-2 px horizontal @ 15 Hz linear decay over 0..0.8 s
            if (!ctx.IsHeavy)
            {
                if (n < 0.267f)
                {
                    float decay = 1f - (n / 0.267f);
                    int amp = cfg.FireShakePx;
                    if (ctx.ReduceFlashing) amp = Mathf.Min(amp, cfg.ReduceFlashingMaxShakePx);
                    int shake = Mathf.RoundToInt(Mathf.Sin(ctx.StageElapsedSeconds * 15f * Mathf.PI * 2f) * amp * decay);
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
            if (!_isStrike)
            {
                return;
            }

            BattleHitFxConfigSO cfg = ctx.Config;
            Color32 red = cfg.FirePalette[0];
            Color32 orange = cfg.FirePalette[1];
            Color32 yellow = cfg.FirePalette[3];
            Color32 hi = cfg.FirePalette[4];
            float n = ctx.NormalizedTime;

            if (n < 0.267f)
            {
                // Spiral embers gathering in front of attacker
                float t = n / 0.267f;
                float r = Mathf.Lerp(18f, 3f, t);
                Vector2 origin = new Vector2(ctx.AttackerAnchorPx.x, ctx.AttackerAnchorPx.y + 4);
                for (int i = 0; i < _emberAngles.Length; i++)
                {
                    float a = _emberAngles[i] + t * 5.2f;
                    int px = Mathf.RoundToInt(origin.x + Mathf.Cos(a) * r);
                    int py = Mathf.RoundToInt(origin.y + Mathf.Sin(a) * r);
                    ctx.Canvas.FillRect(px, py, 2, 2, (i & 1) == 0 ? yellow : orange);
                }
                return;
            }

            if (n < 0.867f)
            {
                Vector2 pos = ComputeFireballPos(ctx, (n - 0.267f) / 0.60f);
                DrawPixelFireball(ctx.Canvas, Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y), 6, _ballJaggedSeed, red, orange, yellow, hi);
            }
            else
            {
                // Edge swell ~30% (radius 6 -> 8)
                int edgeX = ctx.DefenderBoxPx.X;
                int edgeY = ctx.DefenderAnchorPx.y;
                DrawPixelFireball(ctx.Canvas, edgeX, edgeY, 8, _ballJaggedSeed + 3, red, orange, yellow, hi);
            }
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.ShimmerAmpPx = 0f;
            ctx.DefenderState.Reset();
        }

        private static Vector2 ComputeFireballPos(HitFxRuntimeContext ctx, float travelT)
        {
            travelT = Mathf.Clamp01(travelT);
            Vector2 start = new Vector2(ctx.AttackerAnchorPx.x, ctx.AttackerAnchorPx.y + 4);
            Vector2 end = new Vector2(ctx.DefenderBoxPx.X, ctx.DefenderAnchorPx.y);
            Vector2 pos = Vector2.Lerp(start, end, travelT);
            pos.y += Mathf.Sin(travelT * Mathf.PI) * 16f;
            return pos;
        }

        private static void DrawPixelFireball(
            HitFxPixelCanvas canvas, int cx, int cy, int radius, int seed,
            Color32 red, Color32 orange, Color32 yellow, Color32 hi)
        {
            canvas.DrawFilledCircle(cx, cy, radius, red);
            // Jagged outer flame bumps re-rolled per tick
            for (int i = 0; i < 6; i++)
            {
                float angle = (seed * 0.7f + i * 1.047f);
                int bx = cx + Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                int by = cy + Mathf.RoundToInt(Mathf.Sin(angle) * radius);
                canvas.FillRect(bx - 1, by - 1, 2, 2, (i & 1) == 0 ? orange : red);
            }
            canvas.DrawFilledCircle(cx, cy, Mathf.Max(2, radius - 2), orange);
            canvas.DrawFilledCircle(cx, cy, Mathf.Max(1, radius - 4), yellow);
            canvas.SetPixel(cx, cy, hi);
        }

        private static void SpawnBurst(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int count = Mathf.RoundToInt(14 * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < count; i++)
            {
                float a = (Mathf.PI * 2f * i) / count + ctx.NextRangeFloat(-0.2f, 0.2f);
                float spd = ctx.NextRangeFloat(55f, 110f);
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.FlameTeardrop,
                    X = ctx.DefenderAnchorPx.x,
                    Y = ctx.DefenderAnchorPx.y,
                    Vx = Mathf.Cos(a) * spd,
                    Vy = Mathf.Sin(a) * spd,
                    Lifetime = 0.45f,
                    SizePx = ctx.NextRangeInt(3, 6),
                    TailPx = 3,
                    ColorA = cfg.FirePalette[3],
                    ColorB = cfg.FirePalette[1],
                    ColorC = cfg.FirePalette[0]
                }, cfg.MaxParticles);
            }

            ctx.Particles.Spawn(new HitFxParticle
            {
                Shape = HitFxParticleShape.Ring,
                X = ctx.DefenderAnchorPx.x,
                Y = ctx.DefenderAnchorPx.y,
                Lifetime = 0.35f,
                Param = Mathf.Max(14f, ctx.DefenderBoxPx.Width * 0.55f),
                ColorA = cfg.FirePalette[3],
                ColorB = cfg.FirePalette[2],
                ColorC = cfg.FirePalette[0]
            }, cfg.MaxParticles);
        }
    }
}

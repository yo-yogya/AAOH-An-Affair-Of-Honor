using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Water attack FX (§7.4 — REF-6 adapted):
    /// Stage 1 (3.0 s): Gather orbiting diamond droplets -> 12-droplet sine stream -> edge bunch-up.
    /// Stage 2 (3.0 s): 12-droplet gravity splash + 2-row crown, 3 diamond-scatter + rectangular shard
    /// waves drifting down-left (REF-6), vertical 1 px drips, stepped 0.25 wet blue tint, -2 px squash waves, +-1 px Y shake.
    /// </summary>
    public sealed class WaterHitFxEffect : IHitFxStageEffect
    {
        private readonly bool _isStrike;
        private readonly float[] _waveTriggerFrac = { 0f, 0.30f, 0.60f }; // 0.0 / 0.9 / 1.8 s

        private int _nextWaveIdx;
        private float _squashRemaining;
        private float _dripTimer;
        private bool _splashSpawned;

        public WaterHitFxEffect(bool isStrike)
        {
            _isStrike = isStrike;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _nextWaveIdx = 0;
            _squashRemaining = 0f;
            _dripTimer = 0f;
            _splashSpawned = false;
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                return;
            }

            // Stage 2: Overlay (3.0 s default)
            if (!_splashSpawned)
            {
                _splashSpawned = true;
                SpawnSplash(ctx);
            }

            if (_nextWaveIdx < _waveTriggerFrac.Length && n >= _waveTriggerFrac[_nextWaveIdx])
            {
                _nextWaveIdx++;
                SpawnDiamondWave(ctx);
                _squashRemaining = 0.15f;
            }

            if (_squashRemaining > 0f && ctx.DefenderHasSprite)
            {
                _squashRemaining -= dt;
                ctx.DefenderState.SquashPx = _squashRemaining > 0f ? 2f : 0f;
            }
            else
            {
                ctx.DefenderState.SquashPx = 0f;
            }

            // 3-5 one-pixel vertical silhouette drips over 0..2.5 s (0..0.833)
            if (n < 0.833f)
            {
                _dripTimer += dt;
                float interval = ctx.IsHeavy ? 0.18f : 0.26f;
                if (_dripTimer >= interval)
                {
                    _dripTimer = 0f;
                    LogicalRect box = ctx.DefenderBoxPx;
                    ctx.Particles.Spawn(new HitFxParticle
                    {
                        Shape = HitFxParticleShape.Pixel,
                        X = box.X + ctx.NextRangeInt(2, Mathf.Max(4, box.Width - 2)),
                        Y = box.Top - ctx.NextRangeInt(2, Mathf.Max(4, box.Height / 3)),
                        Vx = 0f,
                        Vy = -ctx.NextRangeFloat(30f, 50f),
                        Lifetime = 0.55f,
                        SizePx = 1,
                        ColorA = cfg.WaterPalette[2],
                        ColorB = cfg.WaterPalette[3],
                        ColorC = cfg.WaterPalette[4]
                    }, cfg.MaxParticles);
                }
            }

            // Wet tint alpha 0.25 -> 0 over final 0.5 s (n >= 0.667)
            if (!ctx.IsHeavy && ctx.DefenderHasSprite)
            {
                ctx.DefenderState.TintColour = cfg.WaterPalette[3];
                ctx.DefenderState.TintAdditive = false;
                ctx.DefenderState.TintAlpha = n < 0.72f ? 0.25f : 0f;
            }

            // Vertical vibrate +-1 px @ 10 Hz for 0..1.0 s (0..0.333)
            if (!ctx.IsHeavy)
            {
                if (n < 0.333f)
                {
                    int amp = Mathf.Min(cfg.WaterShakePx, ctx.ReduceFlashing ? cfg.ReduceFlashingMaxShakePx : cfg.WaterShakePx);
                    int shakeY = Mathf.RoundToInt(Mathf.Sin(ctx.StageElapsedSeconds * 10f * Mathf.PI * 2f) * amp);
                    if (ctx.DefenderHasSprite) ctx.DefenderState.OffsetYPx = shakeY;
                    else ctx.DefenderState.BattlefieldShakeYPx = shakeY;
                }
                else
                {
                    ctx.DefenderState.OffsetYPx = 0;
                    ctx.DefenderState.BattlefieldShakeYPx = 0;
                }
            }
        }

        public void Draw(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            Color32 iceWhite = cfg.WaterPalette[1];
            Color32 lightBlue = cfg.WaterPalette[2];
            Color32 midBlue = cfg.WaterPalette[3];
            Color32 deepBlue = cfg.WaterPalette[4];

            if (_isStrike)
            {
                float n = ctx.NormalizedTime;
                if (n < 0.267f)
                {
                    // 9 orbiting diamond droplets gathering ahead of attacker
                    float t = n / 0.267f;
                    int r = Mathf.RoundToInt(Mathf.Lerp(14f, 8f, t));
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (Mathf.PI * 2f * i) / 9f + t * 5f;
                        int px = ctx.AttackerAnchorPx.x + Mathf.RoundToInt(Mathf.Cos(a) * r);
                        int py = ctx.AttackerAnchorPx.y + 4 + Mathf.RoundToInt(Mathf.Sin(a) * r);
                        ctx.Canvas.DrawDiamond(px, py, 2, midBlue, lightBlue, iceWhite);
                    }
                    return;
                }

                if (n < 0.867f)
                {
                    // 12-droplet sine stream flowing attacker -> defender
                    float headT = (n - 0.267f) / 0.60f;
                    int tickSteps = 12;
                    float tickLag = 1f / Mathf.Max(1, cfg.FxTickHz * 1.8f);
                    for (int i = 0; i < tickSteps; i++)
                    {
                        float dtBack = i * tickLag;
                        float prog = Mathf.Clamp01(headT - dtBack);
                        if (prog <= 0f) continue;

                        Vector2 basePos = Vector2.Lerp(
                            new Vector2(ctx.AttackerAnchorPx.x, ctx.AttackerAnchorPx.y + 4),
                            new Vector2(ctx.DefenderBoxPx.X, ctx.DefenderAnchorPx.y),
                            prog);
                        float perpSine = Mathf.Sin(prog * Mathf.PI * 4f + i * 0.4f) * 6f;
                        int cx = Mathf.RoundToInt(basePos.x);
                        int cy = Mathf.RoundToInt(basePos.y + perpSine);
                        int half = i < 3 ? 2 : 1;
                        ctx.Canvas.DrawDiamond(cx, cy, half, deepBlue, lightBlue, iceWhite);
                    }
                    return;
                }

                // Bunch up cleanly at defender's edge (2.6-3.0 s)
                int edgeX = ctx.DefenderBoxPx.X + 2;
                int edgeY = ctx.DefenderAnchorPx.y;
                for (int i = 0; i < 6; i++)
                {
                    int ox = (i - 3) * 2;
                    int oy = ((i & 1) == 0 ? 3 : -3);
                    ctx.Canvas.DrawDiamond(edgeX + ox, edgeY + oy, 2, deepBlue, lightBlue, iceWhite);
                }
                return;
            }

            // Stage 2 splash crown at contact base for first 5 ticks
            if (ctx.CurrentTickIndex < 5)
            {
                int crownW = Mathf.Max(12, ctx.DefenderBoxPx.Width / 2);
                int cx = ctx.DefenderAnchorPx.x;
                int cy = ctx.DefenderBoxPx.Y + 2;
                ctx.Canvas.FillRect(cx - crownW / 2, cy, crownW, 1, deepBlue);
                ctx.Canvas.FillRect(cx - crownW / 2 + 2, cy + 1, Mathf.Max(2, crownW - 4), 1, lightBlue);
            }
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.SquashPx = 0f;
            ctx.DefenderState.Reset();
        }

        private static void SpawnSplash(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int count = Mathf.RoundToInt(12 * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.Lerp(0.15f, Mathf.PI - 0.15f, (float)i / Mathf.Max(1, count - 1));
                float spd = ctx.NextRangeFloat(55f, 95f);
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Diamond,
                    X = ctx.DefenderAnchorPx.x,
                    Y = ctx.DefenderAnchorPx.y,
                    Vx = Mathf.Cos(angle) * spd,
                    Vy = Mathf.Sin(angle) * spd,
                    Gravity = -160f,
                    Lifetime = 0.65f,
                    SizePx = ctx.NextRangeInt(3, 6),
                    ColorA = cfg.WaterPalette[1],
                    ColorB = cfg.WaterPalette[2],
                    ColorC = cfg.WaterPalette[3]
                }, cfg.MaxParticles);
            }
        }

        private static void SpawnDiamondWave(HitFxRuntimeContext ctx)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            LogicalRect box = ctx.DefenderBoxPx;
            int count = Mathf.RoundToInt(ctx.NextRangeInt(8, 13) * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));

            for (int i = 0; i < count; i++)
            {
                // REF-6 adapted: white / light blue diamonds drifting diagonally down-left
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Diamond,
                    X = box.X + ctx.NextRangeInt(2, box.Width + 6),
                    Y = box.Y + ctx.NextRangeInt(4, box.Height + 4),
                    Vx = -ctx.NextRangeFloat(32f, 56f),
                    Vy = -ctx.NextRangeFloat(28f, 54f),
                    Lifetime = ctx.NextRangeFloat(0.70f, 1.00f),
                    SizePx = ctx.NextRangeInt(3, 10),
                    ColorA = cfg.WaterPalette[1], // ice-white core
                    ColorB = cfg.WaterPalette[2], // light-blue fill
                    ColorC = cfg.WaterPalette[3]  // mid-blue edge
                }, cfg.MaxParticles);
            }

            // Mix in 2-3 small vertical rectangular shards (REF-6)
            int shardCount = ctx.NextRangeInt(2, 4);
            for (int s = 0; s < shardCount; s++)
            {
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.RectShard,
                    X = box.X + ctx.NextRangeInt(0, box.Width),
                    Y = box.Y + ctx.NextRangeInt(2, box.Height),
                    Vx = -ctx.NextRangeFloat(25f, 45f),
                    Vy = -ctx.NextRangeFloat(35f, 60f),
                    Lifetime = 0.80f,
                    SizePx = ctx.NextRangeInt(3, 6),
                    ColorA = cfg.WaterPalette[1],
                    ColorB = cfg.WaterPalette[2],
                    ColorC = cfg.WaterPalette[4]
                }, cfg.MaxParticles);
            }
        }
    }
}

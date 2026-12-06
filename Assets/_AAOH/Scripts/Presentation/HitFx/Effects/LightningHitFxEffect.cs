using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Lightning attack FX (§7.2 — REF-1, REF-3, REF-4):
    /// Stage 1 (2.0 s): Charge sparks + 20% dip -> 3 top-down stepped 3 px bolts -> landing flare.
    /// Stage 2 (3.0 s): Contact + flare, 2-3 crackling zig-zag arcs (rerolled every 3 ticks, REF-1/3),
    /// 3 rainbow hotspot flashes cycling at 12 Hz (REF-4), +-2 px 20 Hz shake, +15% band pulse.
    /// </summary>
    public sealed class LightningHitFxEffect : IHitFxStageEffect
    {
        private readonly bool _isStrike;
        private readonly Vector2Int[] _boltPoints = new Vector2Int[8];
        private readonly Vector2Int[][] _arcs = { new Vector2Int[8], new Vector2Int[8], new Vector2Int[8] };
        private readonly int[] _arcCounts = new int[3];
        private readonly float[] _hotspotTriggerFrac = { 0.133f, 0.433f, 0.733f }; // ~0.4 / 1.3 / 2.2 s

        private int _boltCount;
        private int _activeStrikeBolt = -1;
        private bool _dippedBackdrop;
        private bool _landingSpawned;
        private float _chargeTimer;
        private int _lastArcRollBucket = -1;
        private int _nextHotspotIdx;
        private float _hotspotActiveRemaining;
        private float _hotspotCycleAccum;
        private bool _tailSparksSpawned;

        public LightningHitFxEffect(bool isStrike)
        {
            _isStrike = isStrike;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _activeStrikeBolt = -1;
            _boltCount = 0;
            _dippedBackdrop = false;
            _landingSpawned = false;
            _chargeTimer = 0f;
            _lastArcRollBucket = -1;
            _nextHotspotIdx = 0;
            _hotspotActiveRemaining = 0f;
            _hotspotCycleAccum = 0f;
            _tailSparksSpawned = false;
            ctx.DefenderState.HotspotEnabled = false;
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float n = ctx.NormalizedTime;

            if (_isStrike)
            {
                if (n < 0.4f)
                {
                    if (!_dippedBackdrop)
                    {
                        _dippedBackdrop = true;
                        ctx.Backdrop?.TriggerPulse(-0.20f, 0.18f, cfg.LightBackdropMaxLift);
                    }

                    _chargeTimer += dt;
                    if (_chargeTimer >= 0.08f)
                    {
                        _chargeTimer = 0f;
                        int count = ctx.IsHeavy ? 2 : 1;
                        for (int i = 0; i < count; i++)
                        {
                            ctx.Particles.Spawn(new HitFxParticle
                            {
                                Shape = HitFxParticleShape.Pixel,
                                X = ctx.AttackerAnchorPx.x + ctx.NextRangeInt(-14, 15),
                                Y = ctx.AttackerAnchorPx.y + ctx.NextRangeInt(-12, 13),
                                Vx = ctx.NextRangeFloat(-24f, 24f),
                                Vy = ctx.NextRangeFloat(-18f, 28f),
                                Lifetime = 0.22f,
                                SizePx = 2,
                                ColorA = cfg.LightningPalette[0],
                                ColorB = cfg.LightningPalette[1],
                                ColorC = cfg.LightningPalette[2]
                            }, cfg.MaxParticles);
                        }
                    }
                }
                else if (n < 0.8f)
                {
                    // Three bolts (~200 ms on / ~100 ms off over the 0.8..1.6 s window)
                    float local = (n - 0.4f) / 0.4f; // 0..1 across 0.8 s -> 3 slots of 0.267s each
                    float slot = local * 3f;
                    int boltIdx = Mathf.FloorToInt(slot);
                    float inSlot = slot - boltIdx;
                    if (boltIdx < 3 && inSlot < 0.68f)
                    {
                        if (_activeStrikeBolt != boltIdx)
                        {
                            _activeStrikeBolt = boltIdx;
                            RollTopDownBolt(ctx, boltIdx);
                        }
                    }
                    else
                    {
                        _activeStrikeBolt = -1;
                    }
                }
                else
                {
                    _activeStrikeBolt = -1;
                    if (!_landingSpawned)
                    {
                        _landingSpawned = true;
                        SpawnSparks(ctx, ctx.DefenderAnchorPx, 6, falling: true);
                    }
                }
                return;
            }

            // Stage 2: Overlay (3.0 s default)
            // Re-roll crawling arcs every 3 ticks (REF-1, REF-3)
            if (n < 0.90f)
            {
                int bucket = ctx.CurrentTickIndex / 3;
                if (bucket != _lastArcRollBucket)
                {
                    _lastArcRollBucket = bucket;
                    RollCrawlingArcs(ctx);
                }
            }
            else if (!_tailSparksSpawned)
            {
                _tailSparksSpawned = true;
                SpawnSparks(ctx, ctx.DefenderAnchorPx, 4, falling: true);
            }

            // Hotspot flash triggers (~0.4 / 1.3 / 2.2 s, REF-4)
            if (_nextHotspotIdx < _hotspotTriggerFrac.Length && n >= _hotspotTriggerFrac[_nextHotspotIdx])
            {
                _nextHotspotIdx++;
                if (ctx.DefenderHasSprite && !ctx.IsHeavy)
                {
                    if (!ctx.ReduceFlashing)
                    {
                        ActivateHotspotBlob(ctx);
                        _hotspotActiveRemaining = 0.25f;
                        _hotspotCycleAccum = 0f;
                    }
                    else
                    {
                        ctx.DefenderState.TintColour = cfg.LightningHotspotRamp[0];
                        ctx.DefenderState.TintAlpha = 0.25f;
                        ctx.DefenderState.TintAdditive = false;
                        _hotspotActiveRemaining = 0.25f;
                    }
                }
                ctx.Backdrop?.TriggerPulse(cfg.MaxBackdropPulseLift, 0.14f, cfg.LightBackdropMaxLift);
            }

            if (_hotspotActiveRemaining > 0f)
            {
                _hotspotActiveRemaining -= dt;
                if (!ctx.ReduceFlashing)
                {
                    _hotspotCycleAccum += dt;
                    ctx.DefenderState.HotspotStep = Mathf.FloorToInt(_hotspotCycleAccum * 12f) % 5;
                }

                if (_hotspotActiveRemaining <= 0f)
                {
                    ctx.DefenderState.HotspotEnabled = false;
                    if (ctx.ReduceFlashing) ctx.DefenderState.TintAlpha = 0f;
                }
            }

            // Vibrate +-2 px horizontal at 20 Hz (0..2.5 s -> 0..0.833), easing out over last 0.5 s
            if (!ctx.IsHeavy)
            {
                if (n < 0.833f)
                {
                    float ease = n > 0.667f ? 1f - ((n - 0.667f) / 0.166f) : 1f;
                    int amp = cfg.LightningShakePx;
                    if (ctx.ReduceFlashing) amp = Mathf.Min(amp, cfg.ReduceFlashingMaxShakePx);
                    int shake = Mathf.RoundToInt(Mathf.Sin(ctx.StageElapsedSeconds * 20f * Mathf.PI * 2f) * amp * ease);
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
            Color32 core = cfg.LightningPalette[0];
            Color32 body = cfg.LightningPalette[1];
            Color32 edge = cfg.LightningPalette[2];

            if (_isStrike)
            {
                float n = ctx.NormalizedTime;
                if (n >= 0.4f && n < 0.8f && _activeStrikeBolt >= 0 && _boltCount >= 2)
                {
                    ctx.Canvas.DrawSteppedPolyline(_boltPoints, _boltCount, 3, body, core);
                }
                else if (n >= 0.8f)
                {
                    ctx.Canvas.DrawPlusFlare(ctx.DefenderAnchorPx.x, ctx.DefenderAnchorPx.y, 7, body, core);
                }
                return;
            }

            // Initial contact + flare for 3 ticks
            if (ctx.CurrentTickIndex < 3)
            {
                ctx.Canvas.DrawPlusFlare(ctx.DefenderAnchorPx.x, ctx.DefenderAnchorPx.y, 9, body, core);
            }

            // Draw crawling arcs (native colours always — REF-1, REF-3)
            float n2 = ctx.NormalizedTime;
            if (n2 < 0.90f)
            {
                int thickness = n2 > 0.80f ? 1 : (n2 > 0.65f ? 2 : 3);
                for (int a = 0; a < _arcs.Length; a++)
                {
                    if (_arcCounts[a] >= 2)
                    {
                        ctx.Canvas.DrawSteppedPolyline(_arcs[a], _arcCounts[a], thickness, a == 0 ? body : edge, core);
                    }
                }
            }
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.HotspotEnabled = false;
            ctx.DefenderState.Reset();
        }

        private void RollTopDownBolt(HitFxRuntimeContext ctx, int boltIndex)
        {
            int startX = ctx.DefenderAnchorPx.x + (boltIndex - 1) * Mathf.Max(8, ctx.DefenderBoxPx.Width / 4);
            int startY = ctx.Canvas.Height - 1;
            int endX = ctx.DefenderAnchorPx.x;
            int endY = ctx.DefenderAnchorPx.y;

            const int segs = 5;
            _boltCount = segs + 1;
            int jitterX = Mathf.Max(5, ctx.DefenderBoxPx.Width / 4);
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                int x = Mathf.RoundToInt(Mathf.Lerp(startX, endX, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(startY, endY, t));
                if (i > 0 && i < segs)
                {
                    x += ctx.NextRangeInt(-jitterX, jitterX + 1);
                }
                _boltPoints[i] = new Vector2Int(x, y);
            }
        }

        private void RollCrawlingArcs(HitFxRuntimeContext ctx)
        {
            LogicalRect box = ctx.DefenderBoxPx;
            int arcCount = ctx.NormalizedTime > 0.80f ? 1 : (ctx.IsHeavy ? 3 : 2);
            int halfW = Mathf.Max(6, box.Width / 2);
            int halfH = Mathf.Max(10, box.Height / 2);

            for (int a = 0; a < _arcs.Length; a++)
            {
                if (a >= arcCount)
                {
                    _arcCounts[a] = 0;
                    continue;
                }

                // First arc slices top-to-bottom through body (80-120% sprite height); side arcs curve along edges (REF-1)
                int xBias = a == 0 ? ctx.NextRangeInt(-halfW / 3, halfW / 3 + 1) : (a == 1 ? -halfW : halfW);
                int topY = box.CenterY + Mathf.RoundToInt(halfH * ctx.NextRangeFloat(0.85f, 1.15f));
                int botY = box.CenterY - Mathf.RoundToInt(halfH * ctx.NextRangeFloat(0.85f, 1.15f));
                if (ctx.NormalizedTime > 0.80f)
                {
                    topY = box.CenterY + halfH / 2;
                    botY = box.CenterY - halfH / 2;
                }

                const int segs = 5;
                _arcCounts[a] = segs + 1;
                int jag = Mathf.Max(3, halfW / 3);
                for (int i = 0; i <= segs; i++)
                {
                    float t = (float)i / segs;
                    int x = box.CenterX + xBias + ctx.NextRangeInt(-jag, jag + 1);
                    int y = Mathf.RoundToInt(Mathf.Lerp(topY, botY, t));
                    _arcs[a][i] = new Vector2Int(x, y);
                }
            }
        }

        private static void ActivateHotspotBlob(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.HotspotEnabled = true;
            float cx = ctx.NextRangeFloat(0.32f, 0.68f);
            float cy = ctx.NextRangeFloat(0.28f, 0.68f);
            float rad = ctx.NextRangeFloat(0.16f, 0.24f); // 22-30% diameter on torso inner half
            for (int i = 0; i < 4; i++)
            {
                float r = rad * ctx.NextRangeFloat(0.65f, 1.05f);
                ctx.DefenderState.HotspotCircles[i] = new HitFxHotspotCircle
                {
                    UvCenter = new Vector2(cx + ctx.NextRangeFloat(-0.08f, 0.08f), cy + ctx.NextRangeFloat(-0.08f, 0.08f)),
                    UvRadiusSq = r * r,
                    Active = true
                };
            }
        }

        private static void SpawnSparks(HitFxRuntimeContext ctx, Vector2Int center, int baseCount, bool falling)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            int count = Mathf.RoundToInt(baseCount * (ctx.IsHeavy ? cfg.HeavyParticleRateMultiplier : 1f));
            for (int i = 0; i < count; i++)
            {
                ctx.Particles.Spawn(new HitFxParticle
                {
                    Shape = HitFxParticleShape.Pixel,
                    X = center.x + ctx.NextRangeInt(-10, 11),
                    Y = center.y + ctx.NextRangeInt(-6, 11),
                    Vx = ctx.NextRangeFloat(-40f, 40f),
                    Vy = falling ? ctx.NextRangeFloat(-65f, -20f) : ctx.NextRangeFloat(-30f, 30f),
                    Gravity = falling ? -60f : 0f,
                    Lifetime = 0.32f,
                    SizePx = 2,
                    ColorA = cfg.LightningPalette[0],
                    ColorB = cfg.LightningPalette[1],
                    ColorC = cfg.LightningPalette[2]
                }, cfg.MaxParticles);
            }
        }
    }
}

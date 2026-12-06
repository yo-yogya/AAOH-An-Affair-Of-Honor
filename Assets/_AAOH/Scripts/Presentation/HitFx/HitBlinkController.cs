using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Stage 3 · Hit blink (2.0 s) per §9 & §11.6 & §12.
    /// - Off 60 ms / On 60 ms starting hidden on frame 0; forced visible at completion.
    /// - Heavy variant adds horizontal glitch slices (1-3 slices, 2-6 px tall, +-2-6 px) on ~30% visible
    ///   frames and single-frame NEGATIVE on ~10% visible frames, never >2 glitch frames in a row.
    /// - Reduce-Flashing turns strobe into smooth 2 Hz alpha fade (1 -> 0.3 -> 1) with no glitches.
    /// - When defender has no on-screen sprite (Player side in first-person AAOH), applies +-3 px whole-battlefield shake.
    /// </summary>
    public sealed class HitBlinkController : IHitFxStageEffect
    {
        private bool _wasHiddenLastPhase;
        private int _consecutiveGlitches;

        public void Start(HitFxRuntimeContext ctx)
        {
            ctx.Backdrop?.SetNormal();
            ctx.Particles?.Clear();
            ctx.DefenderState.Reset();
            _wasHiddenLastPhase = true;
            _consecutiveGlitches = 0;

            if (ctx.DefenderHasSprite)
            {
                if (!ctx.ReduceFlashing)
                {
                    // Start hidden on frame 0 (§9)
                    ctx.DefenderState.Visible = false;
                }
                else
                {
                    ctx.DefenderState.Visible = true;
                    ctx.DefenderState.FadeAlpha = 1f;
                }
            }
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float elapsed = ctx.StageElapsedSeconds;
            float duration = Mathf.Max(0.1f, ctx.StageDurationSeconds);

            if (elapsed >= duration - 0.0001f)
            {
                ctx.DefenderState.Reset();
                return;
            }

            // Player-as-defender with no on-screen sprite (§11.6): +-3 px whole-battlefield shake for 2 s
            if (!ctx.DefenderHasSprite)
            {
                int amp = cfg.PlayerAreaBlinkShakePx;
                if (ctx.IsHeavy && !ctx.ReduceFlashing)
                {
                    amp = Mathf.Max(amp, cfg.HeavyShakePx - 1);
                }
                else if (ctx.ReduceFlashing)
                {
                    amp = Mathf.Min(amp, cfg.ReduceFlashingMaxShakePx);
                }

                float phase = elapsed * 20f * Mathf.PI * 2f;
                ctx.DefenderState.BattlefieldShakeXPx = Mathf.RoundToInt(Mathf.Sin(phase) * amp);
                ctx.DefenderState.BattlefieldShakeYPx = Mathf.RoundToInt(Mathf.Cos(phase * 0.8f) * (amp * 0.5f));
                ctx.DefenderState.Visible = true;
                return;
            }

            // Reduce-flashing safe blink (§12): smooth 2 Hz fade 1 -> 0.3 -> 1, no rapid strobe or negative flash
            if (ctx.ReduceFlashing)
            {
                ctx.DefenderState.Visible = true;
                float osc = 0.5f + 0.5f * Mathf.Cos(elapsed * cfg.ReduceFlashingBlinkHz * Mathf.PI * 2f);
                ctx.DefenderState.FadeAlpha = Mathf.Lerp(cfg.ReduceFlashingBlinkMinAlpha, 1f, osc);
                return;
            }

            float offSec = Mathf.Max(0.016f, cfg.BlinkOffMs / 1000f);
            float onSec = Mathf.Max(0.016f, cfg.BlinkOnMs / 1000f);
            float cycle = offSec + onSec;
            float inCycle = elapsed % cycle;
            bool isHiddenPhase = inCycle < offSec;

            ctx.DefenderState.Visible = !isHiddenPhase;

            // Clear per-frame glitches
            ctx.DefenderState.GlitchNegative = false;
            for (int i = 0; i < ctx.DefenderState.GlitchSlices.Length; i++)
            {
                ctx.DefenderState.GlitchSlices[i].Active = false;
            }

            if (ctx.IsHeavy && !isHiddenPhase)
            {
                // Apply heavy glitch slices (~30%) and single-frame NEGATIVE (~10%), max 2 consecutive frames
                if (_wasHiddenLastPhase || _consecutiveGlitches < cfg.HeavyBlinkMaxConsecutiveGlitches)
                {
                    float roll = ctx.NextFloat();
                    if (roll < cfg.HeavyBlinkGlitchChance)
                    {
                        _consecutiveGlitches++;
                        float texH = Mathf.Max(16f, cfg.DefenderVirtualTexels.y);
                        int sliceCount = ctx.NextRangeInt(1, cfg.HeavyBlinkMaxSlices + 1);
                        for (int s = 0; s < sliceCount && s < ctx.DefenderState.GlitchSlices.Length; s++)
                        {
                            int hPx = ctx.NextRangeInt(cfg.HeavyBlinkSliceMinHeightPx, cfg.HeavyBlinkSliceMaxHeightPx + 1);
                            float y0 = ctx.NextRangeFloat(0.08f, 0.86f);
                            float y1 = Mathf.Min(1f, y0 + (hPx / texH));
                            int mag = ctx.NextRangeInt(2, cfg.HeavyBlinkSliceMaxShiftPx + 1);
                            int shift = ctx.NextFloat() < 0.5f ? -mag : mag;
                            ctx.DefenderState.GlitchSlices[s] = new HitFxGlitchSlice
                            {
                                YMin = y0,
                                YMax = y1,
                                ShiftPx = shift,
                                Active = true
                            };
                        }

                        if (ctx.NextFloat() < cfg.HeavyBlinkNegativeChance)
                        {
                            ctx.DefenderState.GlitchNegative = true;
                        }
                    }
                    else
                    {
                        _consecutiveGlitches = 0;
                    }
                }
                else
                {
                    _consecutiveGlitches = 0;
                }
            }
            else if (!isHiddenPhase)
            {
                _consecutiveGlitches = 0;
            }

            _wasHiddenLastPhase = isHiddenPhase;
        }

        public void Draw(HitFxRuntimeContext ctx)
        {
            // No overlay particles during blink (§9)
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            ctx.DefenderState.Reset();
            ctx.Particles?.Clear();
            ctx.Backdrop?.SetNormal();
        }
    }
}

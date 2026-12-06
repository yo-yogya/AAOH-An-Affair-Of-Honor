using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Stage 2 Heavy Takeover (§8 — 4.0 s default):
    /// Hard cut to blackout #050505 with #1F2719 scanlines, darkened platforms, crisp 1 px #F8F8D8 outline,
    /// NEGATIVE <-> PSEUDOCOLOUR alternation (>= 330 ms/step; static PSEUDOCOLOUR if reduceFlashing),
    /// +-5 -> +-1 px decaying shake + 2 px jump on swap, while hosting the element's native overlay FX at 1.5x particle rate.
    /// </summary>
    public sealed class HeavyTakeoverController : IHitFxStageEffect
    {
        private readonly IHitFxStageEffect _elementOverlayDelegate;
        private float _lastTreatmentSwapTime;
        private DefenderColourMode _activeColourMode;
        private bool _jumpFramePending;
        private bool _restoredNormal;

        public HeavyTakeoverController(IHitFxStageEffect elementOverlayDelegate)
        {
            _elementOverlayDelegate = elementOverlayDelegate;
        }

        public void Start(HitFxRuntimeContext ctx)
        {
            _lastTreatmentSwapTime = 0f;
            _restoredNormal = false;
            _jumpFramePending = false;
            ctx.DefenderState.Reset();

            _elementOverlayDelegate?.Start(ctx);

            // Hard cut immediately at t=0 (§8)
            ctx.Backdrop?.SetBlackout(ctx.Config);
            ctx.DefenderState.Outline = true;
            _activeColourMode = ctx.ReduceFlashing
                ? DefenderColourMode.Pseudocolour
                : DefenderColourMode.Negative;
            ctx.DefenderState.ColourMode = _activeColourMode;
        }

        public void Update(HitFxRuntimeContext ctx, float dt)
        {
            BattleHitFxConfigSO cfg = ctx.Config;
            float elapsed = ctx.StageElapsedSeconds;
            float duration = Mathf.Max(0.5f, ctx.StageDurationSeconds);
            float holdEnd = duration * cfg.HeavyHoldEndFraction; // 3.6 s out of 4.0 s scaled cleanly (§4)

            // Let element overlay update & spawn native-colour particles (element overlay detects ctx.IsHeavy for 1.5x rate!)
            _elementOverlayDelegate?.Update(ctx, dt);

            if (elapsed >= holdEnd)
            {
                if (!_restoredNormal)
                {
                    _restoredNormal = true;
                    ctx.Backdrop?.SetNormal();
                    ctx.DefenderState.ColourMode = DefenderColourMode.None;
                    ctx.DefenderState.Outline = false;
                    ctx.DefenderState.OffsetXPx = 0;
                    ctx.DefenderState.OffsetYPx = 0;
                    ctx.DefenderState.BattlefieldShakeXPx = 0;
                    ctx.DefenderState.BattlefieldShakeYPx = 0;
                }
                return;
            }

            // Re-assert blackout & outline over any sub-effect mutations so REF-2/REF-3 remain crisp
            ctx.Backdrop?.SetBlackout(cfg);
            ctx.DefenderState.Outline = true;
            ctx.DefenderState.TintAlpha = 0f; // Keep pure NEGATIVE / PSEUDOCOLOUR transform clean without tint wash

            if (!ctx.ReduceFlashing)
            {
                float stepSec = Mathf.Max(0.33f, cfg.TreatmentStepMs / 1000f); // strictly >= 330 ms (<= 3 changes/s)
                if (elapsed - _lastTreatmentSwapTime >= stepSec)
                {
                    _lastTreatmentSwapTime = elapsed;
                    _activeColourMode = _activeColourMode == DefenderColourMode.Negative
                        ? DefenderColourMode.Pseudocolour
                        : DefenderColourMode.Negative;
                    _jumpFramePending = true;
                }
            }
            else
            {
                _activeColourMode = DefenderColourMode.Pseudocolour;
            }

            ctx.DefenderState.ColourMode = _activeColourMode;

            // Decaying heavy shake (+-5 -> +-1 px @ 25 Hz; capped to <= 2 px if reduceFlashing)
            float holdT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, holdEnd));
            float ampF = Mathf.Lerp(cfg.HeavyShakePx, 1f, holdT);
            if (ctx.ReduceFlashing)
            {
                ampF = Mathf.Min(ampF, cfg.ReduceFlashingMaxShakePx);
            }
            int amp = Mathf.Max(1, Mathf.RoundToInt(ampF));
            int shakeX = Mathf.RoundToInt(Mathf.Sin(elapsed * 25f * Mathf.PI * 2f) * amp);
            int jumpY = _jumpFramePending ? 2 : 0;
            _jumpFramePending = false;

            if (ctx.DefenderHasSprite)
            {
                ctx.DefenderState.OffsetXPx = shakeX;
                ctx.DefenderState.OffsetYPx = jumpY;
            }
            else
            {
                ctx.DefenderState.BattlefieldShakeXPx = shakeX;
                ctx.DefenderState.BattlefieldShakeYPx = jumpY;
            }
        }

        public void Draw(HitFxRuntimeContext ctx)
        {
            // Element overlay particles always draw in native colours ON TOP of the transformed sprite (§6.4 / §8)
            _elementOverlayDelegate?.Draw(ctx);
        }

        public void Cleanup(HitFxRuntimeContext ctx)
        {
            _elementOverlayDelegate?.Cleanup(ctx);
            ctx.Backdrop?.SetNormal();
            ctx.DefenderState.Reset();
        }
    }
}

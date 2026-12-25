using System;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Sequential 3-stage pixel-art Hit FX orchestrator (Stage 1 Strike -> Stage 2 Overlay -> Stage 3 Blink).
    /// Guarantees zero stage overlap, clamped game-loop delta time (<= 50 ms unscaled), and cleanup in finally blocks.
    /// </summary>
    public sealed class BattleHitFxSequencer
    {
        private readonly HitFxPixelCanvas _canvas;
        private readonly HitFxParticlePool _particles;
        private readonly HitFxBackdropRenderer _backdrop;
        private readonly DefenderRenderState _defenderState = new DefenderRenderState();
        private readonly HitFxRuntimeContext _ctx = new HitFxRuntimeContext();
        private readonly HitBlinkController _blinkEffect = new HitBlinkController();

        private BattleHitFxConfigSO _config;
        private Action _onSequenceComplete;
        private Action _onBlinkStarted;
        private Action<HitFxStage, double, double> _onStageTelemetry;
        private Action<BattleSoundVisualBeat, SpellSO, CombatantId> _onAudioVisualBeat;
        private Action _onAudioPhaseExit;
        private int _audioBoltMask;
        private bool _audioSentStrikeMid;
        private bool _audioSentStrikeLand;
        private bool _audioSentWave1;
        private bool _audioSentWave2;
        private bool _audioSentHotspot3;
        private IHitFxStageEffect _activeEffect;
        private HitFxPlayRequest _activeRequest;
        private HitFxStage _currentStage = HitFxStage.None;
        private bool _isPlaying;
        private float _fxTickAccum;
        private double _stageStartRealTime;

        public bool IsPlaying => _isPlaying;
        public bool IsContactReaction => _isPlaying && _activeRequest.ContactDuration > 0;
        public HitFxStage CurrentStage => _currentStage;
        public CombatantId DefenderSide => _ctx.DefenderSide;
        public HitFxPixelCanvas PixelCanvas => _canvas;
        public HitFxParticlePool ParticlePool => _particles;
        public HitFxBackdropRenderer BackdropRenderer => _backdrop;
        public DefenderRenderState DefenderState => _defenderState;
        public float CurrentStageElapsedSeconds => _ctx.StageElapsedSeconds;
        public float CurrentStageDurationSeconds => _ctx.StageDurationSeconds;

        public BattleHitFxSequencer(BattleHitFxConfigSO config, HitFxBackdropRenderer backdrop = null)
        {
            _config = config != null ? config : BattleHitFxConfigSO.CreateTransient();
            _canvas = new HitFxPixelCanvas(320, _config.LogicalShortAxisPx);
            _particles = new HitFxParticlePool(_config.MaxParticles);
            _backdrop = backdrop ?? new HitFxBackdropRenderer();
            _ctx.Config = _config;
            _ctx.Canvas = _canvas;
            _ctx.Particles = _particles;
            _ctx.Backdrop = _backdrop;
            _ctx.DefenderState = _defenderState;
        }

        public void SetConfig(BattleHitFxConfigSO config)
        {
            if (config != null)
            {
                _config = config;
                _ctx.Config = config;
            }
        }

        public void SetStageTelemetryCallback(Action<HitFxStage, double, double> telemetry)
        {
            _onStageTelemetry = telemetry;
        }

        public void SetAudioBeatCallbacks(
            Action<BattleSoundVisualBeat, SpellSO, CombatantId> onVisualBeat,
            Action onPhaseExit)
        {
            _onAudioVisualBeat = onVisualBeat;
            _onAudioPhaseExit = onPhaseExit;
        }

        /// <summary>
        /// Maps AAOH CombatElement types to the 5 retro FX profiles without renaming any existing type (§7).
        /// </summary>
        public static HitFxElement MapElement(SpellSO spell)
        {
            if (spell == null) return HitFxElement.Normal;

            CombatElement elem = spell.PrimaryElement;
            switch (elem)
            {
                case CombatElement.Fire:
                case CombatElement.Ground:
                case CombatElement.Earth:
                    return HitFxElement.Fire;

                case CombatElement.Electric:
                case CombatElement.Lightning:
                case CombatElement.Wind:
                    return HitFxElement.Lightning;

                case CombatElement.Water:
                case CombatElement.Ice:
                    return HitFxElement.Water;

                case CombatElement.Light:
                case CombatElement.Grass:
                    return HitFxElement.Light;

                case CombatElement.Null:
                case CombatElement.Dark:
                    return HitFxElement.Normal;

                default:
                    Debug.LogWarning($"[BattleHitFx] Unmapped CombatElement '{elem}' on '{spell.SpellId}'; using Normal FX.");
                    return HitFxElement.Normal;
            }
        }

        /// <summary>
        /// Resolves Heavy flag cleanly inside FX layer (§11.3):
        /// 1) Existing strongest DamageClass tier (SuperHeavy),
        /// 2) Spell power >= heavyPowerMin (200),
        /// 3) Damage dealt >= fallbackDamagePctOfMaxHp (30%) * defenderMaxHp.
        /// </summary>
        public bool ResolveIsHeavy(SpellSO spell, int damageDealt, int defenderMaxHealth)
        {
            if (spell != null && !spell.IsFallbackSpell)
            {
                bool tierMeetsThreshold = _config.HeavyDamageClassThreshold switch
                {
                    DamageClass.Light => spell.DamageClass <= DamageClass.SuperHeavy,
                    DamageClass.Medium => spell.DamageClass == DamageClass.Medium || spell.DamageClass == DamageClass.Heavy || spell.DamageClass == DamageClass.SuperHeavy,
                    DamageClass.Heavy => spell.DamageClass == DamageClass.Heavy || spell.DamageClass == DamageClass.SuperHeavy,
                    DamageClass.SuperHeavy => spell.DamageClass == DamageClass.SuperHeavy,
                    _ => false
                };

                if (tierMeetsThreshold || spell.BaseDamage >= _config.HeavyPowerMin)
                {
                    return true;
                }
            }

            if (defenderMaxHealth > 0)
            {
                double ratio = (double)damageDealt / defenderMaxHealth;
                if (ratio + 1e-5 >= _config.FallbackDamagePctOfMaxHp)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Play(
            HitFxPlayRequest request,
            bool defenderHasSprite,
            bool attackerHasSprite,
            bool reduceFlashing,
            Action onComplete)
        {
            return Play(request, defenderHasSprite, attackerHasSprite, reduceFlashing, onComplete, onBlinkStarted: null);
        }

        public bool Play(
            HitFxPlayRequest request,
            bool defenderHasSprite,
            bool attackerHasSprite,
            bool reduceFlashing,
            Action onComplete,
            Action onBlinkStarted)
        {
            if (request.DamageDealt <= 0)
            {
                onComplete?.Invoke();
                return false;
            }

            if (request.Defender == CombatantId.Player && !_config.ApplyToPlayerAsDefender)
            {
                onComplete?.Invoke();
                return false;
            }

            if (_isPlaying)
            {
                AbortAndCleanup();
            }

            _activeRequest = request;
            _onSequenceComplete = onComplete;
            _onBlinkStarted = onBlinkStarted;
            _isPlaying = true;
            _particles.Clear();
            _defenderState.Reset();
            _canvas.Clear();

            _ctx.Config = _config;
            _ctx.AttackerSide = request.Attacker;
            _ctx.DefenderSide = request.Defender;
            _ctx.Element = request.Element;
            _ctx.IsHeavy = request.Heavy;
            _ctx.ReduceFlashing = reduceFlashing;
            _ctx.DefenderHasSprite = defenderHasSprite;
            _ctx.AttackerHasSprite = attackerHasSprite;
            _ctx.SeedRng((uint)(request.DamageDealt * 73856093 ^ (int)request.Element * 19349663 ^ Time.frameCount));

            EnterStage(HitFxStage.Strike);
            return true;
        }

        public void Update(
            float unscaledDeltaTime,
            float timeScale,
            int screenPixelWidth,
            int screenPixelHeight,
            Vector2Int attackerAnchorPx,
            Vector2Int defenderAnchorPx,
            LogicalRect defenderBoxPx,
            LogicalRect attackerBoxPx)
        {
            if (!_isPlaying)
            {
                return;
            }

            try
            {
                SyncLogicalCanvasSize(screenPixelWidth, screenPixelHeight);
                _ctx.AttackerAnchorPx = attackerAnchorPx;
                _ctx.DefenderAnchorPx = defenderAnchorPx;
                _ctx.DefenderBoxPx = defenderBoxPx;
                _ctx.AttackerBoxPx = attackerBoxPx;

                float maxDt = Mathf.Max(0.01f, _config.MaxDtMs / 1000f);
                float dt = Mathf.Min(Mathf.Max(0f, unscaledDeltaTime), maxDt) * Mathf.Max(0f, timeScale);
                if (dt <= 0f)
                {
                    if (_activeRequest.ContactDuration <= 0) DrawFrame();
                    return;
                }

                if (_activeRequest.ContactDuration > 0)
                {
                    TickContact(dt);
                    return;
                }

                // Step discrete 15 Hz FX tick accumulator (§6.2)
                float tickInterval = 1f / Mathf.Max(1, _config.FxTickHz);
                _fxTickAccum += dt;
                _ctx.TickJustAdvanced = false;
                if (_fxTickAccum >= tickInterval)
                {
                    _fxTickAccum -= tickInterval * Mathf.Floor(_fxTickAccum / tickInterval);
                    _ctx.CurrentTickIndex++;
                    _ctx.TickJustAdvanced = true;
                }

                _ctx.StageElapsedSeconds += dt;
                UpdateBackdropForCurrentStage();
                _activeEffect?.Update(_ctx, dt);
                EmitCoveredAudioSubBeats();
                _particles.Update(dt);
                _backdrop?.TickAndApply(_config, _canvas.Width, _canvas.Height, dt);

                if (_ctx.StageElapsedSeconds >= _ctx.StageDurationSeconds)
                {
                    AdvanceStage();
                }

                if (_isPlaying)
                {
                    DrawFrame();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BattleHitFx] Exception during stage {_currentStage}: {ex}");
                AbortAndCleanup();
            }
        }

        public void AbortAndCleanup()
        {
            Action pendingCallback = _onSequenceComplete;
            _onSequenceComplete = null;
            _onBlinkStarted = null;

            try
            {
                _activeEffect?.Cleanup(_ctx);
            }
            finally
            {
                _activeEffect = null;
                _currentStage = HitFxStage.None;
                _isPlaying = false;
                _particles.Clear();
                _defenderState.Reset();
                _backdrop?.RestoreImmediate();
                _canvas.Clear();
                _canvas.Commit();
            }

            if (_activeRequest.ContactDuration <= 0) _onAudioPhaseExit?.Invoke();
            pendingCallback?.Invoke();
        }

        private void TickContact(float dt)
        {
            // One contact sound replaces the old three-second strike cue grid.
            while (_isPlaying && dt > 0)
            {
                float remaining = _ctx.StageDurationSeconds - _ctx.StageElapsedSeconds;
                _ctx.StageElapsedSeconds += Mathf.Min(remaining, dt);
                if (dt < remaining) break;
                dt -= remaining;
                AdvanceStage();
            }
            if (!_isPlaying) return;

            float t = _ctx.NormalizedTime;
            float strength = _ctx.ReduceFlashing ? .28f :
                _activeRequest.ContactStrength > 0 ? _activeRequest.ContactStrength : 1;
            float recoil = _currentStage == HitFxStage.Strike ? Mathf.Sin(t * Mathf.PI) * (1-t) : 0;
            _defenderState.Recoil = new Vector2(-1.35f, 2.2f) * (strength * recoil);
            // A single negative exposure and a short damped shudder, timed
            // in seconds so heavy spell tails do not stretch the camera kick.
            bool kick = _ctx.IsHeavy && !_ctx.ReduceFlashing && _currentStage == HitFxStage.Strike;
            float seconds = _ctx.StageElapsedSeconds;
            float decay = Mathf.Clamp01(1 - seconds / .29f);
            float wave = kick ? strength * decay * decay : 0;
            float x = wave * Mathf.Sin(seconds * 69);
            float y = wave * Mathf.Sin(seconds * 47);
            _defenderState.GlitchNegative = kick && seconds < .105f;
            _defenderState.Outline = kick && seconds < .18f;
            _defenderState.Recoil += new Vector2(4*x, 2*y);
            _defenderState.BattlefieldShakeXPx = Mathf.RoundToInt(2*x);
            _defenderState.BattlefieldShakeYPx = Mathf.RoundToInt(y);
            float tint = _currentStage == HitFxStage.Strike ? Mathf.Lerp(.44f, .13f, t)
                       : _currentStage == HitFxStage.Overlay ? Mathf.Lerp(.13f, .08f, t)
                       : .08f * (1-t);
            _defenderState.TintColour = _activeRequest.SourceSpell != null ? _activeRequest.SourceSpell.AccentColor : Color.white;
            _defenderState.TintAdditive = true;
            _defenderState.TintAlpha = tint * strength;
        }

        private void AdvanceStage()
        {
            _onStageTelemetry?.Invoke(_currentStage, _stageStartRealTime, Time.realtimeSinceStartupAsDouble);

            try
            {
                _activeEffect?.Cleanup(_ctx);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BattleHitFx] Stage cleanup failed: {ex}");
            }

            switch (_currentStage)
            {
                case HitFxStage.Strike:
                    EnterStage(HitFxStage.Overlay);
                    break;
                case HitFxStage.Overlay:
                    EnterStage(HitFxStage.Blink);
                    break;
                case HitFxStage.Blink:
                    CompleteSequenceCleanly();
                    break;
                default:
                    CompleteSequenceCleanly();
                    break;
            }
        }

        private void EnterStage(HitFxStage nextStage)
        {
            _currentStage = nextStage;
            _ctx.StageElapsedSeconds = 0f;
            _ctx.CurrentTickIndex = 0;
            _ctx.TickJustAdvanced = true;
            _fxTickAccum = 0f;
            _stageStartRealTime = Time.realtimeSinceStartupAsDouble;
            _audioBoltMask = 0;
            _audioSentStrikeMid = false;
            _audioSentStrikeLand = false;
            _audioSentWave1 = false;
            _audioSentWave2 = false;
            _audioSentHotspot3 = false;

            if (_activeRequest.ContactDuration > 0)
            {
                _activeEffect = null;
                float fraction = nextStage == HitFxStage.Strike ? .24f :
                    nextStage == HitFxStage.Overlay ? .40f : .36f;
                _ctx.StageDurationSeconds = fraction * _activeRequest.ContactDuration;
            }
            else if (nextStage == HitFxStage.Strike)
            {
                _ctx.StageDurationSeconds = GetStrikeDurationSeconds(_activeRequest.Element);
                _activeEffect = CreateElementEffect(_activeRequest.Element, isStrike: true);
            }
            else if (nextStage == HitFxStage.Overlay)
            {
                _ctx.StageDurationSeconds = _activeRequest.Heavy
                    ? (_config.HeavyOverlayMs / 1000f)
                    : GetOverlayDurationSeconds(_activeRequest.Element);

                IHitFxStageEffect elemOverlay = CreateElementEffect(_activeRequest.Element, isStrike: false);
                _activeEffect = _activeRequest.Heavy
                    ? new HeavyTakeoverController(elemOverlay)
                    : elemOverlay;
            }
            else if (nextStage == HitFxStage.Blink)
            {
                _particles.Clear();
                _ctx.StageDurationSeconds = _config.BlinkTotalMs / 1000f;
                _activeEffect = _blinkEffect;
            }

            if (_activeRequest.ContactDuration <= 0) UpdateBackdropForCurrentStage();
            _activeEffect?.Start(_ctx);
            if (_activeRequest.ContactDuration > 0 && nextStage != HitFxStage.Blink) return;
            if (nextStage == HitFxStage.Strike)
            {
                if (_activeRequest.Element == HitFxElement.Fire ||
                    _activeRequest.Element == HitFxElement.Water ||
                    _activeRequest.Element == HitFxElement.Lightning)
                {
                    _onAudioVisualBeat?.Invoke(BattleSoundVisualBeat.StrikeStart, _activeRequest.SourceSpell, _activeRequest.Attacker);
                }
            }
            else if (nextStage == HitFxStage.Overlay)
            {
                if (_activeRequest.Element == HitFxElement.Fire ||
                    _activeRequest.Element == HitFxElement.Water ||
                    _activeRequest.Element == HitFxElement.Lightning)
                {
                    _onAudioVisualBeat?.Invoke(BattleSoundVisualBeat.OverlayStart, _activeRequest.SourceSpell, _activeRequest.Attacker);
                }
            }
            else if (nextStage == HitFxStage.Blink)
            {
                if (_activeRequest.ContactDuration <= 0) _onAudioPhaseExit?.Invoke();
                Action blinkCb = _onBlinkStarted;
                _onBlinkStarted = null;
                blinkCb?.Invoke();
            }
        }

        private void CompleteSequenceCleanly()
        {
            if (_activeRequest.ContactDuration <= 0) _onAudioPhaseExit?.Invoke();
            Action cb = _onSequenceComplete;
            _onSequenceComplete = null;
            _onBlinkStarted = null;
            _activeEffect = null;
            _currentStage = HitFxStage.None;
            _isPlaying = false;
            _particles.Clear();
            _defenderState.Reset();
            _backdrop?.RestoreImmediate();
            _canvas.Clear();
            _canvas.Commit();
            cb?.Invoke();
        }

        private void EmitCoveredAudioSubBeats()
        {
            if (_onAudioVisualBeat == null || _activeRequest.SourceSpell == null)
            {
                return;
            }

            HitFxElement el = _activeRequest.Element;
            if (el != HitFxElement.Fire && el != HitFxElement.Water && el != HitFxElement.Lightning)
            {
                return;
            }

            float n = _ctx.NormalizedTime;
            if (_currentStage == HitFxStage.Strike)
            {
                if (el == HitFxElement.Lightning)
                {
                    if (n >= 0.40f && (_audioBoltMask & 1) == 0)
                    {
                        _audioBoltMask |= 1;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeBolt1, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.533f && (_audioBoltMask & 2) == 0)
                    {
                        _audioBoltMask |= 2;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeBolt2, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.667f && (_audioBoltMask & 4) == 0)
                    {
                        _audioBoltMask |= 4;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeBolt3, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.80f && !_audioSentStrikeLand)
                    {
                        _audioSentStrikeLand = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeLand, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                }
                else
                {
                    if (n >= 0.267f && !_audioSentStrikeMid)
                    {
                        _audioSentStrikeMid = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeMid, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.867f && !_audioSentStrikeLand)
                    {
                        _audioSentStrikeLand = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.StrikeLand, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                }
            }
            else if (_currentStage == HitFxStage.Overlay)
            {
                if (el == HitFxElement.Lightning)
                {
                    if (n >= 0.133f && !_audioSentWave1)
                    {
                        _audioSentWave1 = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.OverlayWave1, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.433f && !_audioSentWave2)
                    {
                        _audioSentWave2 = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.OverlayWave2, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.733f && !_audioSentHotspot3)
                    {
                        _audioSentHotspot3 = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.OverlayHotspot3, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                }
                else
                {
                    if (n >= 0.30f && !_audioSentWave1)
                    {
                        _audioSentWave1 = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.OverlayWave1, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                    if (n >= 0.60f && !_audioSentWave2)
                    {
                        _audioSentWave2 = true;
                        _onAudioVisualBeat.Invoke(BattleSoundVisualBeat.OverlayWave2, _activeRequest.SourceSpell, _activeRequest.Attacker);
                    }
                }
            }
        }

        private void UpdateBackdropForCurrentStage()
        {
            if (_backdrop == null) return;

            if (_currentStage == HitFxStage.Blink || _currentStage == HitFxStage.None)
            {
                _backdrop.SetNormal();
                return;
            }

            if (_currentStage == HitFxStage.Overlay && _activeRequest.Heavy)
            {
                // HeavyTakeoverController manages hard cut BLACKOUT -> NORMAL cleanly
                return;
            }

            float fadeSec = Mathf.Max(0.001f, _config.BackdropFadeMs / 1000f);
            float opacity = 1f;

            if (_currentStage == HitFxStage.Strike)
            {
                opacity = Mathf.Clamp01(_ctx.StageElapsedSeconds / fadeSec);
            }
            else if (_currentStage == HitFxStage.Overlay && !_activeRequest.Heavy)
            {
                float rem = Mathf.Max(0f, _ctx.StageDurationSeconds - _ctx.StageElapsedSeconds);
                if (rem < fadeSec)
                {
                    opacity = Mathf.Clamp01(rem / fadeSec);
                }
            }

            _backdrop.ConfigureBands(_config, _activeRequest.Element, opacity);
        }

        private void DrawFrame()
        {
            _canvas.Clear();
            _particles.Draw(_canvas, _ctx.ReduceFlashing);
            _activeEffect?.Draw(_ctx);
            _canvas.Commit();
        }

        public void SyncLogicalCanvasSize(int screenW, int screenH)
        {
            int shortAxis = Mathf.Max(64, _config.LogicalShortAxisPx);
            screenW = Mathf.Max(64, screenW);
            screenH = Mathf.Max(64, screenH);
            int targetW, targetH;
            if (screenW >= screenH)
            {
                targetH = shortAxis;
                targetW = Mathf.Max(shortAxis, Mathf.RoundToInt(shortAxis * ((float)screenW / screenH)));
            }
            else
            {
                targetW = shortAxis;
                targetH = Mathf.Max(shortAxis, Mathf.RoundToInt(shortAxis * ((float)screenH / screenW)));
            }
            _canvas.EnsureSize(targetW, targetH);
        }

        private float GetStrikeDurationSeconds(HitFxElement element)
        {
            switch (element)
            {
                case HitFxElement.Normal: return _config.NormalStrikeMs / 1000f;
                case HitFxElement.Lightning: return _config.LightningStrikeMs / 1000f;
                case HitFxElement.Fire: return _config.FireStrikeMs / 1000f;
                case HitFxElement.Water: return _config.WaterStrikeMs / 1000f;
                case HitFxElement.Light: return _config.LightStrikeMs / 1000f;
                default: return _config.NormalStrikeMs / 1000f;
            }
        }

        private float GetOverlayDurationSeconds(HitFxElement element)
        {
            switch (element)
            {
                case HitFxElement.Normal: return _config.NormalOverlayMs / 1000f;
                case HitFxElement.Lightning: return _config.LightningOverlayMs / 1000f;
                case HitFxElement.Fire: return _config.FireOverlayMs / 1000f;
                case HitFxElement.Water: return _config.WaterOverlayMs / 1000f;
                case HitFxElement.Light: return _config.LightOverlayMs / 1000f;
                default: return _config.NormalOverlayMs / 1000f;
            }
        }

        private static IHitFxStageEffect CreateElementEffect(HitFxElement element, bool isStrike)
        {
            switch (element)
            {
                case HitFxElement.Lightning: return new LightningHitFxEffect(isStrike);
                case HitFxElement.Fire: return new FireHitFxEffect(isStrike);
                case HitFxElement.Water: return new WaterHitFxEffect(isStrike);
                case HitFxElement.Light: return new LightHitFxEffect(isStrike);
                default: return new NormalHitFxEffect(isStrike);
            }
        }
    }
}

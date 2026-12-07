using System;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Smooth linear, pixel-stepped HP bar driver with live Green/Yellow/Red color thresholds
    /// and synchronized integer readout (§8).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmoothHpBar : MonoBehaviour
    {
        [Header("Configuration & Bindings")]
        [SerializeField] private BattleLogConfigSO config = null;
        [SerializeField] private Slider targetSlider = null;
        [SerializeField] private Image fillImage = null;
        [SerializeField] private TMP_Text valueText = null;
        [SerializeField] private RectTransform fillTrackRect = null;
        [SerializeField] private bool updateColorByThreshold = true;
        [SerializeField] private bool showNumericText = true;

        private Canvas _cachedCanvas;
        private int _maxHp = 1000;
        private float _displayedFloatHp = 1000f;
        private int _targetHp = 1000;
        private float _startHp = 1000f;
        private float _elapsed;
        private float _duration;
        private bool _isAnimating;
        private Action _onComplete;

        public int MaxHp => _maxHp;
        public int DisplayedHp => Mathf.Clamp(Mathf.RoundToInt(_displayedFloatHp), 0, Math.Max(1, _maxHp));
        public int TargetHp => _targetHp;
        public bool IsAnimating => _isAnimating;
        public float LastAppliedNormalizedRatio { get; private set; } = 1f;
        public Color LastAppliedColor { get; private set; } = Color.green;

        private void Awake()
        {
            ResolveTargetReferences();
        }

        private void Update()
        {
            if (!_isAnimating)
            {
                return;
            }

            BattleLogConfigSO cfg = ResolveConfig();
            float dt = Mathf.Min(Mathf.Max(0f, Time.unscaledDeltaTime), cfg.MaxFrameDtSeconds) * Mathf.Max(0f, Time.timeScale);
            if (dt > 0f)
            {
                Step(dt);
            }
        }

        public void ConfigureBindings(
            Slider slider,
            Image fill,
            TMP_Text hpText,
            BattleLogConfigSO logConfig = null,
            bool applyThresholdColors = true,
            bool displayNumbers = true)
        {
            targetSlider = slider;
            fillImage = fill;
            valueText = hpText;
            if (logConfig != null)
            {
                config = logConfig;
            }
            updateColorByThreshold = applyThresholdColors;
            showNumericText = displayNumbers;
            ResolveTargetReferences();
        }

        public void InitializeImmediate(int currentHp, int maxHp, BattleLogConfigSO logConfig = null)
        {
            if (logConfig != null)
            {
                config = logConfig;
            }

            CancelAnimationInternal(invokeCallback: false);
            _maxHp = Mathf.Max(1, maxHp);
            int clamped = Mathf.Clamp(currentHp, 0, _maxHp);
            _targetHp = clamped;
            _startHp = clamped;
            _displayedFloatHp = clamped;
            ApplyDisplayedVisuals(forceExactEndpoints: true);
        }

        /// <summary>
        /// Animates the displayed HP linearly toward realHp using pixel-stepped motion (§8.2-§8.5).
        /// </summary>
        public bool AnimateTo(int realHp, int maxHp, Action onComplete = null)
        {
            ResolveTargetReferences();
            BattleLogConfigSO cfg = ResolveConfig();

            _maxHp = Mathf.Max(1, maxHp);
            int clampedTarget = Mathf.Clamp(realHp, 0, _maxHp);

            if (_isAnimating && _onComplete != null)
            {
                Action prevCb = _onComplete;
                _onComplete = null;
                prevCb.Invoke();
            }

            _targetHp = clampedTarget;
            _startHp = Mathf.Clamp(_displayedFloatHp, 0f, _maxHp);
            float deltaFloat = Mathf.Abs(_targetHp - _startHp);
            int deltaInt = Mathf.RoundToInt(deltaFloat);

            if (deltaInt <= 0 && deltaFloat <= 0.01f)
            {
                _displayedFloatHp = _targetHp;
                _isAnimating = false;
                ApplyDisplayedVisuals(forceExactEndpoints: true);
                onComplete?.Invoke();
                return false;
            }

            int deltaForDuration = Mathf.Max(1, Mathf.CeilToInt(deltaFloat));
            _duration = cfg.ComputeHpDrainDurationSeconds(deltaForDuration, _maxHp);
            if (_duration <= 0.001f)
            {
                _displayedFloatHp = _targetHp;
                _isAnimating = false;
                ApplyDisplayedVisuals(forceExactEndpoints: true);
                onComplete?.Invoke();
                return false;
            }

            _elapsed = 0f;
            _onComplete = onComplete;
            _isAnimating = true;
            ApplyDisplayedVisuals(forceExactEndpoints: false);
            return true;
        }

        public void Step(float deltaSeconds)
        {
            if (!_isAnimating)
            {
                return;
            }

            _elapsed += Mathf.Max(0f, deltaSeconds);
            float t = _duration > 0.0001f ? Mathf.Clamp01(_elapsed / _duration) : 1f;
            _displayedFloatHp = Mathf.Clamp(Mathf.Lerp(_startHp, _targetHp, t), 0f, _maxHp);

            if (t >= 1f)
            {
                _displayedFloatHp = _targetHp;
                _isAnimating = false;
                ApplyDisplayedVisuals(forceExactEndpoints: true);

                Action cb = _onComplete;
                _onComplete = null;
                cb?.Invoke();
                return;
            }

            ApplyDisplayedVisuals(forceExactEndpoints: false);
        }

        public void SnapToTargetImmediately()
        {
            CancelAnimationInternal(invokeCallback: false);
            _displayedFloatHp = _targetHp;
            ApplyDisplayedVisuals(forceExactEndpoints: true);
        }

        public static int ResolvePixelWidthSteps(RectTransform trackRect, Canvas parentCanvas, int fallbackSteps)
        {
            int fallback = Mathf.Max(16, fallbackSteps);
            if (trackRect == null)
            {
                return fallback;
            }

            float rectWidth = trackRect.rect.width;
            if (rectWidth <= 1f)
            {
                rectWidth = trackRect.sizeDelta.x;
            }

            if (rectWidth <= 1f)
            {
                return fallback;
            }

            float scale = parentCanvas != null && parentCanvas.scaleFactor > 0.01f
                ? parentCanvas.scaleFactor
                : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(rectWidth * scale));
        }

        public static float ComputePixelSteppedRatio(float displayedHp, int maxHp, int pixelWidthSteps)
        {
            int safeMax = Mathf.Max(1, maxHp);
            int safeSteps = Mathf.Max(1, pixelWidthSteps);
            float clampedHp = Mathf.Clamp(displayedHp, 0f, safeMax);

            if (clampedHp <= 0f)
            {
                return 0f;
            }

            if (clampedHp >= safeMax)
            {
                return 1f;
            }

            float rawRatio = clampedHp / safeMax;
            int quantizedStep = Mathf.Clamp(Mathf.RoundToInt(rawRatio * safeSteps), 0, safeSteps);
            if (quantizedStep == 0 && clampedHp >= 0.5f)
            {
                quantizedStep = 1;
            }

            return (float)quantizedStep / safeSteps;
        }

        private void ApplyDisplayedVisuals(bool forceExactEndpoints)
        {
            ResolveTargetReferences();
            BattleLogConfigSO cfg = ResolveConfig();

            int pixelSteps = ResolvePixelWidthSteps(fillTrackRect, _cachedCanvas, cfg.FallbackPixelWidthSteps);
            float ratio;
            if (forceExactEndpoints && (_targetHp <= 0 || _targetHp >= _maxHp))
            {
                ratio = _targetHp <= 0 ? 0f : 1f;
            }
            else
            {
                ratio = ComputePixelSteppedRatio(_displayedFloatHp, _maxHp, pixelSteps);
            }

            LastAppliedNormalizedRatio = ratio;

            if (targetSlider != null)
            {
                if (!Mathf.Approximately(targetSlider.minValue, 0f)) targetSlider.minValue = 0f;
                if (!Mathf.Approximately(targetSlider.maxValue, _maxHp)) targetSlider.maxValue = _maxHp;
                targetSlider.value = ratio * _maxHp;
            }
            else if (fillImage != null)
            {
                fillImage.fillAmount = ratio;
            }

            float thresholdRatio = Mathf.Clamp01(_displayedFloatHp / Mathf.Max(1, _maxHp));
            Color col = cfg.ResolveHpColor(thresholdRatio);
            LastAppliedColor = col;

            if (updateColorByThreshold && fillImage != null)
            {
                fillImage.color = col;
            }

            if (showNumericText && valueText != null)
            {
                int displayInt = Mathf.Clamp(Mathf.RoundToInt(_displayedFloatHp), 0, _maxHp);
                valueText.text = $"{displayInt}/{_maxHp}";
            }
        }

        private void CancelAnimationInternal(bool invokeCallback)
        {
            _isAnimating = false;
            _elapsed = 0f;
            _duration = 0f;
            Action cb = _onComplete;
            _onComplete = null;
            if (invokeCallback)
            {
                cb?.Invoke();
            }
        }

        private void ResolveTargetReferences()
        {
            if (targetSlider == null)
            {
                TryGetComponent(out targetSlider);
            }

            if (fillImage == null && targetSlider != null && targetSlider.fillRect != null)
            {
                targetSlider.fillRect.TryGetComponent(out fillImage);
            }

            if (fillTrackRect == null)
            {
                if (targetSlider != null && targetSlider.fillRect != null && targetSlider.fillRect.parent is RectTransform trackRt)
                {
                    fillTrackRect = trackRt;
                }
                else if (fillImage != null && fillImage.rectTransform != null)
                {
                    fillTrackRect = fillImage.rectTransform.parent as RectTransform ?? fillImage.rectTransform;
                }
                else
                {
                    fillTrackRect = transform as RectTransform;
                }
            }

            if (_cachedCanvas == null)
            {
                _cachedCanvas = GetComponentInParent<Canvas>();
            }
        }

        private BattleLogConfigSO ResolveConfig()
        {
            if (config == null)
            {
                config = BattleLogConfigSO.CreateTransient();
            }
            return config;
        }
    }
}

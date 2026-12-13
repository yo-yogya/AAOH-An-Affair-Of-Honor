using System;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Thumb-friendly spell slot (minimum 120x120px touch target) supporting:
    /// - Radial 360 cooldown fill overlay (turn-based turns and real-time seconds)
    /// - Effective Energy / Cooldown display (reflecting Gambit discount, Plasma Electric CD, Chill)
    /// - Tap-to-cast vs Hold-to-inspect tooltip with scroll-drag cancellation
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(LayoutElement))]
    public sealed class SpellButtonUI : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler,
        IBeginDragHandler
    {
        public const float MinimumTouchTargetSizePx = 120f;

        [Header("Visual Components")]
        [SerializeField] private Image backgroundImage = null;
        [SerializeField] private Image cardBorderImage = null;
        [SerializeField] private Image accentBarImage = null;
        [SerializeField] private Image spellIconImage = null;
        [SerializeField] private Image radialCooldownOverlay = null;
        [SerializeField] private CanvasGroup buttonCanvasGroup = null;
        [SerializeField] private TMP_Text spellNameText = null;
        [SerializeField] private TMP_Text energyCostText = null;
        [SerializeField] private TMP_Text cooldownCounterText = null;
        [SerializeField] private TMP_Text stateBadgeText = null;
        [SerializeField] private Image readyIndicatorImage = null;
        [SerializeField] private Image cooldownClockBadgeImage = null;
        [SerializeField] private Image selectedHighlightImage = null;

        [Header("Touch Ergonomics")]
        [Min(120f)] [SerializeField] private float targetWidthPx = 140f;
        [Min(120f)] [SerializeField] private float targetHeightPx = 140f;
        [Min(0.15f)] [SerializeField] private float holdInspectThresholdSeconds = 0.35f;
        [Min(4f)] [SerializeField] private float dragCancelDistancePx = 18f;

        [Header("State Colors")]
        [SerializeField] private Color affordableColor = new Color(0.16f, 0.20f, 0.28f, 0.95f);
        [SerializeField] private Color unavailableColor = new Color(0.12f, 0.12f, 0.15f, 0.72f);
        [SerializeField] private Color onCooldownCueColor = new Color(1f, 0.78f, 0.28f, 1f);
        [SerializeField] private Color lowEnergyCueColor = new Color(1f, 0.44f, 0.44f, 1f);

        private RectTransform _rectTransform;
        private LayoutElement _layoutElement;
        private SpellSO _boundSpell;
        private int _remainingCooldownTurns;
        private int _effectiveEnergyCost;
        private int _effectiveMaxCooldownTurns;
        private int _currentEnergy;
        private bool _isInteractable;

        private int _lastCost = -1;
        private int _lastMaxCd = -1;
        private int _lastCooldownTenths = -1;
        private int _lastCanCast = -1;
        private int _lastStateCue = -1;
        private int _lastLowEnergy = -1;
        private int _lastReadyDot = -1;
        private bool _hasCooldownCache;
        private bool _lastOnCooldown;
        private CombatPacingMode _lastPacingMode = (CombatPacingMode)(-1);

        private bool _isPointerHeld;
        private bool _didTriggerInspect;
        private bool _pointerCanceledByDrag;
        private float _pointerHoldElapsed;
        private Vector2 _pointerDownScreenPos;

        public SpellSO BoundSpell => _boundSpell;
        public int EffectiveEnergyCost => _effectiveEnergyCost;
        public int EffectiveMaxCooldownTurns => _effectiveMaxCooldownTurns;
        public float ConfiguredWidth => Mathf.Max(MinimumTouchTargetSizePx, targetWidthPx);
        public float ConfiguredHeight => Mathf.Max(MinimumTouchTargetSizePx, targetHeightPx);

        public event Action<SpellSO> OnSpellTapped;
        public event Action<SpellSO, int, int> OnSpellInspectStarted;
        public event Action OnSpellInspectEnded;

        private void Awake()
        {
            ApplyLayoutElementMinimums();
            ConfigureRadialOverlay();
        }

        private void Start()
        {
            EnforceMinimumTouchTarget();
        }

        private void OnDisable()
        {
            _isPointerHeld = false;
            _didTriggerInspect = false;
            _pointerCanceledByDrag = false;
            _pointerHoldElapsed = 0f;
        }

        private void OnValidate()
        {
            targetWidthPx = Mathf.Max(MinimumTouchTargetSizePx, targetWidthPx);
            targetHeightPx = Mathf.Max(MinimumTouchTargetSizePx, targetHeightPx);
            ApplyLayoutElementMinimums();
            ConfigureRadialOverlay();
        }

        private void Update()
        {
            if (!_isPointerHeld || _didTriggerInspect || _pointerCanceledByDrag || _boundSpell == null)
            {
                return;
            }

            _pointerHoldElapsed += Time.unscaledDeltaTime;
            if (_pointerHoldElapsed >= holdInspectThresholdSeconds)
            {
                _didTriggerInspect = true;
                OnSpellInspectStarted?.Invoke(_boundSpell, _remainingCooldownTurns, _currentEnergy);
            }
        }

        public void Bind(SpellSO spell)
        {
            _boundSpell = spell;
            _lastReadyDot = -1;
            ResetVisualCaches();
            EnforceMinimumTouchTarget();
            ConfigureRadialOverlay();

            if (spell == null)
            {
                _effectiveEnergyCost = 0;
                _effectiveMaxCooldownTurns = 0;
                if (radialCooldownOverlay != null)
                {
                    radialCooldownOverlay.fillAmount = 0f;
                    radialCooldownOverlay.enabled = false;
                }

                if (cooldownCounterText != null)
                {
                    cooldownCounterText.enabled = false;
                }

                if (stateBadgeText != null)
                {
                    stateBadgeText.enabled = false;
                }

                if (readyIndicatorImage != null)
                {
                    readyIndicatorImage.enabled = false;
                }

                if (cooldownClockBadgeImage != null)
                {
                    cooldownClockBadgeImage.enabled = false;
                }

                if (selectedHighlightImage != null)
                {
                    selectedHighlightImage.enabled = false;
                }

                gameObject.SetActive(false);
                return;
            }

            if (readyIndicatorImage != null)
            {
                readyIndicatorImage.enabled = false;
            }

            if (cooldownClockBadgeImage != null)
            {
                cooldownClockBadgeImage.enabled = spell.CooldownTurns > 0;
            }

            _effectiveEnergyCost = spell.EnergyCost;
            _effectiveMaxCooldownTurns = spell.CooldownTurns;
            _currentEnergy = int.MaxValue;
            gameObject.SetActive(true);

            if (cooldownCounterText != null)
            {
                if (!cooldownCounterText.gameObject.activeSelf)
                {
                    cooldownCounterText.gameObject.SetActive(true);
                }
                cooldownCounterText.enabled = false;
            }

            if (stateBadgeText != null)
            {
                stateBadgeText.enabled = false;
            }

            Color cardAccent = ResolveCardElementColor(spell);
            if (accentBarImage != null)
            {
                accentBarImage.color = cardAccent;
            }

            if (cardBorderImage != null)
            {
                cardBorderImage.color = cardAccent;
            }

            if (spellNameText != null)
            {
                spellNameText.text = spell.DisplayName;
                spellNameText.color = Color.white;
            }

            UpdateCostAndCooldownLabel(spell.EnergyCost, spell.CooldownTurns, lowEnergy: false);

            if (spellIconImage != null)
            {
                spellIconImage.sprite = spell.Icon;
                spellIconImage.preserveAspect = true;
                spellIconImage.color = spell.Icon != null ? Color.white : cardAccent;
            }
        }

        private static Color ResolveCardElementColor(SpellSO spell)
        {
            if (spell == null)
            {
                return new Color(148f / 255f, 163f / 255f, 184f / 255f, 1f);
            }

            string id = spell.SpellId;
            if (!string.IsNullOrEmpty(id))
            {
                if (string.Equals(id, "AQUA_IMPACT", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(id, "BLIZZARD", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(id, "QUICK_FREEZE", StringComparison.OrdinalIgnoreCase))
                {
                    return new Color(56f / 255f, 189f / 255f, 248f / 255f, 1f); // #38BDF8 Cyan/Ice-blue
                }
                if (string.Equals(id, "AURORA_BEAM", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(id, "FROZEN_WOOD", StringComparison.OrdinalIgnoreCase))
                {
                    return new Color(45f / 255f, 212f / 255f, 191f / 255f, 1f); // #2DD4BF Emerald/Teal
                }
                if (string.Equals(id, "FROZEN_HEAT", StringComparison.OrdinalIgnoreCase))
                {
                    return new Color(168f / 255f, 85f / 255f, 247f / 255f, 1f); // #A855F7 Violet/Magenta
                }
                if (string.Equals(id, "STEAM", StringComparison.OrdinalIgnoreCase))
                {
                    return new Color(148f / 255f, 163f / 255f, 184f / 255f, 1f); // #94A3B8 Silver-slate
                }
            }

            return spell.AccentColor;
        }

        public void SetSelectedHighlight(bool selected)
        {
            if (selectedHighlightImage != null && selectedHighlightImage.enabled != selected)
            {
                selectedHighlightImage.enabled = selected;
            }
        }

        public void RefreshState(bool canCast, int remainingCooldownTurns, int currentActorEnergy)
        {
            int fallbackMaxCd = _boundSpell != null ? _boundSpell.CooldownTurns : 0;
            int fallbackCost = _boundSpell != null ? _boundSpell.EnergyCost : 0;
            RefreshState(
                canCast,
                remainingCooldownTurns,
                0f,
                fallbackCost,
                fallbackMaxCd,
                fallbackMaxCd * 1.5f,
                currentActorEnergy,
                CombatPacingMode.TurnBased);
        }

        public void RefreshState(
            bool canCast,
            int remainingCooldownTurns,
            float remainingCooldownSeconds,
            int effectiveEnergyCost,
            int effectiveMaxCooldownTurns,
            float effectiveMaxCooldownSeconds,
            int currentActorEnergy,
            CombatPacingMode pacingMode)
        {
            _isInteractable = canCast;
            _remainingCooldownTurns = Mathf.Max(0, remainingCooldownTurns);
            _effectiveEnergyCost = Mathf.Max(0, effectiveEnergyCost);
            _effectiveMaxCooldownTurns = Mathf.Max(0, effectiveMaxCooldownTurns);
            _currentEnergy = currentActorEnergy;

            bool lowEnergy = _currentEnergy < _effectiveEnergyCost;
            int lowEnergyFlag = lowEnergy ? 1 : 0;
            bool costOrCdChanged = _effectiveEnergyCost != _lastCost || _effectiveMaxCooldownTurns != _lastMaxCd;
            if (costOrCdChanged)
            {
                UpdateCostAndCooldownLabel(_effectiveEnergyCost, _effectiveMaxCooldownTurns, lowEnergy);
            }
            else if (_lastLowEnergy != lowEnergyFlag)
            {
                UpdateCostAndCooldownColor(_effectiveEnergyCost, _effectiveMaxCooldownTurns, lowEnergy);
            }
            _lastLowEnergy = lowEnergyFlag;

            bool onCooldown = pacingMode == CombatPacingMode.RealTime
                ? remainingCooldownSeconds > 0.01f
                : _remainingCooldownTurns > 0;
            int cooldownTenths = !onCooldown
                ? 0
                : (pacingMode == CombatPacingMode.RealTime
                    ? Mathf.Max(1, Mathf.RoundToInt(remainingCooldownSeconds * 10f))
                    : _remainingCooldownTurns);

            bool cooldownChanged = !_hasCooldownCache ||
                                   _lastOnCooldown != onCooldown ||
                                   _lastCooldownTenths != cooldownTenths ||
                                   _lastPacingMode != pacingMode ||
                                   costOrCdChanged;

            if (cooldownChanged)
            {
                _hasCooldownCache = true;
                _lastOnCooldown = onCooldown;
                _lastCooldownTenths = cooldownTenths;
                _lastPacingMode = pacingMode;

                if (radialCooldownOverlay != null)
                {
                    if (onCooldown && _boundSpell != null)
                    {
                        float fill = pacingMode == CombatPacingMode.RealTime
                            ? Mathf.Clamp01(remainingCooldownSeconds / Mathf.Max(0.1f, effectiveMaxCooldownSeconds))
                            : Mathf.Clamp01((float)_remainingCooldownTurns / Mathf.Max(1, _effectiveMaxCooldownTurns));
                        if (!radialCooldownOverlay.enabled)
                        {
                            radialCooldownOverlay.enabled = true;
                        }
                        radialCooldownOverlay.fillAmount = fill;
                    }
                    else
                    {
                        radialCooldownOverlay.fillAmount = 0f;
                        if (radialCooldownOverlay.enabled)
                        {
                            radialCooldownOverlay.enabled = false;
                        }
                    }
                }

                if (cooldownCounterText != null)
                {
                    if (!cooldownCounterText.gameObject.activeSelf)
                    {
                        cooldownCounterText.gameObject.SetActive(true);
                    }

                    if (cooldownCounterText.enabled != onCooldown)
                    {
                        cooldownCounterText.enabled = onCooldown;
                    }

                    if (onCooldown)
                    {
                        if (pacingMode == CombatPacingMode.RealTime)
                        {
                            cooldownCounterText.SetText("{0:0.0}s", cooldownTenths * 0.1f);
                        }
                        else
                        {
                            cooldownCounterText.SetText("{0}", _remainingCooldownTurns);
                        }
                    }
                }
            }

            int stateCue = canCast ? 0 : (onCooldown ? 1 : (lowEnergy ? 2 : 0));
            if (stateBadgeText != null && _lastStateCue != stateCue)
            {
                _lastStateCue = stateCue;
                if (stateCue == 0)
                {
                    stateBadgeText.enabled = false;
                }
                else
                {
                    stateBadgeText.enabled = true;
                    stateBadgeText.text = stateCue == 1 ? "ON CD" : "LOW EN";
                    stateBadgeText.color = stateCue == 1 ? onCooldownCueColor : lowEnergyCueColor;
                }
            }

            int readyFlag = canCast ? 1 : 0;
            if (readyIndicatorImage != null && _lastReadyDot != readyFlag)
            {
                _lastReadyDot = readyFlag;
                readyIndicatorImage.enabled = canCast;
            }

            int canCastFlag = canCast ? 1 : 0;
            if (_lastCanCast != canCastFlag)
            {
                _lastCanCast = canCastFlag;

                if (backgroundImage != null)
                {
                    backgroundImage.color = canCast ? affordableColor : unavailableColor;
                }

                if (buttonCanvasGroup != null)
                {
                    buttonCanvasGroup.alpha = canCast ? 1f : 0.6f;
                }
            }
        }

        private void ResetVisualCaches()
        {
            _lastCost = -1;
            _lastMaxCd = -1;
            _lastCooldownTenths = -1;
            _lastCanCast = -1;
            _lastStateCue = -1;
            _lastLowEnergy = -1;
            _hasCooldownCache = false;
            _lastOnCooldown = false;
            _lastPacingMode = (CombatPacingMode)(-1);
        }

        private void UpdateCostAndCooldownLabel(int cost, int maxCdTurns, bool lowEnergy)
        {
            if (energyCostText == null || _boundSpell == null)
            {
                return;
            }

            _lastCost = cost;
            _lastMaxCd = maxCdTurns;
            _lastLowEnergy = lowEnergy ? 1 : 0;

            if (cost > 0 && maxCdTurns > 0)
            {
                energyCostText.SetText("{0} EN • {1}t CD", (float)cost, (float)maxCdTurns);
            }
            else if (cost > 0)
            {
                energyCostText.SetText("{0} EN", cost);
            }
            else if (maxCdTurns > 0)
            {
                energyCostText.SetText("FREE • {0}t CD", maxCdTurns);
            }
            else
            {
                energyCostText.text = "FREE";
            }

            UpdateCostAndCooldownColor(cost, maxCdTurns, lowEnergy);
        }

        private void UpdateCostAndCooldownColor(int cost, int maxCdTurns, bool lowEnergy)
        {
            if (energyCostText == null || _boundSpell == null)
            {
                return;
            }

            if (lowEnergy)
            {
                energyCostText.color = lowEnergyCueColor;
            }
            else if (cost < _boundSpell.EnergyCost)
            {
                energyCostText.color = new Color(0.45f, 0.96f, 0.58f, 1f);
            }
            else if (maxCdTurns > _boundSpell.CooldownTurns)
            {
                energyCostText.color = new Color(0.62f, 0.85f, 1f, 1f);
            }
            else
            {
                energyCostText.color = new Color(138f / 255f, 155f / 255f, 168f / 255f, 1f); // #8A9BA8 muted slate subtext
            }
        }

        public void EnforceMinimumTouchTarget()
        {
            ApplyLayoutElementMinimums();

            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_rectTransform != null)
            {
                float w = ConfiguredWidth;
                float h = ConfiguredHeight;
                Vector2 size = _rectTransform.sizeDelta;
                if (size.x < w || size.y < h)
                {
                    _rectTransform.sizeDelta = new Vector2(Mathf.Max(size.x, w), Mathf.Max(size.y, h));
                }
            }
        }

        private void ApplyLayoutElementMinimums()
        {
            if (_layoutElement == null)
            {
                _layoutElement = GetComponent<LayoutElement>();
            }

            if (_layoutElement != null)
            {
                float w = ConfiguredWidth;
                float h = ConfiguredHeight;
                _layoutElement.minWidth = w;
                _layoutElement.minHeight = h;
                _layoutElement.preferredWidth = w;
                _layoutElement.preferredHeight = h;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_boundSpell == null)
            {
                return;
            }

            _isPointerHeld = true;
            _didTriggerInspect = false;
            _pointerCanceledByDrag = false;
            _pointerHoldElapsed = 0f;
            _pointerDownScreenPos = eventData != null ? eventData.position : Vector2.zero;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            CancelHoldIfNeeded(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            EndInspectIfActive();
            _isPointerHeld = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPointerHeld)
            {
                return;
            }

            _isPointerHeld = false;

            if (eventData != null &&
                Vector2.Distance(eventData.position, _pointerDownScreenPos) > dragCancelDistancePx)
            {
                _pointerCanceledByDrag = true;
            }

            if (_didTriggerInspect)
            {
                EndInspectIfActive();
                return;
            }

            if (!_pointerCanceledByDrag && _isInteractable && _boundSpell != null)
            {
                OnSpellTapped?.Invoke(_boundSpell);
            }
        }

        public bool SimulateTap()
        {
            if (!_isInteractable || _boundSpell == null)
            {
                return false;
            }

            OnSpellTapped?.Invoke(_boundSpell);
            return true;
        }

        public void SimulateHoldInspect(bool active)
        {
            if (active && _boundSpell != null)
            {
                _didTriggerInspect = true;
                OnSpellInspectStarted?.Invoke(_boundSpell, _remainingCooldownTurns, _currentEnergy);
            }
            else
            {
                EndInspectIfActive();
            }
        }

        private void CancelHoldIfNeeded(PointerEventData eventData)
        {
            if (!_isPointerHeld)
            {
                return;
            }

            if (eventData == null ||
                Vector2.Distance(eventData.position, _pointerDownScreenPos) >= dragCancelDistancePx)
            {
                _pointerCanceledByDrag = true;
                EndInspectIfActive();
            }
        }

        private void EndInspectIfActive()
        {
            if (_didTriggerInspect)
            {
                _didTriggerInspect = false;
                OnSpellInspectEnded?.Invoke();
            }
        }

        private void ConfigureRadialOverlay()
        {
            if (radialCooldownOverlay == null)
            {
                return;
            }

            radialCooldownOverlay.type = Image.Type.Filled;
            radialCooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            radialCooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            radialCooldownOverlay.fillClockwise = false;
            radialCooldownOverlay.raycastTarget = false;
        }
    }
}

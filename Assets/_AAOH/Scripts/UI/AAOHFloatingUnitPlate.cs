using AAOH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Compact world-anchored overhead combatant plate (name + HP bar) projected cleanly
    /// onto screen space above AR/Tabletop fighter anchors without boxing in the 3D arena.
    /// Zero per-frame string allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHFloatingUnitPlate : MonoBehaviour
    {
        [Header("World Tracking")]
        [SerializeField] private Transform targetAnchor = null;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.95f, 0f);
        [SerializeField] private Camera targetCamera = null;
        [SerializeField] private Vector2 anchoredFallbackPosition = new Vector2(-180f, 120f);
        [SerializeField] private Vector2 screenMarginPx = new Vector2(110f, 160f);

        [Header("Plate UI")]
        [SerializeField] private CanvasGroup canvasGroup = null;
        [SerializeField] private TMP_Text unitNameText = null;
        [SerializeField] private Image healthFillImage = null;
        [SerializeField] private SmoothHpBar smoothHpBar = null;

        private RectTransform _selfRect;
        private RectTransform _parentRect;
        private Canvas _rootCanvas;
        private int _lastHp = -1;
        private int _lastMaxHp = -1;
        private string _lastName;
        private bool _isPlateActive = true;

        private void Awake()
        {
            _selfRect = GetComponent<RectTransform>();
            _parentRect = transform.parent as RectTransform;
            _rootCanvas = GetComponentInParent<Canvas>();
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }
        }

        private void LateUpdate()
        {
            if (!_isPlateActive || targetAnchor == null || _selfRect == null)
            {
                return;
            }

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera == null || !targetAnchor.gameObject.activeInHierarchy)
            {
                SetAlpha(0f);
                return;
            }

            if (_parentRect == null)
            {
                _parentRect = transform.parent as RectTransform;
            }

            float anchorScaleY = Mathf.Max(0.25f, targetAnchor.lossyScale.y);
            Vector3 scaledOffset = new Vector3(worldOffset.x, worldOffset.y * anchorScaleY, worldOffset.z);

            if (ProjectWorldToParent(
                    targetAnchor.position + scaledOffset,
                    targetCamera,
                    _parentRect,
                    _rootCanvas,
                    screenMarginPx,
                    out Vector2 localPos))
            {
                SetAlpha(1f);
                _selfRect.anchoredPosition = localPos;
            }
            else
            {
                SetAlpha(0f);
            }
        }

        public void SetTargets(Transform anchor, Camera cam, Vector3 offset)
        {
            targetAnchor = anchor;
            targetCamera = cam;
            worldOffset = offset;
        }

        public void SetPlateVisible(bool visible)
        {
            _isPlateActive = visible;
            SetAlpha(visible ? 1f : 0f);
        }

        public void RefreshUnit(CombatantState combatant, string fallbackTitle)
        {
            RefreshUnit(combatant, fallbackTitle, immediateHp: smoothHpBar == null);
        }

        public void RefreshUnit(CombatantState combatant, string fallbackTitle, bool immediateHp)
        {
            if (combatant == null)
            {
                SetPlateVisible(false);
                return;
            }

            _isPlateActive = true;
            if (unitNameText != null)
            {
                string resolvedName = !string.IsNullOrEmpty(combatant.DisplayName)
                    ? combatant.DisplayName
                    : fallbackTitle;
                if (!string.Equals(_lastName, resolvedName, System.StringComparison.Ordinal))
                {
                    _lastName = resolvedName;
                    unitNameText.text = resolvedName;
                }
            }

            int hp = Mathf.Max(0, combatant.CurrentHealth);
            int maxHp = Mathf.Max(1, combatant.MaxHealth);
            if (hp != _lastHp || maxHp != _lastMaxHp)
            {
                _lastHp = hp;
                _lastMaxHp = maxHp;
                if (smoothHpBar != null)
                {
                    if (immediateHp)
                    {
                        smoothHpBar.InitializeImmediate(hp, maxHp);
                    }
                    else
                    {
                        smoothHpBar.AnimateTo(hp, maxHp);
                    }
                }
                else if (healthFillImage != null)
                {
                    healthFillImage.fillAmount = Mathf.Clamp01((float)hp / maxHp);
                }
            }

            if (targetAnchor == null && _selfRect != null)
            {
                _selfRect.anchoredPosition = anchoredFallbackPosition;
                SetAlpha(1f);
            }
        }

        public void RefreshUnitMetadataOnly(CombatantState combatant, string fallbackTitle)
        {
            if (combatant == null)
            {
                SetPlateVisible(false);
                return;
            }

            _isPlateActive = true;
            if (unitNameText != null)
            {
                string resolvedName = !string.IsNullOrEmpty(combatant.DisplayName)
                    ? combatant.DisplayName
                    : fallbackTitle;
                if (!string.Equals(_lastName, resolvedName, System.StringComparison.Ordinal))
                {
                    _lastName = resolvedName;
                    unitNameText.text = resolvedName;
                }
            }

            if (targetAnchor == null && _selfRect != null)
            {
                _selfRect.anchoredPosition = anchoredFallbackPosition;
                SetAlpha(1f);
            }
        }

        public void AnimateHpTo(int targetHp, int maxHp, System.Action onComplete = null)
        {
            _lastHp = Mathf.Max(0, targetHp);
            _lastMaxHp = Mathf.Max(1, maxHp);
            if (smoothHpBar != null)
            {
                smoothHpBar.AnimateTo(_lastHp, _lastMaxHp, onComplete);
            }
            else
            {
                if (healthFillImage != null)
                {
                    healthFillImage.fillAmount = Mathf.Clamp01((float)_lastHp / _lastMaxHp);
                }
                onComplete?.Invoke();
            }
        }

        public void SnapHpTo(int targetHp, int maxHp)
        {
            _lastHp = Mathf.Max(0, targetHp);
            _lastMaxHp = Mathf.Max(1, maxHp);
            if (smoothHpBar != null)
            {
                smoothHpBar.InitializeImmediate(_lastHp, _lastMaxHp);
            }
            else if (healthFillImage != null)
            {
                healthFillImage.fillAmount = Mathf.Clamp01((float)_lastHp / _lastMaxHp);
            }
        }

        public static bool ProjectWorldToParent(
            Vector3 worldPos,
            Camera cam,
            RectTransform parentRect,
            Canvas canvas,
            Vector2 edgeMarginPx,
            out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (cam == null || parentRect == null)
            {
                return false;
            }

            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.05f)
            {
                return false;
            }

            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPos, uiCamera, out localPoint))
            {
                return false;
            }

            Rect rect = parentRect.rect;
            float minX = rect.xMin + edgeMarginPx.x;
            float maxX = rect.xMax - edgeMarginPx.x;
            float minY = rect.yMin + edgeMarginPx.y;
            float maxY = rect.yMax - edgeMarginPx.y;
            if (minX <= maxX)
            {
                localPoint.x = Mathf.Clamp(localPoint.x, minX, maxX);
            }
            if (minY <= maxY)
            {
                localPoint.y = Mathf.Clamp(localPoint.y, minY, maxY);
            }

            return true;
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null && !Mathf.Approximately(canvasGroup.alpha, alpha))
            {
                canvasGroup.alpha = alpha;
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Adapts key AR HUD zones, centered Settings/Pause modals, Guild showcase strip,
    /// and horizontal Spell Docks cleanly across portrait phones, landscape phones, tablets,
    /// and desktop screens on rect dimension changes (zero per-frame Update polling).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class AAOHFantasyResponsiveLayout : MonoBehaviour
    {
        [Header("Tracked Rects")]
        [SerializeField] private RectTransform rootRect = null;
        [SerializeField] private RectTransform topHudStrip = null;
        [SerializeField] private RectTransform setupTopBarRect = null;
        [SerializeField] private RectTransform setupSettingsModalRect = null;
        [SerializeField] private RectTransform battleSettingsModalRect = null;
        [SerializeField] private RectTransform leaveConfirmModalRect = null;
        [SerializeField] private RectTransform quickSetupNavBarRect = null;
        [SerializeField] private RectTransform setupSpellDockRect = null;
        [SerializeField] private RectTransform bottomSpellDockRect = null;
        [SerializeField] private RectTransform bottomBattleLogRect = null;
        [SerializeField] private RectTransform setupDetailCardRect = null;
        [SerializeField] private RectTransform tooltipDetailCardRect = null;
        [SerializeField] private HorizontalLayoutGroup spellTrackLayout = null;
        [SerializeField] private HorizontalLayoutGroup previewTrackLayout = null;

        [Header("Aspect-Adaptive Dock & Modal Proportions")]
        [SerializeField] private float portraitDockHeight = 252f;
        [SerializeField] private float landscapeDockHeight = 204f;

        private Vector2 _lastSize = new Vector2(-1f, -1f);

        private void Awake()
        {
            if (rootRect == null)
            {
                rootRect = GetComponent<RectTransform>();
            }
            ApplyResponsiveMetrics(force: true);
        }

        private void OnEnable()
        {
            ApplyResponsiveMetrics(force: true);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            ApplyResponsiveMetrics(force: false);
        }

        public void ApplyResponsiveMetrics(bool force = false)
        {
            if (rootRect == null)
            {
                rootRect = GetComponent<RectTransform>();
            }

            Vector2 currentSize = rootRect != null ? rootRect.rect.size : new Vector2(Screen.width, Screen.height);
            if (rootRect != null &&
                rootRect.anchorMin == Vector2.zero &&
                rootRect.anchorMax == Vector2.one &&
                rootRect.sizeDelta.x >= 300f &&
                rootRect.sizeDelta.y >= 300f)
            {
                currentSize = rootRect.sizeDelta;
            }
            if (currentSize.x <= 1f || currentSize.y <= 1f)
            {
                currentSize = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            }

            if (!force &&
                Mathf.Approximately(currentSize.x, _lastSize.x) &&
                Mathf.Approximately(currentSize.y, _lastSize.y))
            {
                return;
            }

            _lastSize = currentSize;
            float aspect = currentSize.x / Mathf.Max(1f, currentSize.y);
            bool isLandscape = aspect >= 1.0f;

            float topHeight = isLandscape ? 110f : 132f;
            if (topHudStrip != null)
            {
                topHudStrip.sizeDelta = new Vector2(topHudStrip.sizeDelta.x, topHeight);
            }
            if (setupTopBarRect != null)
            {
                setupTopBarRect.sizeDelta = new Vector2(setupTopBarRect.sizeDelta.x, topHeight);
            }

            float dockHeight = isLandscape ? landscapeDockHeight : portraitDockHeight;
            float dockMarginX = isLandscape ? Mathf.Clamp(currentSize.x * 0.06f, 24f, 140f) : 14f;

            ApplyDockRect(bottomSpellDockRect, dockMarginX, 12f, dockHeight);
            ApplyDockRect(bottomBattleLogRect, dockMarginX, 12f, dockHeight);
            ApplyDockRect(setupSpellDockRect, dockMarginX, 12f, dockHeight);

            float quickBarHeight = isLandscape ? 82f : 94f;
            float quickBarBottom = 12f + dockHeight + 10f;
            if (quickSetupNavBarRect != null)
            {
                quickSetupNavBarRect.offsetMin = new Vector2(dockMarginX, quickBarBottom);
                quickSetupNavBarRect.offsetMax = new Vector2(-dockMarginX, quickBarBottom + quickBarHeight);
            }

            // Centered Settings / Pause Modals cover middle of screen cleanly without touching top bar or bottom dock
            float modalWidth = isLandscape
                ? Mathf.Min(1380f, currentSize.x * 0.84f)
                : Mathf.Min(980f, currentSize.x - 32f);
            float maxSafeModalHeight = Mathf.Max(420f, currentSize.y - topHeight - dockHeight - 54f);
            float modalHeight = isLandscape
                ? Mathf.Min(760f, maxSafeModalHeight)
                : Mathf.Min(1180f, maxSafeModalHeight);

            float centerOffsetY = (topHeight - dockHeight) * -0.15f;
            if (setupSettingsModalRect != null)
            {
                setupSettingsModalRect.sizeDelta = new Vector2(modalWidth, modalHeight);
                setupSettingsModalRect.anchoredPosition = new Vector2(0f, centerOffsetY);
            }

            float battleModalWidth = isLandscape
                ? Mathf.Min(1140f, currentSize.x * 0.80f)
                : Mathf.Min(940f, currentSize.x - 36f);
            float battleModalHeight = isLandscape
                ? Mathf.Min(640f, maxSafeModalHeight)
                : Mathf.Min(780f, maxSafeModalHeight);
            if (battleSettingsModalRect != null)
            {
                battleSettingsModalRect.sizeDelta = new Vector2(battleModalWidth, battleModalHeight);
                battleSettingsModalRect.anchoredPosition = new Vector2(0f, centerOffsetY);
            }

            float leaveModalWidth = isLandscape
                ? Mathf.Min(580f, currentSize.x * 0.56f)
                : Mathf.Min(680f, currentSize.x - 48f);
            float leaveModalHeight = isLandscape ? 320f : 350f;
            if (leaveConfirmModalRect != null)
            {
                leaveConfirmModalRect.sizeDelta = new Vector2(leaveModalWidth, leaveModalHeight);
                leaveConfirmModalRect.anchoredPosition = new Vector2(0f, centerOffsetY);
            }

            // Selected spell card floats cleanly above quick nav strip without clipping
            float detailWidth = isLandscape ? Mathf.Min(450f, currentSize.x * 0.42f) : Mathf.Min(460f, currentSize.x - 48f);
            float detailHeight = isLandscape ? 320f : 360f;
            float detailBottom = quickBarBottom + quickBarHeight + 16f;
            if (setupDetailCardRect != null)
            {
                setupDetailCardRect.sizeDelta = new Vector2(detailWidth, detailHeight);
                setupDetailCardRect.anchoredPosition = new Vector2(0f, detailBottom);
            }

            if (tooltipDetailCardRect != null)
            {
                tooltipDetailCardRect.sizeDelta = new Vector2(detailWidth, detailHeight + 24f);
                tooltipDetailCardRect.anchoredPosition = new Vector2(0f, 12f + dockHeight + 18f);
            }

            float spacing = isLandscape ? 16f : 12f;
            if (spellTrackLayout != null)
            {
                spellTrackLayout.spacing = spacing;
            }
            if (previewTrackLayout != null)
            {
                previewTrackLayout.spacing = spacing;
            }
        }

        private static void ApplyDockRect(RectTransform rt, float sideMargin, float bottom, float height)
        {
            if (rt == null)
            {
                return;
            }

            rt.offsetMin = new Vector2(sideMargin, bottom);
            rt.offsetMax = new Vector2(-sideMargin, bottom + height);
        }
    }
}

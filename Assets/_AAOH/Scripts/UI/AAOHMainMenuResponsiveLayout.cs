using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Adapts the Main Menu dock (4-across landscape bar vs 2x2 mobile portrait grid),
    /// top badge, and modal panels (Character Build / Options) to any mobile or desktop aspect ratio.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AAOHMainMenuResponsiveLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform safeAreaRect = null;
        [SerializeField] private RectTransform homeDockRect = null;
        [SerializeField] private GridLayoutGroup homeButtonGrid = null;
        [SerializeField] private RectTransform characterBuildModalRect = null;
        [SerializeField] private RectTransform optionsModalRect = null;
        [SerializeField] private RectTransform wizardPreviewPanelRect = null;

        private Vector2 _lastSize = new Vector2(-1f, -1f);

        private void Awake()
        {
            ApplyMetrics(force: true);
        }

        private void OnEnable()
        {
            ApplyMetrics(force: true);
        }

        private void LateUpdate()
        {
            ApplyMetrics(force: false);
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyMetrics(force: true);
        }

        public void ApplyMetrics(bool force)
        {
            RectTransform rt = safeAreaRect != null ? safeAreaRect : transform as RectTransform;
            if (rt == null)
            {
                return;
            }

            Vector2 sz = rt.rect.size;
            if (sz.x < 100f || sz.y < 100f)
            {
                sz = new Vector2(Screen.width, Screen.height);
            }

            if (!force &&
                Mathf.Abs(sz.x - _lastSize.x) < 1f &&
                Mathf.Abs(sz.y - _lastSize.y) < 1f)
            {
                return;
            }

            _lastSize = sz;
            bool portrait = sz.y > sz.x * 1.05f;

            // 1. 4-Option Home Dock (4x1 Landscape vs 2x2 Portrait)
            if (homeDockRect != null && homeButtonGrid != null)
            {
                float availW = Mathf.Max(320f, sz.x - 48f);
                if (portrait)
                {
                    float cellW = Mathf.Clamp((availW - 40f) * 0.5f, 180f, 380f);
                    float cellH = Mathf.Clamp(sz.y * 0.068f, 82f, 108f);
                    float spacing = 14f;
                    homeButtonGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    homeButtonGrid.constraintCount = 2;
                    homeButtonGrid.cellSize = new Vector2(cellW, cellH);
                    homeButtonGrid.spacing = new Vector2(spacing, spacing);
                    homeDockRect.sizeDelta = new Vector2(cellW * 2f + spacing + 36f, cellH * 2f + spacing + 32f);
                    homeDockRect.anchoredPosition = new Vector2(0f, 24f);
                }
                else
                {
                    float spacing = 14f;
                    float maxDockW = Mathf.Min(1160f, availW);
                    float cellW = Mathf.Clamp((maxDockW - 36f - spacing * 3f) / 4f, 180f, 276f);
                    float cellH = Mathf.Clamp(sz.y * 0.11f, 78f, 102f);
                    homeButtonGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    homeButtonGrid.constraintCount = 4;
                    homeButtonGrid.cellSize = new Vector2(cellW, cellH);
                    homeButtonGrid.spacing = new Vector2(spacing, spacing);
                    homeDockRect.sizeDelta = new Vector2(cellW * 4f + spacing * 3f + 36f, cellH + 30f);
                    homeDockRect.anchoredPosition = new Vector2(0f, 20f);
                }
            }

            // 2. Character Build Modal
            if (characterBuildModalRect != null)
            {
                float mw = portrait ? Mathf.Clamp(sz.x * 0.94f, 540f, 920f) : Mathf.Clamp(sz.x * 0.86f, 900f, 1240f);
                float mh = portrait ? Mathf.Clamp(sz.y * 0.80f, 760f, 1140f) : Mathf.Clamp(sz.y * 0.84f, 540f, 740f);
                characterBuildModalRect.sizeDelta = new Vector2(mw, mh);
            }

            // 3. Options Modal
            if (optionsModalRect != null)
            {
                float ow = portrait ? Mathf.Clamp(sz.x * 0.90f, 520f, 820f) : Mathf.Clamp(sz.x * 0.62f, 680f, 880f);
                float oh = portrait ? Mathf.Clamp(sz.y * 0.56f, 540f, 780f) : Mathf.Clamp(sz.y * 0.72f, 480f, 640f);
                optionsModalRect.sizeDelta = new Vector2(ow, oh);
            }

            // 4. Portrait vs Landscape preview column width hint inside Character Build
            if (wizardPreviewPanelRect != null)
            {
                if (wizardPreviewPanelRect.TryGetComponent(out LayoutElement le))
                {
                    le.minWidth = portrait ? 225f : 285f;
                    le.preferredWidth = portrait ? 245f : 310f;
                }
            }
        }
    }
}

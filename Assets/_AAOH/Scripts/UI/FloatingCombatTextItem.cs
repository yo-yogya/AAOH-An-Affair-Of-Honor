using TMPro;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Pooled floating combat text element animated via anchoredPosition and CanvasGroup alpha
    /// (never modifying LayoutGroup properties).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FloatingCombatTextItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text labelText = null;
        [SerializeField] private float riseDistancePx = 95f;
        [SerializeField] private float lifetimeSeconds = 0.95f;

        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private Vector2 _startAnchoredPos;
        private float _elapsed;

        public bool IsFinished => _elapsed >= lifetimeSeconds;

        private void Awake()
        {
            EnsureComponents();
        }

        public void Show(string text, Color color, Vector2 startAnchoredPos, float scale = 1f)
        {
            EnsureComponents();

            _startAnchoredPos = startAnchoredPos;
            _elapsed = 0f;

            _rectTransform.anchoredPosition = startAnchoredPos;
            _rectTransform.localScale = new Vector3(scale, scale, 1f);
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = false;

            if (labelText != null)
            {
                labelText.raycastTarget = false;
                labelText.text = text;
                labelText.color = color;
            }

            gameObject.SetActive(true);
        }

        public bool Step(float deltaTime)
        {
            _elapsed += deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, lifetimeSeconds));

            // Ease-out upward float and smooth fade in final 45%
            float eased = 1f - ((1f - t) * (1f - t));
            _rectTransform.anchoredPosition = _startAnchoredPos + new Vector2(0f, riseDistancePx * eased);
            _canvasGroup.alpha = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);

            return _elapsed >= lifetimeSeconds;
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void EnsureComponents()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
            }
        }
    }
}

using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Constrains a RectTransform inside Screen.safeArea for notched mobile displays,
    /// reacting cleanly to orientation and resolution changes with zero per-frame allocation.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [Header("Safe Area Edges")]
        [SerializeField] private bool conformLeft = true;
        [SerializeField] private bool conformRight = true;
        [SerializeField] private bool conformTop = true;
        [SerializeField] private bool conformBottom = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;
        private ScreenOrientation _lastOrientation = ScreenOrientation.AutoRotation;
        private bool _isApplying;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(force: true);
        }

        private void Start()
        {
            ApplySafeArea(force: true);
        }

        private void OnEnable()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }
            ApplySafeArea(force: false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }
            ApplySafeArea(force: false);
        }

        public void ApplySafeArea(bool force = false)
        {
            if (_isApplying || _rectTransform == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            ScreenOrientation orientation = Screen.orientation;

            if (!force &&
                safeArea == _lastSafeArea &&
                screenSize == _lastScreenSize &&
                orientation == _lastOrientation)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreenSize = screenSize;
            _lastOrientation = orientation;

            _isApplying = true;
            try
            {
                Vector2 anchorMin = safeArea.position;
                Vector2 anchorMax = safeArea.position + safeArea.size;

                anchorMin.x = conformLeft ? anchorMin.x / screenSize.x : 0f;
                anchorMin.y = conformBottom ? anchorMin.y / screenSize.y : 0f;
                anchorMax.x = conformRight ? anchorMax.x / screenSize.x : 1f;
                anchorMax.y = conformTop ? anchorMax.y / screenSize.y : 1f;

                anchorMin.x = Mathf.Clamp01(anchorMin.x);
                anchorMin.y = Mathf.Clamp01(anchorMin.y);
                anchorMax.x = Mathf.Clamp01(anchorMax.x);
                anchorMax.y = Mathf.Clamp01(anchorMax.y);

                _rectTransform.anchorMin = anchorMin;
                _rectTransform.anchorMax = anchorMax;
                _rectTransform.offsetMin = Vector2.zero;
                _rectTransform.offsetMax = Vector2.zero;
            }
            finally
            {
                _isApplying = false;
            }
        }
    }
}

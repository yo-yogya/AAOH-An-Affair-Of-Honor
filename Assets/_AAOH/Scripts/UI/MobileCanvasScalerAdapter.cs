using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Keeps CanvasScaler anchored to a 1080x1920 reference resolution while smoothly
    /// adapting Match Width/Height between mobile portrait and landscape orientations.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class MobileCanvasScalerAdapter : MonoBehaviour
    {
        [Header("Reference Resolution")]
        [SerializeField] private Vector2 portraitReferenceResolution = new Vector2(1080f, 1920f);
        [Range(0f, 1f)] [SerializeField] private float portraitMatch = 0.25f;
        [Range(0f, 1f)] [SerializeField] private float landscapeMatch = 0.50f;

        private CanvasScaler _scaler;
        private int _lastWidth = -1;
        private int _lastHeight = -1;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            UpdateScaler(force: true);
        }

        private void Start()
        {
            UpdateScaler(force: true);
        }

        private void OnEnable()
        {
            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            UpdateScaler(force: true);
        }

        private void OnValidate()
        {
            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            UpdateScaler(force: true);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            UpdateScaler(force: false);
        }

        public void UpdateScaler(bool force = false)
        {
            if (_scaler == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            if (!force && Screen.width == _lastWidth && Screen.height == _lastHeight)
            {
                return;
            }

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = portraitReferenceResolution;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            bool isLandscape = Screen.width > Screen.height;
            _scaler.matchWidthOrHeight = isLandscape ? landscapeMatch : portraitMatch;
        }
    }
}

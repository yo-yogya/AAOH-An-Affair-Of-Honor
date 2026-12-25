using AAOH.Data;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// First-person screen-edge vignette flash and AR-safe arena micro-recoil when opponent
    /// spells strike the player. Respects BattleHitFxCoordinator.IsEffectiveReduceFlashingActive
    /// and never fights AR camera tracking by keeping all spatial impulse on arenaRoot via delta cancellation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerImpactFeedbackUI : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private BattleHitFxCoordinator hitFxCoordinator = null;
        [SerializeField] private Transform arenaRoot = null;

        [Header("Vignette Settings")]
        [SerializeField] private int overlaySortingOrder = 9;
        [Min(0.08f)] [SerializeField] private float vignetteDuration = 0.34f;
        [Min(0.08f)] [SerializeField] private float critVignetteDuration = 0.44f;
        [Range(0.1f, 0.9f)] [SerializeField] private float maxVignetteAlpha = 0.62f;
        [Range(0.1f, 0.9f)] [SerializeField] private float shieldBlockVignetteAlpha = 0.44f;
        [Range(0.05f, 0.5f)] [SerializeField] private float reduceFlashingMaxAlpha = 0.24f;

        [Header("Micro-Recoil Settings (AR-Safe Delta on ArenaRoot)")]
        [Min(0.05f)] [SerializeField] private float recoilDuration = 0.22f;
        [Min(0f)] [SerializeField] private float maxRecoilMeters = 0.030f;
        [Min(0f)] [SerializeField] private float critRecoilMultiplier = 1.45f;

        private Canvas _overlayCanvas;
        private CanvasGroup _canvasGroup;
        private RawImage _vignetteImage;
        private Texture2D _vignetteTexture;

        private bool _initialized;
        private float _vignetteElapsed;
        private float _vignetteActiveDuration;
        private float _vignettePeakAlpha;
        private Color _vignetteBaseColor = new Color(1f, 0.32f, 0.16f, 1f);

        private float _recoilElapsed;
        private float _recoilActiveDuration;
        private float _recoilAmplitudeMeters;
        private bool _heavyImpact;
        private Color _impactColor;
        private float _recoilSeedPhase;
        private Vector3 _lastAppliedRecoilWorld;

        public bool IsVignetteActive => _vignetteActiveDuration > 0f && _vignetteElapsed < _vignetteActiveDuration;
        public float CurrentVignetteAlpha => _vignetteImage != null && _vignetteImage.enabled ? _vignetteImage.color.a : 0f;
        public Vector3 CurrentRecoilOffsetWorld => _lastAppliedRecoilWorld;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void LateUpdate()
        {
            StepFeedback(Time.unscaledDeltaTime);
        }

        public void StepFeedback(float unscaledDeltaTime)
        {
            UpdateVignette(unscaledDeltaTime);
            UpdateRecoil(unscaledDeltaTime);
        }

        private void OnDisable()
        {
            ClearImmediate();
        }

        private void OnDestroy()
        {
            ClearImmediate();
            if (_vignetteTexture != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_vignetteTexture);
                }
                else
                {
                    DestroyImmediate(_vignetteTexture);
                }

                _vignetteTexture = null;
            }
        }

        public void ConfigureReferences(BattleHitFxCoordinator coordinator, Transform arenaRootTransform)
        {
            if (coordinator != null)
            {
                hitFxCoordinator = coordinator;
            }

            if (arenaRootTransform != null)
            {
                ResetRecoilOffsetImmediate();
                arenaRoot = arenaRootTransform;
            }
        }

        /// <summary>
        /// Triggers elemental edge vignette and optional arena recoil when the player takes damage
        /// or absorbs an incoming spell hit with a shield.
        /// </summary>
        public void PlayPlayerImpact(SpellSO spell, int damageAmount, int shieldAbsorbed, bool isCritical, bool suppressRecoil = false, bool heavy = false)
        {
            if (damageAmount <= 0 && shieldAbsorbed <= 0)
            {
                return;
            }

            EnsureInitialized();

            bool reduceFlashing = IsReduceFlashingActive();
            bool fullShieldBlock = damageAmount <= 0 && shieldAbsorbed > 0;

            _vignetteBaseColor = ResolveElementVignetteColor(spell, fullShieldBlock);
            _impactColor = _vignetteBaseColor;
            _heavyImpact = heavy && !reduceFlashing && !fullShieldBlock;
            _vignetteElapsed = 0f;
            _vignetteActiveDuration = (isCritical || _heavyImpact) && !reduceFlashing ? critVignetteDuration : vignetteDuration;

            float targetAlpha = fullShieldBlock
                ? shieldBlockVignetteAlpha
                : isCritical
                    ? Mathf.Min(0.82f, maxVignetteAlpha * 1.24f)
                    : maxVignetteAlpha;

            if (reduceFlashing)
            {
                targetAlpha = Mathf.Min(targetAlpha, reduceFlashingMaxAlpha);
            }

            _vignettePeakAlpha = Mathf.Clamp01(targetAlpha);

            if (!reduceFlashing && !suppressRecoil && maxRecoilMeters > 0f)
            {
                _recoilElapsed = 0f;
                _recoilActiveDuration = (isCritical || _heavyImpact) ? recoilDuration * 1.18f : recoilDuration;
                float mult = fullShieldBlock ? 0.55f : ((isCritical || _heavyImpact) ? critRecoilMultiplier : 1f);
                _recoilAmplitudeMeters = maxRecoilMeters * mult;
                _recoilSeedPhase = (_recoilSeedPhase + 1.37f) % 6.28318f;
            }
            else
            {
                _recoilElapsed = 0f;
                _recoilActiveDuration = 0f;
                _recoilAmplitudeMeters = 0f;
                ResetRecoilOffsetImmediate();
            }

            ApplyVignetteAlpha(_vignettePeakAlpha);
        }

        public void ClearImmediate()
        {
            _vignetteElapsed = 0f;
            _vignetteActiveDuration = 0f;
            _vignettePeakAlpha = 0f;

            _recoilElapsed = 0f;
            _recoilActiveDuration = 0f;
            _recoilAmplitudeMeters = 0f;

            if (_vignetteImage != null)
            {
                Color c = _vignetteBaseColor;
                c.a = 0f;
                _vignetteImage.color = c;
                _vignetteImage.enabled = false;
            }

            ResetRecoilOffsetImmediate();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            if (hitFxCoordinator == null)
            {
                TryGetComponent(out hitFxCoordinator);
                if (hitFxCoordinator == null)
                {
                    hitFxCoordinator = FindAnyObjectByType<BattleHitFxCoordinator>();
                }
            }

            if (arenaRoot == null)
            {
                GameObject foundArena = GameObject.Find("ArenaRoot");
                if (foundArena != null)
                {
                    arenaRoot = foundArena.transform;
                }
            }

            Transform existing = transform.Find("PlayerImpactVignetteCanvas");
            GameObject canvasGo = existing != null ? existing.gameObject : new GameObject("PlayerImpactVignetteCanvas");
            if (existing == null)
            {
                canvasGo.transform.SetParent(transform, false);
            }

            _overlayCanvas = canvasGo.GetComponent<Canvas>();
            if (_overlayCanvas == null)
            {
                _overlayCanvas = canvasGo.AddComponent<Canvas>();
            }
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.overrideSorting = true;
            _overlayCanvas.sortingOrder = overlaySortingOrder;
            _overlayCanvas.pixelPerfect = false;

            _canvasGroup = canvasGo.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            }
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.ignoreParentGroups = true;

            Transform imgChild = canvasGo.transform.Find("VignetteOverlay");
            GameObject imgGo = imgChild != null ? imgChild.gameObject : new GameObject("VignetteOverlay");
            if (imgChild == null)
            {
                imgGo.transform.SetParent(canvasGo.transform, false);
            }

            var rt = imgGo.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = imgGo.AddComponent<RectTransform>();
            }
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _vignetteImage = imgGo.GetComponent<RawImage>();
            if (_vignetteImage == null)
            {
                _vignetteImage = imgGo.AddComponent<RawImage>();
            }
            _vignetteImage.raycastTarget = false;
            _vignetteTexture = BuildVignetteTexture();
            _vignetteImage.texture = _vignetteTexture;
            _vignetteImage.color = new Color(1f, 0.32f, 0.16f, 0f);
            _vignetteImage.enabled = false;

            _initialized = true;
        }

        private void UpdateVignette(float deltaTime)
        {
            if (_vignetteActiveDuration <= 0f)
            {
                return;
            }

            _vignetteElapsed += Mathf.Max(0f, deltaTime);
            float t = Mathf.Clamp01(_vignetteElapsed / _vignetteActiveDuration);
            if (t >= 1f)
            {
                _vignetteActiveDuration = 0f;
                ApplyVignetteAlpha(0f);
                return;
            }

            // PlayPlayerImpact already set peak alpha. Do not dip and flash again.
            float envelope = 1f - Mathf.SmoothStep(0f, 1f, t);

            if (_heavyImpact)
            {
                var inverse = new Color(1-_impactColor.r, 1-_impactColor.g, 1-_impactColor.b);
                _vignetteBaseColor = Color.Lerp(inverse, _impactColor, Mathf.SmoothStep(0, 1, _vignetteElapsed/.14f));
            }
            ApplyVignetteAlpha(_vignettePeakAlpha * envelope);
        }

        private void UpdateRecoil(float deltaTime)
        {
            if (_recoilActiveDuration <= 0f || arenaRoot == null)
            {
                return;
            }

            _recoilElapsed += Mathf.Max(0f, deltaTime);
            float t = Mathf.Clamp01(_recoilElapsed / _recoilActiveDuration);
            if (t >= 1f)
            {
                _recoilActiveDuration = 0f;
                ResetRecoilOffsetImmediate();
                return;
            }

            float decay = 1f - t;
            decay *= decay;

            // One impulse with a damped return. Both ends of the curve rest at zero.
            float impulse = Mathf.Sin(t * Mathf.PI) * _recoilAmplitudeMeters * decay;
            float lateral = Mathf.Sin(t * 6f + _recoilSeedPhase) * impulse * .45f;
            float depthPush = -impulse;
            float vertical = Mathf.Cos(t * 4f) * impulse * .33f;

            if (_heavyImpact)
                lateral += Mathf.Sin(_recoilElapsed*69) * _recoilAmplitudeMeters * decay;
            Vector3 desiredDelta = new Vector3(lateral, vertical, depthPush);
            arenaRoot.position = (arenaRoot.position - _lastAppliedRecoilWorld) + desiredDelta;
            _lastAppliedRecoilWorld = desiredDelta;
        }

        private void ResetRecoilOffsetImmediate()
        {
            if (arenaRoot != null && _lastAppliedRecoilWorld.sqrMagnitude > 0f)
            {
                arenaRoot.position -= _lastAppliedRecoilWorld;
            }

            _lastAppliedRecoilWorld = Vector3.zero;
        }

        private void ApplyVignetteAlpha(float alpha)
        {
            if (_vignetteImage == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(alpha);
            Color c = _vignetteBaseColor;
            c.a = clamped;
            _vignetteImage.color = c;
            _vignetteImage.enabled = clamped > 0.002f;
        }

        private bool IsReduceFlashingActive()
        {
            return hitFxCoordinator != null && hitFxCoordinator.IsEffectiveReduceFlashingActive;
        }

        private static Color ResolveElementVignetteColor(SpellSO spell, bool fullShieldBlock)
        {
            if (fullShieldBlock)
            {
                return new Color(0.32f, 0.86f, 1.00f, 1f);
            }

            if (spell == null)
            {
                return new Color(0.95f, 0.28f, 0.22f, 1f);
            }

            CombatElement element = CombatConfigSO.NormalizeElement(spell.PrimaryElement);
            switch (element)
            {
                case CombatElement.Fire:
                case CombatElement.Earth:
                    return new Color(1.00f, 0.32f, 0.12f, 1f);
                case CombatElement.Water:
                case CombatElement.Ice:
                    return new Color(0.24f, 0.74f, 1.00f, 1f);
                case CombatElement.Electric:
                case CombatElement.Wind:
                    return new Color(0.76f, 0.42f, 1.00f, 1f);
                case CombatElement.Light:
                case CombatElement.Grass:
                    return new Color(1.00f, 0.84f, 0.36f, 1f);
                case CombatElement.Dark:
                    return new Color(0.68f, 0.16f, 0.86f, 1f);
                default:
                {
                    Color accent = spell.AccentColor;
                    if (accent.maxColorComponent > 0.15f)
                    {
                        accent.a = 1f;
                        return accent;
                    }
                    return new Color(0.95f, 0.28f, 0.22f, 1f);
                }
            }
        }

        private static Texture2D BuildVignetteTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = "PlayerImpactVignetteTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float box = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float edgeMetric = Mathf.Max(radial, box * 0.94f);

                    // Clear center window (<= 0.48) ramps smoothly to dense perimeter flash near screen frame.
                    float raw = Mathf.Clamp01((edgeMetric - 0.48f) / 0.52f);
                    float alpha = Mathf.Pow(raw, 1.75f);
                    byte aByte = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }
    }
}

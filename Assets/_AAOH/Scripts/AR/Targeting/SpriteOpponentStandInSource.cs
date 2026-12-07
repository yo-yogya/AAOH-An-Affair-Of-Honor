using UnityEngine;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Temporary sprite-based opponent representation that publishes spatial bounds
    /// matching the sprite silhouette. Replace or disable this source later when a
    /// real-time person detector (e.g., RealTimePersonDetectionBridge) is active.
    /// </summary>
    [ExecuteAlways]
    public sealed class SpriteOpponentStandInSource : OpponentTrackingSourceBehaviour
    {
        private const string VisualChildName = "SpriteStandInVisual";
        private const string BundledSpriteResourcePath = "AAOH/TempOpponentWizard";
        private const int SilhouetteWidthPx = 128;
        private const int SilhouetteHeightPx = 256;
        private const float DefaultHeightMeters = 1.75f;

        private static Sprite _cachedDefaultSprite;
        private static Sprite _cachedBundledWizardSprite;

        [Header("Sprite Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer = null;
        [Tooltip("Temporary opponent sprite marking the hitbox. Auto-loads AAOH/TempOpponentWizard when unassigned.")]
        [SerializeField] private Sprite customSprite = null;
        [SerializeField] private Color tintColor = Color.white;
        [SerializeField] private bool billboardYOnlyToCamera = true;
        [SerializeField] private Camera targetCamera = null;

        [Header("Hitbox Sizing")]
        [SerializeField] private bool syncBoundsFromSprite = true;
        [SerializeField] private Vector2 boundsPadding = new Vector2(0.06f, 0.04f);
        [Min(0.1f)] [SerializeField] private float hitboxDepthMeters = 0.45f;
        [SerializeField] private Vector3 fallbackHitboxSize = new Vector3(0.75f, 1.75f, 0.45f);
        [SerializeField] private Vector3 fallbackLocalCenterOffset = new Vector3(0f, 0.875f, 0f);

        [Header("Preview Motion (Optional Testing)")]
        [SerializeField] private bool enableIdleBob = false;
        [Min(0f)] [SerializeField] private float idleBobAmplitude = 0.03f;
        [Min(0f)] [SerializeField] private float idleBobSpeed = 2.0f;

        private Vector3 _baseVisualLocalPos;
        private bool _hasCapturedBaseVisualPos;
        private Vector3 _externalLocalOffset;
        private bool _isFaintPlaying;
        private float _faintElapsed;
        private float _faintDuration = 0.45f;
        private float _faintDropMeters = 0.40f;

        public override string SourceId => "SPRITE_STAND_IN";
        public override bool IsRealTimePersonDetector => false;
        public SpriteRenderer SpriteRenderer => spriteRenderer;

        public void SetExternalVisualOffsetLocal(Vector3 localOffset)
        {
            _externalLocalOffset = localOffset;
            if (spriteRenderer != null && _hasCapturedBaseVisualPos)
            {
                spriteRenderer.transform.localPosition = _baseVisualLocalPos + _externalLocalOffset;
            }
        }

        public void PlayFaintVisual(float durationSeconds = 0.45f)
        {
            _isFaintPlaying = true;
            _faintElapsed = 0f;
            _faintDuration = Mathf.Max(0.15f, durationSeconds);
        }

        public void ResetFaintVisual()
        {
            _isFaintPlaying = false;
            _faintElapsed = 0f;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = tintColor;
                if (_hasCapturedBaseVisualPos)
                {
                    spriteRenderer.transform.localPosition = _baseVisualLocalPos + _externalLocalOffset;
                }
            }
        }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            EnsureSpriteVisual();
            RefreshAndPublishFrame();
        }

        private void OnEnable()
        {
            EnsureSpriteVisual();
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            RefreshAndPublishFrame();
        }

        private void OnDisable()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }
        }

        private void OnValidate()
        {
            if (spriteRenderer != null)
            {
                ApplyVisualAppearance();
                RefreshAndPublishFrame();
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                if (transform.hasChanged || (spriteRenderer != null && spriteRenderer.transform.hasChanged))
                {
                    RefreshAndPublishFrame();
                    transform.hasChanged = false;
                    if (spriteRenderer != null)
                    {
                        spriteRenderer.transform.hasChanged = false;
                    }
                }
                return;
            }

            UpdateVisualPresentation();
            RefreshAndPublishFrame();
        }

        public override void SetSourceActive(bool active)
        {
            base.SetSourceActive(active);
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = active;
            }
        }

        /// <summary>
        /// Assigns a custom temporary sprite at runtime and immediately updates hitbox dimensions.
        /// </summary>
        public void SetCustomSprite(Sprite sprite)
        {
            customSprite = sprite;
            EnsureSpriteVisual();
            RefreshAndPublishFrame();
        }

        /// <summary>
        /// Assigns the camera used for optional Y-axis billboarding.
        /// </summary>
        public void SetCamera(Camera cam)
        {
            targetCamera = cam;
        }

        public void EnsureSpriteVisual()
        {
            if (spriteRenderer == null)
            {
                Transform child = transform.Find(VisualChildName);
                if (child == null)
                {
                    var go = new GameObject(VisualChildName);
                    child = go.transform;
                    child.SetParent(transform, false);
                }

                spriteRenderer = child.GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    spriteRenderer = child.gameObject.AddComponent<SpriteRenderer>();
                }
            }

            if (!_hasCapturedBaseVisualPos && spriteRenderer != null)
            {
                _baseVisualLocalPos = spriteRenderer.transform.localPosition;
                _hasCapturedBaseVisualPos = true;
            }

            ApplyVisualAppearance();
        }

        private void ApplyVisualAppearance()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.sprite = ResolveActiveSprite();
            spriteRenderer.color = tintColor;
        }

        private Sprite ResolveActiveSprite()
        {
            if (customSprite != null)
            {
                return customSprite;
            }

            if (_cachedBundledWizardSprite == null)
            {
                _cachedBundledWizardSprite = Resources.Load<Sprite>(BundledSpriteResourcePath);
            }

            return _cachedBundledWizardSprite != null
                ? _cachedBundledWizardSprite
                : GetOrCreateDefaultSilhouetteSprite();
        }

        private void UpdateVisualPresentation()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            Vector3 faintOffset = Vector3.zero;
            if (_isFaintPlaying && Application.isPlaying)
            {
                _faintElapsed = Mathf.Min(_faintDuration, _faintElapsed + Time.deltaTime);
                float t = Mathf.Clamp01(_faintElapsed / Mathf.Max(0.05f, _faintDuration));
                faintOffset = new Vector3(0f, -_faintDropMeters * t, 0f);
                Color col = tintColor;
                col.a = Mathf.Lerp(tintColor.a, 0.18f, t);
                spriteRenderer.color = col;
            }

            if (enableIdleBob && Application.isPlaying && !_isFaintPlaying)
            {
                float offsetY = Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmplitude;
                spriteRenderer.transform.localPosition = _baseVisualLocalPos + _externalLocalOffset + new Vector3(0f, offsetY, 0f);
            }
            else if (_hasCapturedBaseVisualPos)
            {
                spriteRenderer.transform.localPosition = _baseVisualLocalPos + _externalLocalOffset + faintOffset;
            }

            if (billboardYOnlyToCamera)
            {
                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }

                if (targetCamera != null)
                {
                    Vector3 toCamera = targetCamera.transform.position - spriteRenderer.transform.position;
                    toCamera.y = 0f;
                    if (toCamera.sqrMagnitude > 0.0001f)
                    {
                        // Unity SpriteRenderer renders its un-mirrored front on -Z, so point +Z away from the camera.
                        spriteRenderer.transform.rotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
                    }
                }
            }
        }

        private void RefreshAndPublishFrame()
        {
            Vector3 centerOffset = fallbackLocalCenterOffset;
            Vector3 hitboxSize = fallbackHitboxSize;

            if (syncBoundsFromSprite && spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Bounds spriteBounds = spriteRenderer.sprite.bounds;
                Vector3 visualScale = spriteRenderer.transform.localScale;
                Vector3 absScale = new Vector3(
                    Mathf.Abs(visualScale.x),
                    Mathf.Abs(visualScale.y),
                    Mathf.Abs(visualScale.z));

                float width = spriteBounds.size.x * absScale.x + boundsPadding.x;
                float height = spriteBounds.size.y * absScale.y + boundsPadding.y;

                Vector3 scaledCenter = new Vector3(
                    spriteBounds.center.x * visualScale.x,
                    spriteBounds.center.y * visualScale.y,
                    spriteBounds.center.z * visualScale.z);

                centerOffset = spriteRenderer.transform.localPosition + scaledCenter;
                hitboxSize = new Vector3(
                    Mathf.Max(0.15f, width),
                    Mathf.Max(0.25f, height),
                    Mathf.Max(0.10f, hitboxDepthMeters));
            }

            PublishFrame(new OpponentTrackingFrame(
                isTracked: true,
                confidence: 1.0f,
                worldPosition: transform.position,
                worldRotation: transform.rotation,
                localCenterOffset: centerOffset,
                hitboxSize: hitboxSize));
        }

        private static Sprite GetOrCreateDefaultSilhouetteSprite()
        {
            if (_cachedDefaultSprite != null)
            {
                return _cachedDefaultSprite;
            }

            var texture = new Texture2D(SilhouetteWidthPx, SilhouetteHeightPx, TextureFormat.RGBA32, false)
            {
                name = "AAOH_TempOpponentSilhouette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[SilhouetteWidthPx * SilhouetteHeightPx];
            var clear = new Color32(0, 0, 0, 0);
            var bodyFill = new Color32(215, 244, 255, 195);
            var bodyOutline = new Color32(255, 255, 255, 245);
            var coreRing = new Color32(255, 215, 95, 255);

            for (int y = 0; y < SilhouetteHeightPx; y++)
            {
                float ny = (y + 0.5f) / SilhouetteHeightPx; // 0 = feet, 1 = crown
                for (int x = 0; x < SilhouetteWidthPx; x++)
                {
                    float nx = ((x + 0.5f) / SilhouetteWidthPx) * 2f - 1f; // -1..1 centered
                    bool inside = IsInsideHumanoidSilhouette(nx, ny);
                    if (!inside)
                    {
                        pixels[y * SilhouetteWidthPx + x] = clear;
                        continue;
                    }

                    bool isEdge = !IsInsideHumanoidSilhouette(nx - 0.045f, ny) ||
                                  !IsInsideHumanoidSilhouette(nx + 0.045f, ny) ||
                                  !IsInsideHumanoidSilhouette(nx, ny - 0.025f) ||
                                  !IsInsideHumanoidSilhouette(nx, ny + 0.025f);

                    float chestDist = Vector2.Distance(new Vector2(nx, (ny - 0.62f) * 2f), Vector2.zero);
                    bool isChestReticle = chestDist >= 0.08f && chestDist <= 0.13f;

                    if (isChestReticle)
                    {
                        pixels[y * SilhouetteWidthPx + x] = coreRing;
                    }
                    else
                    {
                        pixels[y * SilhouetteWidthPx + x] = isEdge ? bodyOutline : bodyFill;
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            float pixelsPerUnit = SilhouetteHeightPx / DefaultHeightMeters;
            _cachedDefaultSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, SilhouetteWidthPx, SilhouetteHeightPx),
                new Vector2(0.5f, 0f),
                pixelsPerUnit);
            _cachedDefaultSprite.name = "AAOH_TempOpponentSilhouetteSprite";
            return _cachedDefaultSprite;
        }

        private static bool IsInsideHumanoidSilhouette(float nx, float ny)
        {
            if (ny < 0.01f || ny > 0.99f || Mathf.Abs(nx) > 0.98f)
            {
                return false;
            }

            // Head (circle in aspect-corrected space)
            float headDx = nx / 0.21f;
            float headDy = (ny - 0.875f) / 0.095f;
            if (headDx * headDx + headDy * headDy <= 1f)
            {
                return true;
            }

            // Neck
            if (ny >= 0.74f && ny < 0.79f && Mathf.Abs(nx) <= 0.095f)
            {
                return true;
            }

            // Shoulders & Torso
            if (ny >= 0.44f && ny < 0.75f)
            {
                float t = (ny - 0.44f) / 0.31f;
                float halfWidth = Mathf.Lerp(0.24f, 0.40f, t);
                if (ny > 0.70f)
                {
                    float shoulderCurve = (ny - 0.70f) / 0.05f;
                    halfWidth *= Mathf.Lerp(1f, 0.78f, shoulderCurve * shoulderCurve);
                }

                if (Mathf.Abs(nx) <= halfWidth)
                {
                    return true;
                }
            }

            // Arms
            if (ny >= 0.42f && ny < 0.72f)
            {
                float armT = (0.72f - ny) / 0.30f;
                float armCenter = Mathf.Lerp(0.41f, 0.56f, armT);
                if (Mathf.Abs(Mathf.Abs(nx) - armCenter) <= 0.085f)
                {
                    return true;
                }
            }

            // Legs
            if (ny >= 0.02f && ny < 0.45f)
            {
                float legT = (0.45f - ny) / 0.43f;
                float legCenter = Mathf.Lerp(0.14f, 0.20f, legT);
                float legHalfWidth = Mathf.Lerp(0.115f, 0.085f, legT);
                if (Mathf.Abs(Mathf.Abs(nx) - legCenter) <= legHalfWidth)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

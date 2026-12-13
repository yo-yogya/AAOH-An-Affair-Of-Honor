using AAOH.Data;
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
        private const string Wizard3DChildName = "Wizard3DVisualRoot";
        private const string AuraChildName = "GuildAccentAura";
        private const string ShadowChildName = "WizardGroundShadow";
        private const string OpponentRuneChildName = "OpponentArcaneRune";
        private const string BundledSpriteResourcePath = "AAOH/TempOpponentWizard";
        private const string Default3DGuildSlug = "MAGMA";
        private const int SilhouetteWidthPx = 128;
        private const int SilhouetteHeightPx = 256;
        private const int AuraTextureSizePx = 96;
        private const int ShadowTextureSizePx = 64;
        private const float DefaultHeightMeters = 1.75f;
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorShaderId = Shader.PropertyToID("_Color");

        private static Sprite _cachedDefaultSprite;
        private static Sprite _cachedBundledWizardSprite;
        private static Sprite _cachedAuraSprite;
        private static Sprite _cachedGroundShadowSprite;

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

        [Header("Guild Theme (Runtime)")]
        [SerializeField] private bool autoSyncWithOpponentGuild = true;

        [Header("3D Wizard Model")]
        [SerializeField] private bool use3DWizardModel = true;
        [SerializeField] private string default3DGuildSlug = Default3DGuildSlug;

        private Transform _wizard3DRoot;
        private readonly System.Collections.Generic.Dictionary<string, GameObject> _instantiated3DWizards =
            new System.Collections.Generic.Dictionary<string, GameObject>(5, System.StringComparer.OrdinalIgnoreCase);
        private readonly System.Collections.Generic.List<MeshRenderer> _active3DMeshRenderers =
            new System.Collections.Generic.List<MeshRenderer>(4);
        private string _active3DSlug;
        private MaterialPropertyBlock _hitFlashMpb;
        private static readonly int EmissionColorShaderId = Shader.PropertyToID("_EmissionColor");
        private static readonly System.Collections.Generic.Dictionary<string, GameObject> CachedWizard3DPrefabs =
            new System.Collections.Generic.Dictionary<string, GameObject>(5, System.StringComparer.OrdinalIgnoreCase);

        private Vector3 _baseVisualLocalPos;
        private bool _hasCapturedBaseVisualPos;
        private Vector3 _externalLocalOffset;
        private bool _isFaintPlaying;
        private float _faintElapsed;
        private float _faintDuration = 0.45f;
        private float _faintDropMeters = 0.40f;
        private GuildType? _appliedGuildType;
        private GuildColorTheme _activeGuildTheme = GuildColorThemes.DefaultTheme;
        private bool _hasGuildThemeApplied;
        private SpriteRenderer _guildAccentAuraRenderer;
        private SpriteRenderer _groundShadowRenderer;
        private MaterialPropertyBlock _runePropertyBlock;

        public override string SourceId => "SPRITE_STAND_IN";
        public override bool IsRealTimePersonDetector => false;
        public SpriteRenderer SpriteRenderer => spriteRenderer;
        public GuildType? AppliedGuildType => _appliedGuildType;
        public GuildColorTheme ActiveGuildTheme => _activeGuildTheme;
        public Color TintColor => tintColor;
        public Color SecondaryColor => _activeGuildTheme.SecondaryColor;
        public Color AccentColor => _activeGuildTheme.AccentColor;
        public SpriteRenderer GuildAccentAuraRenderer => _guildAccentAuraRenderer;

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
            if (_wizard3DRoot != null)
            {
                _wizard3DRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
                _wizard3DRoot.localScale = Vector3.one;
            }
            ClearHitFlashOn3DModel();
            UpdateGuildAccentAuraVisual(1f);
        }

        public void SetAutoSyncWithOpponentGuild(bool enabled)
        {
            if (autoSyncWithOpponentGuild == enabled)
            {
                return;
            }

            autoSyncWithOpponentGuild = enabled;
            GuildColorThemes.OnOpponentGuildChanged -= HandleSyncedOpponentGuildChanged;
            if (Application.isPlaying && isActiveAndEnabled && autoSyncWithOpponentGuild)
            {
                GuildColorThemes.OnOpponentGuildChanged += HandleSyncedOpponentGuildChanged;
                SyncWithGlobalOpponentGuildIfAvailable();
            }
        }

        /// <summary>
        /// Applies the color theme for a GuildSO (or safe default theme if null/unknown).
        /// </summary>
        public void ApplyGuildTheme(GuildSO guild)
        {
            if (guild == null)
            {
                ApplyGuildTheme(GuildColorThemes.DefaultTheme, null);
                return;
            }

            GuildType? resolvedType = GuildColorThemes.IsDefinedGuildType(guild.GuildType)
                ? guild.GuildType
                : (!string.IsNullOrWhiteSpace(guild.GuildId) && GuildColorThemes.TryParseGuildType(guild.GuildId, out GuildType parsed)
                    ? parsed
                    : guild.GuildType);

            ApplyGuildTheme(GuildColorThemes.GetTheme(guild), resolvedType);
        }

        /// <summary>
        /// Applies the color theme for a GuildType (or safe default theme if null/unknown).
        /// </summary>
        public void ApplyGuildTheme(GuildType? guildType)
        {
            ApplyGuildTheme(GuildColorThemes.GetThemeOrDefault(guildType), guildType);
        }

        /// <summary>
        /// Applies an explicit GuildColorTheme (keeps wizard sprite untinted at Color.white; Secondary -> opponent rune, Accent -> aura glow).
        /// </summary>
        public void ApplyGuildTheme(GuildColorTheme theme, GuildType? guildType = null)
        {
            Color primary = theme.PrimaryColor.a > 0.01f
                ? theme.PrimaryColor
                : new Color(theme.PrimaryColor.r, theme.PrimaryColor.g, theme.PrimaryColor.b, 1f);
            theme = new GuildColorTheme(primary, theme.SecondaryColor, theme.AccentColor);

            _appliedGuildType = guildType;
            _activeGuildTheme = theme;
            _hasGuildThemeApplied = true;
            tintColor = Color.white;

            EnsureSpriteVisual();
            if (spriteRenderer != null && !_isFaintPlaying)
            {
                spriteRenderer.sprite = ResolveActiveSprite();
                spriteRenderer.color = tintColor;
            }

            ApplySecondaryThemeToOpponentRune(theme.SecondaryColor);
            if (Application.isPlaying)
            {
                EnsureGuildAccentAuraVisual();
                UpdateGuildAccentAuraVisual(_isFaintPlaying ? 0.18f : 1f);
                UpdateGuildAccentAuraTransform();
            }
        }

        /// <summary>
        /// Resets the opponent wizard back to the safe default un-tinted theme.
        /// </summary>
        public void ClearGuildTheme()
        {
            _appliedGuildType = null;
            _activeGuildTheme = GuildColorThemes.DefaultTheme;
            _hasGuildThemeApplied = false;
            tintColor = Color.white;

            if (spriteRenderer != null && !_isFaintPlaying)
            {
                spriteRenderer.sprite = ResolveActiveSprite();
                spriteRenderer.color = tintColor;
            }

            ApplySecondaryThemeToOpponentRune(_activeGuildTheme.SecondaryColor);
            if (_guildAccentAuraRenderer != null)
            {
                _guildAccentAuraRenderer.enabled = false;
            }
        }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            EnsureSpriteVisual();
            if (Application.isPlaying && autoSyncWithOpponentGuild)
            {
                SyncWithGlobalOpponentGuildIfAvailable();
            }
            RefreshAndPublishFrame();
        }

        private void OnEnable()
        {
            EnsureSpriteVisual();
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            if (Application.isPlaying && autoSyncWithOpponentGuild)
            {
                GuildColorThemes.OnOpponentGuildChanged -= HandleSyncedOpponentGuildChanged;
                GuildColorThemes.OnOpponentGuildChanged += HandleSyncedOpponentGuildChanged;
                SyncWithGlobalOpponentGuildIfAvailable();
            }

            if (_guildAccentAuraRenderer != null)
            {
                _guildAccentAuraRenderer.enabled = isActiveAndEnabled && _hasGuildThemeApplied;
            }

            if (_groundShadowRenderer != null)
            {
                _groundShadowRenderer.enabled = spriteRenderer != null && spriteRenderer.enabled;
            }
            Update3DWizardVisibility();

            RefreshAndPublishFrame();
        }

        private void OnDisable()
        {
            GuildColorThemes.OnOpponentGuildChanged -= HandleSyncedOpponentGuildChanged;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }
            if (_guildAccentAuraRenderer != null)
            {
                _guildAccentAuraRenderer.enabled = false;
            }
            if (_groundShadowRenderer != null)
            {
                _groundShadowRenderer.enabled = false;
            }
            if (_wizard3DRoot != null)
            {
                _wizard3DRoot.gameObject.SetActive(false);
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.forceRenderingOff = false;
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
            if (_guildAccentAuraRenderer != null)
            {
                _guildAccentAuraRenderer.enabled = active && _hasGuildThemeApplied;
            }
            if (_groundShadowRenderer != null)
            {
                _groundShadowRenderer.enabled = active;
            }
            Update3DWizardVisibility();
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
            EnsureGroundShadowVisual();
        }

        private void ApplyVisualAppearance()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.sprite = ResolveActiveSprite();
            spriteRenderer.color = tintColor;
            Ensure3DWizardVisual();
        }

        private static readonly System.Collections.Generic.Dictionary<GuildType, Sprite> CachedGuildWizardSprites =
            new System.Collections.Generic.Dictionary<GuildType, Sprite>(5);

        private Sprite ResolveActiveSprite()
        {
            if (customSprite != null && !IsDefaultTempWizardSprite(customSprite))
            {
                return customSprite;
            }

            if (_hasGuildThemeApplied && _appliedGuildType.HasValue && GuildColorThemes.IsDefinedGuildType(_appliedGuildType.Value))
            {
                Sprite guildSprite = LoadGuildWizardSprite(_appliedGuildType.Value);
                if (guildSprite != null)
                {
                    return guildSprite;
                }
            }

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

        private static bool IsDefaultTempWizardSprite(Sprite sprite)
        {
            return sprite != null &&
                   string.Equals(sprite.name, "TempOpponentWizard", System.StringComparison.Ordinal);
        }

        private static Sprite LoadGuildWizardSprite(GuildType guildType)
        {
            if (CachedGuildWizardSprites.TryGetValue(guildType, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string resourcePath = $"AAOH/Wizards/Wizard_{GetGuildWizardSlug(guildType)}";
            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded != null)
            {
                CachedGuildWizardSprites[guildType] = loaded;
            }

            return loaded;
        }

        private static string GetGuildWizardSlug(GuildType guildType)
        {
            switch (guildType)
            {
                case GuildType.Aqua: return "AQUA";
                case GuildType.Gambit: return "GAMBIT";
                case GuildType.HolyTrinity: return "HOLY_TRINITY";
                case GuildType.Magma: return "MAGMA";
                case GuildType.Plasma: return "PLASMA";
                default: return string.Empty;
            }
        }

        private void UpdateVisualPresentation()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            Vector3 faintOffset = Vector3.zero;
            float faintAlphaScale = 1f;
            if (_isFaintPlaying && Application.isPlaying)
            {
                _faintElapsed = Mathf.Min(_faintDuration, _faintElapsed + Time.deltaTime);
                float t = Mathf.Clamp01(_faintElapsed / Mathf.Max(0.05f, _faintDuration));
                faintOffset = new Vector3(0f, -_faintDropMeters * t, 0f);
                Color col = tintColor;
                col.a = Mathf.Lerp(tintColor.a, 0.18f, t);
                faintAlphaScale = col.a;
                spriteRenderer.color = col;
                if (_wizard3DRoot != null)
                {
                    _wizard3DRoot.localRotation = Quaternion.Euler(-20f * t, 180f, 0f);
                    _wizard3DRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t);
                }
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

            if (Application.isPlaying && _guildAccentAuraRenderer != null && _guildAccentAuraRenderer.enabled)
            {
                if (_isFaintPlaying)
                {
                    UpdateGuildAccentAuraVisual(faintAlphaScale);
                }
                UpdateGuildAccentAuraTransform();
            }

            UpdateGroundShadowVisual(faintAlphaScale);
            Update3DWizardVisibility();
        }

        /// <summary>
        /// Zero-GC hit-flash & squash hook invoked by BattleHitFxCoordinator so the 3D wizard reacts to impacts.
        /// </summary>
        public void SetExternalHitFlash(bool active, Color flashColor, float flashMix, float squashAmount = 0f)
        {
            if (_wizard3DRoot != null && !_isFaintPlaying)
            {
                float s = Mathf.Clamp01(squashAmount);
                _wizard3DRoot.localScale = s > 0.001f
                    ? new Vector3(1f + s * 0.14f, 1f - s * 0.14f, 1f)
                    : Vector3.one;
            }

            if (!active || flashMix <= 0.01f)
            {
                ClearHitFlashOn3DModel();
                return;
            }

            _hitFlashMpb ??= new MaterialPropertyBlock();
            Color emissive = flashColor * (1.25f * Mathf.Clamp01(flashMix));
            emissive.a = 1f;
            _hitFlashMpb.SetColor(EmissionColorShaderId, emissive);

            for (int i = 0; i < _active3DMeshRenderers.Count; i++)
            {
                MeshRenderer mr = _active3DMeshRenderers[i];
                if (mr != null)
                {
                    mr.SetPropertyBlock(_hitFlashMpb);
                }
            }
        }

        private void ClearHitFlashOn3DModel()
        {
            for (int i = 0; i < _active3DMeshRenderers.Count; i++)
            {
                MeshRenderer mr = _active3DMeshRenderers[i];
                if (mr != null)
                {
                    mr.SetPropertyBlock(null);
                }
            }
        }

        private bool ShouldRender3DForCurrentState()
        {
            if (!use3DWizardModel)
            {
                return false;
            }

            if (customSprite != null &&
                !IsDefaultTempWizardSprite(customSprite) &&
                !customSprite.name.StartsWith("Wizard_", System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string slug = ResolveDesired3DGuildSlug();
            return ResolveWizard3DPrefab(slug) != null;
        }

        private string ResolveDesired3DGuildSlug()
        {
            if (_hasGuildThemeApplied && _appliedGuildType.HasValue && GuildColorThemes.IsDefinedGuildType(_appliedGuildType.Value))
            {
                string slug = GetGuildWizardSlug(_appliedGuildType.Value);
                if (!string.IsNullOrEmpty(slug))
                {
                    return slug;
                }
            }

            return !string.IsNullOrWhiteSpace(default3DGuildSlug)
                ? default3DGuildSlug.Trim().ToUpperInvariant()
                : Default3DGuildSlug;
        }

        private static GameObject ResolveWizard3DPrefab(string slug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                return null;
            }

            if (CachedWizard3DPrefabs.TryGetValue(slug, out GameObject cached) && cached != null)
            {
                return cached;
            }

            GameObject loaded = Resources.Load<GameObject>($"AAOH/Wizards3D/Wizard_{slug}");
            if (loaded != null)
            {
                CachedWizard3DPrefabs[slug] = loaded;
            }

            return loaded;
        }

        private void Ensure3DWizardVisual()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (_wizard3DRoot == null)
            {
                Transform existingRoot = spriteRenderer.transform.Find(Wizard3DChildName);
                if (existingRoot == null)
                {
                    var rootGo = new GameObject(Wizard3DChildName);
                    existingRoot = rootGo.transform;
                    existingRoot.SetParent(spriteRenderer.transform, false);
                }

                _wizard3DRoot = existingRoot;
            }

            _wizard3DRoot.localPosition = Vector3.zero;
            if (!_isFaintPlaying)
            {
                _wizard3DRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
                _wizard3DRoot.localScale = Vector3.one;
            }

            if (!use3DWizardModel ||
                (customSprite != null &&
                 !IsDefaultTempWizardSprite(customSprite) &&
                 !customSprite.name.StartsWith("Wizard_", System.StringComparison.OrdinalIgnoreCase)))
            {
                _wizard3DRoot.gameObject.SetActive(false);
                spriteRenderer.forceRenderingOff = false;
                return;
            }

            string desiredSlug = ResolveDesired3DGuildSlug();
            GameObject prefab = ResolveWizard3DPrefab(desiredSlug);
            if (prefab == null)
            {
                _wizard3DRoot.gameObject.SetActive(false);
                spriteRenderer.forceRenderingOff = false;
                return;
            }

            string targetChildName = $"Wizard_{desiredSlug}";
            if (!string.Equals(_active3DSlug, desiredSlug, System.StringComparison.OrdinalIgnoreCase) ||
                _active3DMeshRenderers.Count == 0)
            {
                if (!_instantiated3DWizards.TryGetValue(desiredSlug, out GameObject instance) || instance == null)
                {
                    Transform existingChild = _wizard3DRoot.Find(targetChildName);
                    if (existingChild != null)
                    {
                        instance = existingChild.gameObject;
                    }
                    else
                    {
                        instance = Instantiate(prefab, _wizard3DRoot, false);
                        instance.name = targetChildName;
                        instance.transform.localPosition = Vector3.zero;
                        instance.transform.localRotation = Quaternion.identity;
                        instance.transform.localScale = Vector3.one;
                    }

                    _instantiated3DWizards[desiredSlug] = instance;
                }

                for (int i = 0; i < _wizard3DRoot.childCount; i++)
                {
                    Transform child = _wizard3DRoot.GetChild(i);
                    bool isTarget = child.gameObject == instance;
                    if (child.gameObject.activeSelf != isTarget)
                    {
                        child.gameObject.SetActive(isTarget);
                    }
                }

                _active3DMeshRenderers.Clear();
                instance.GetComponentsInChildren(true, _active3DMeshRenderers);
                _active3DSlug = desiredSlug;
            }

            Update3DWizardVisibility();
        }

        private void Update3DWizardVisibility()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            bool show3D = use3DWizardModel &&
                          isActiveAndEnabled &&
                          spriteRenderer.enabled &&
                          ShouldRender3DForCurrentState();

            if (_wizard3DRoot != null && _wizard3DRoot.gameObject.activeSelf != show3D)
            {
                _wizard3DRoot.gameObject.SetActive(show3D);
            }

            spriteRenderer.forceRenderingOff = show3D;
        }

        private void HandleSyncedOpponentGuildChanged(GuildType? guildType)
        {
            if (!autoSyncWithOpponentGuild || !Application.isPlaying)
            {
                return;
            }

            if (guildType.HasValue)
            {
                ApplyGuildTheme(guildType);
            }
            else
            {
                ClearGuildTheme();
            }
        }

        private void SyncWithGlobalOpponentGuildIfAvailable()
        {
            if (GuildColorThemes.CurrentOpponentGuild.HasValue)
            {
                ApplyGuildTheme(GuildColorThemes.CurrentOpponentGuild.Value);
            }
            else if (!_hasGuildThemeApplied)
            {
                tintColor = GuildColorThemes.DefaultTheme.PrimaryColor;
                if (spriteRenderer != null && !_isFaintPlaying)
                {
                    spriteRenderer.color = tintColor;
                }
            }
        }

        private void ApplySecondaryThemeToOpponentRune(Color secondaryColor)
        {
            if (transform.parent == null)
            {
                return;
            }

            Transform opponentRune = transform.parent.Find(OpponentRuneChildName);
            if (opponentRune == null || !opponentRune.TryGetComponent(out Renderer runeRenderer))
            {
                return;
            }

            _runePropertyBlock ??= new MaterialPropertyBlock();
            runeRenderer.GetPropertyBlock(_runePropertyBlock);
            Color runeTint = new Color(
                secondaryColor.r,
                secondaryColor.g,
                secondaryColor.b,
                secondaryColor.a < 0.99f ? secondaryColor.a : 0.62f);
            _runePropertyBlock.SetColor(BaseColorShaderId, runeTint);
            _runePropertyBlock.SetColor(LegacyColorShaderId, runeTint);
            runeRenderer.SetPropertyBlock(_runePropertyBlock);
        }

        private void EnsureGuildAccentAuraVisual()
        {
            if (!Application.isPlaying || spriteRenderer == null)
            {
                return;
            }

            if (_guildAccentAuraRenderer == null)
            {
                Transform existing = transform.Find(AuraChildName);
                GameObject auraGo = existing != null ? existing.gameObject : new GameObject(AuraChildName);
                auraGo.transform.SetParent(transform, false);
                _guildAccentAuraRenderer = auraGo.GetComponent<SpriteRenderer>();
                if (_guildAccentAuraRenderer == null)
                {
                    _guildAccentAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
                }
            }

            _guildAccentAuraRenderer.sprite = GetOrCreateAuraSprite();
            _guildAccentAuraRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            _guildAccentAuraRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
            _guildAccentAuraRenderer.enabled = isActiveAndEnabled && _hasGuildThemeApplied;
        }

        private void UpdateGuildAccentAuraVisual(float alphaMultiplier)
        {
            if (_guildAccentAuraRenderer == null)
            {
                return;
            }

            _guildAccentAuraRenderer.enabled = isActiveAndEnabled && _hasGuildThemeApplied && spriteRenderer != null && spriteRenderer.enabled;
            if (!_guildAccentAuraRenderer.enabled)
            {
                return;
            }

            Color accent = _activeGuildTheme.AccentColor;
            float baseAlpha = accent.a < 0.99f ? accent.a : 0.36f;
            accent.a = baseAlpha * Mathf.Clamp01(alphaMultiplier);
            _guildAccentAuraRenderer.color = accent;
        }

        private void UpdateGuildAccentAuraTransform()
        {
            if (_guildAccentAuraRenderer == null || spriteRenderer == null)
            {
                return;
            }

            Transform srTf = spriteRenderer.transform;
            Transform auraTf = _guildAccentAuraRenderer.transform;
            auraTf.position = srTf.TransformPoint(new Vector3(0f, 0.90f, 0.04f));
            auraTf.rotation = srTf.rotation;
            auraTf.localScale = new Vector3(1.55f, 1.95f, 1f);
        }

        private void EnsureGroundShadowVisual()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (_groundShadowRenderer == null)
            {
                Transform existing = transform.Find(ShadowChildName);
                GameObject shadowGo = existing != null ? existing.gameObject : new GameObject(ShadowChildName);
                shadowGo.transform.SetParent(transform, false);
                _groundShadowRenderer = shadowGo.GetComponent<SpriteRenderer>();
                if (_groundShadowRenderer == null)
                {
                    _groundShadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
                }
            }

            _groundShadowRenderer.sprite = GetOrCreateGroundShadowSprite();
            _groundShadowRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            _groundShadowRenderer.sortingOrder = spriteRenderer.sortingOrder - 2;
            _groundShadowRenderer.color = new Color(0f, 0f, 0f, 0.56f);
            _groundShadowRenderer.enabled = isActiveAndEnabled && spriteRenderer.enabled;
            UpdateGroundShadowVisual(1f);
        }

        private void UpdateGroundShadowVisual(float alphaMultiplier)
        {
            if (_groundShadowRenderer == null)
            {
                return;
            }

            _groundShadowRenderer.enabled = isActiveAndEnabled && spriteRenderer != null && spriteRenderer.enabled;
            if (!_groundShadowRenderer.enabled)
            {
                return;
            }

            Transform shadowTf = _groundShadowRenderer.transform;
            shadowTf.localPosition = new Vector3(_externalLocalOffset.x, 0.006f, _externalLocalOffset.z);
            shadowTf.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float shrink = _isFaintPlaying ? Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(_faintElapsed / Mathf.Max(0.05f, _faintDuration))) : 1f;
            shadowTf.localScale = new Vector3(1.14f * shrink, 0.64f * shrink, 1f);
            _groundShadowRenderer.color = new Color(0f, 0f, 0f, 0.56f * Mathf.Clamp01(alphaMultiplier));
        }

        private static Sprite GetOrCreateGroundShadowSprite()
        {
            if (_cachedGroundShadowSprite != null)
            {
                return _cachedGroundShadowSprite;
            }

            var texture = new Texture2D(ShadowTextureSizePx, ShadowTextureSizePx, TextureFormat.RGBA32, false)
            {
                name = "AAOH_WizardGroundShadowTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[ShadowTextureSizePx * ShadowTextureSizePx];
            float invHalf = 2f / ShadowTextureSizePx;
            for (int y = 0; y < ShadowTextureSizePx; y++)
            {
                float ny = (y + 0.5f) * invHalf - 1f;
                for (int x = 0; x < ShadowTextureSizePx; x++)
                {
                    float nx = (x + 0.5f) * invHalf - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float falloff = Mathf.Clamp01(1f - dist);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Pow(falloff, 1.6f) * 235f);
                    pixels[y * ShadowTextureSizePx + x] = new Color32(10, 10, 16, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            _cachedGroundShadowSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, ShadowTextureSizePx, ShadowTextureSizePx),
                new Vector2(0.5f, 0.5f),
                ShadowTextureSizePx);
            _cachedGroundShadowSprite.name = "AAOH_WizardGroundShadowSprite";
            return _cachedGroundShadowSprite;
        }

        private static Sprite GetOrCreateAuraSprite()
        {
            if (_cachedAuraSprite != null)
            {
                return _cachedAuraSprite;
            }

            var texture = new Texture2D(AuraTextureSizePx, AuraTextureSizePx, TextureFormat.RGBA32, false)
            {
                name = "AAOH_GuildAccentAuraTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[AuraTextureSizePx * AuraTextureSizePx];
            float invHalf = 2f / AuraTextureSizePx;
            for (int y = 0; y < AuraTextureSizePx; y++)
            {
                float ny = (y + 0.5f) * invHalf - 1f;
                for (int x = 0; x < AuraTextureSizePx; x++)
                {
                    float nx = (x + 0.5f) * invHalf - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float falloff = Mathf.Clamp01(1f - dist);
                    byte alpha = (byte)Mathf.RoundToInt(falloff * falloff * 255f);
                    pixels[y * AuraTextureSizePx + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            _cachedAuraSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, AuraTextureSizePx, AuraTextureSizePx),
                new Vector2(0.5f, 0.5f),
                AuraTextureSizePx);
            _cachedAuraSprite.name = "AAOH_GuildAccentAuraSprite";
            return _cachedAuraSprite;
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

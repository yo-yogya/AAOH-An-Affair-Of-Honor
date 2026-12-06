using System.Collections.Generic;
using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Controls the camera-aligned pixel backdrop (NORMAL | BANDS | BLACKOUT) behind the 3D Arena platforms,
    /// as well as non-destructive darkening of arena platforms during Heavy Takeover (§6.3, §8).
    /// Restores every property cleanly in RestoreImmediate().
    /// </summary>
    public sealed class HitFxBackdropRenderer
    {
        private struct SavedRendererTint
        {
            public Renderer Renderer;
            public Material OriginalSharedMat;
            public Color OriginalBaseColor;
            public Color OriginalColor;
            public bool HadBaseColor;
            public bool HadColor;
        }

        private static readonly int ModeProp = Shader.PropertyToID("_Mode");
        private static readonly int OpacityProp = Shader.PropertyToID("_Opacity");
        private static readonly int LogicalDimsProp = Shader.PropertyToID("_LogicalDims");
        private static readonly int BandPxProp = Shader.PropertyToID("_BandPx");
        private static readonly int WaveAmpProp = Shader.PropertyToID("_WaveAmpPx");
        private static readonly int WaveHzProp = Shader.PropertyToID("_WaveHz");
        private static readonly int TimeSecProp = Shader.PropertyToID("_TimeSec");
        private static readonly int BandColorAProp = Shader.PropertyToID("_BandColorA");
        private static readonly int BandColorBProp = Shader.PropertyToID("_BandColorB");
        private static readonly int ElementTintProp = Shader.PropertyToID("_ElementTint");
        private static readonly int ElementTintMixProp = Shader.PropertyToID("_ElementTintMix");
        private static readonly int PulseLiftProp = Shader.PropertyToID("_PulseLift");
        private static readonly int BlackoutColorProp = Shader.PropertyToID("_BlackoutColor");
        private static readonly int ScanlineColorProp = Shader.PropertyToID("_ScanlineColor");
        private static readonly int ScanlinePeriodProp = Shader.PropertyToID("_ScanlinePeriod");
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorShaderId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly List<SavedRendererTint> _darkenedRenderers = new List<SavedRendererTint>(32);
        private readonly MaterialPropertyBlock _backdropMpb = new MaterialPropertyBlock();
        private readonly MaterialPropertyBlock _platformMpb = new MaterialPropertyBlock();

        private MeshRenderer _quadRenderer;
        private Material _backdropMaterial;
        private Camera _boundCamera;
        private Transform _arenaRoot;
        private HitFxBackdropMode _currentMode = HitFxBackdropMode.Normal;
        private float _opacity;
        private float _elapsed;
        private float _pulseLift;
        private float _pulseDecayTimer;
        private float _lastPulseTimestamp = -10f;
        private int _pulsesInCurrentSecond;
        private int _pulseSecondBucket = -1;
        private Color _elementTint = Color.white;
        private float _elementTintMix;
        private bool _platformsDarkened;

        public HitFxBackdropMode CurrentMode => _currentMode;
        public float CurrentOpacity => _opacity;
        public bool ArePlatformsDarkened => _platformsDarkened;

        public void Initialize(Camera targetCamera, Transform arenaRoot, Shader backdropShader)
        {
            _boundCamera = targetCamera;
            _arenaRoot = arenaRoot;

            if (_quadRenderer == null && targetCamera != null && backdropShader != null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "AAOH_HitFxBackdropQuad";
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);

                go.transform.SetParent(targetCamera.transform, false);
                _quadRenderer = go.GetComponent<MeshRenderer>();
                _backdropMaterial = new Material(backdropShader) { name = "Mat_AAOH_HitFxBackdrop_Runtime" };
                _quadRenderer.sharedMaterial = _backdropMaterial;
                _quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _quadRenderer.receiveShadows = false;
                _quadRenderer.enabled = false;
            }
        }

        public void SetTargets(Camera targetCamera, Transform arenaRoot)
        {
            if (targetCamera != null && _quadRenderer != null && _quadRenderer.transform.parent != targetCamera.transform)
            {
                _quadRenderer.transform.SetParent(targetCamera.transform, false);
            }
            _boundCamera = targetCamera;
            _arenaRoot = arenaRoot;
        }

        public void ConfigureBands(BattleHitFxConfigSO cfg, HitFxElement element, float opacity)
        {
            if (cfg != null && !cfg.BackdropBandsEnabled)
            {
                SetNormal();
                return;
            }

            _currentMode = HitFxBackdropMode.Bands;
            _opacity = Mathf.Clamp01(opacity);
            SetPlatformsDarkened(false, cfg);

            if (cfg == null)
            {
                _elementTint = Color.white;
                _elementTintMix = 0f;
                return;
            }

            switch (element)
            {
                case HitFxElement.Fire:
                    _elementTint = cfg.FireBackdropTint;
                    _elementTintMix = cfg.BackdropElementTintMix;
                    break;
                case HitFxElement.Water:
                    _elementTint = cfg.WaterBackdropTint;
                    _elementTintMix = cfg.BackdropElementTintMix;
                    break;
                case HitFxElement.Light:
                    _elementTint = cfg.LightBackdropTint;
                    _elementTintMix = cfg.BackdropElementTintMix;
                    break;
                default:
                    _elementTint = Color.white;
                    _elementTintMix = 0f;
                    break;
            }
        }

        public void SetBlackout(BattleHitFxConfigSO cfg)
        {
            _currentMode = HitFxBackdropMode.Blackout;
            _opacity = 1f;
            _pulseLift = 0f;
            SetPlatformsDarkened(true, cfg);
        }

        public void SetNormal()
        {
            _currentMode = HitFxBackdropMode.Normal;
            _opacity = 0f;
            _pulseLift = 0f;
            SetPlatformsDarkened(false, null);
        }

        /// <summary>
        /// Triggers a capped brightness/dip pulse (strictly <= 3 pulses/sec per §12).
        /// </summary>
        public void TriggerPulse(float lift, float durationSeconds, float maxAllowedLift = 0.30f)
        {
            int secBucket = Mathf.FloorToInt(_elapsed);
            if (secBucket != _pulseSecondBucket)
            {
                _pulseSecondBucket = secBucket;
                _pulsesInCurrentSecond = 0;
            }

            if (_pulsesInCurrentSecond >= 3 || (_elapsed - _lastPulseTimestamp) < 0.25f)
            {
                return;
            }

            _pulsesInCurrentSecond++;
            _lastPulseTimestamp = _elapsed;
            _pulseLift = Mathf.Clamp(lift, -0.25f, maxAllowedLift);
            _pulseDecayTimer = Mathf.Max(0.06f, durationSeconds);
        }

        public void TickAndApply(BattleHitFxConfigSO cfg, int logicalW, int logicalH, float dt)
        {
            _elapsed += dt;
            if (_pulseDecayTimer > 0f)
            {
                _pulseDecayTimer -= dt;
                if (_pulseDecayTimer <= 0f)
                {
                    _pulseLift = 0f;
                }
            }

            if (_quadRenderer == null)
            {
                return;
            }

            bool visible = _currentMode != HitFxBackdropMode.Normal && _opacity > 0.001f;
            if (_quadRenderer.enabled != visible)
            {
                _quadRenderer.enabled = visible;
            }

            if (!visible || _boundCamera == null)
            {
                return;
            }

            // Place quad behind arena geometry yet safely inside far clip plane so opaque Arena stays visible on top (Layer 2).
            float dist = Mathf.Clamp(_boundCamera.farClipPlane * 0.80f, _boundCamera.nearClipPlane + 0.5f, 80f);
            float h = _boundCamera.orthographic
                ? _boundCamera.orthographicSize * 2f * 1.15f
                : 2f * dist * Mathf.Tan(_boundCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.15f;
            float w = h * Mathf.Max(0.25f, _boundCamera.aspect);
            _quadRenderer.transform.localPosition = new Vector3(0f, 0f, dist);
            _quadRenderer.transform.localRotation = Quaternion.identity;
            _quadRenderer.transform.localScale = new Vector3(w, h, 1f);

            _quadRenderer.GetPropertyBlock(_backdropMpb);
            _backdropMpb.SetFloat(ModeProp, (float)_currentMode);
            _backdropMpb.SetFloat(OpacityProp, _opacity);
            _backdropMpb.SetVector(LogicalDimsProp, new Vector4(logicalW, logicalH, 0f, 0f));
            _backdropMpb.SetFloat(TimeSecProp, _elapsed);

            if (cfg != null)
            {
                _backdropMpb.SetFloat(BandPxProp, cfg.BackdropBandPx);
                _backdropMpb.SetFloat(WaveAmpProp, cfg.BackdropWaveAmpPx);
                _backdropMpb.SetFloat(WaveHzProp, cfg.BackdropWaveHz);
                _backdropMpb.SetColor(BandColorAProp, cfg.BackdropBandColorA);
                _backdropMpb.SetColor(BandColorBProp, cfg.BackdropBandColorB);
                _backdropMpb.SetColor(ElementTintProp, _elementTint);
                _backdropMpb.SetFloat(ElementTintMixProp, _elementTintMix);
                _backdropMpb.SetFloat(PulseLiftProp, Mathf.Clamp(_pulseLift, -0.25f, cfg.LightBackdropMaxLift));
                _backdropMpb.SetColor(BlackoutColorProp, cfg.BlackoutBackdropColor);
                _backdropMpb.SetColor(ScanlineColorProp, cfg.BlackoutScanlineColor);
                _backdropMpb.SetFloat(ScanlinePeriodProp, cfg.BlackoutScanlinePeriodRows);
            }

            _quadRenderer.SetPropertyBlock(_backdropMpb);
        }

        public void RestoreImmediate()
        {
            _currentMode = HitFxBackdropMode.Normal;
            _opacity = 0f;
            _pulseLift = 0f;
            _pulseDecayTimer = 0f;
            _elapsed = 0f;
            _pulsesInCurrentSecond = 0;
            _pulseSecondBucket = -1;
            SetPlatformsDarkened(false, null);

            if (_quadRenderer != null)
            {
                _quadRenderer.enabled = false;
            }
        }

        public void Dispose()
        {
            RestoreImmediate();
            if (_quadRenderer != null)
            {
                if (Application.isPlaying) Object.Destroy(_quadRenderer.gameObject);
                else Object.DestroyImmediate(_quadRenderer.gameObject);
                _quadRenderer = null;
            }
            if (_backdropMaterial != null)
            {
                if (Application.isPlaying) Object.Destroy(_backdropMaterial);
                else Object.DestroyImmediate(_backdropMaterial);
                _backdropMaterial = null;
            }
        }

        private void SetPlatformsDarkened(bool darken, BattleHitFxConfigSO cfg)
        {
            if (darken == _platformsDarkened)
            {
                return;
            }

            if (!darken)
            {
                for (int i = 0; i < _darkenedRenderers.Count; i++)
                {
                    SavedRendererTint saved = _darkenedRenderers[i];
                    if (saved.Renderer == null) continue;
                    saved.Renderer.GetPropertyBlock(_platformMpb);
                    if (saved.HadBaseColor) _platformMpb.SetColor(BaseColorShaderId, saved.OriginalBaseColor);
                    if (saved.HadColor) _platformMpb.SetColor(ColorShaderId, saved.OriginalColor);
                    saved.Renderer.SetPropertyBlock(null);
                }
                _darkenedRenderers.Clear();
                _platformsDarkened = false;
                return;
            }

            if (_arenaRoot == null || cfg == null)
            {
                return;
            }

            _darkenedRenderers.Clear();
            Renderer[] renderers = _arenaRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is SpriteRenderer) continue;

                // Keep ArcaneFloorRunes subtle or dark-red tinted without modifying shared SO material assets
                string nameLower = r.gameObject.name.ToLowerInvariant();
                bool isRimOrCrystal = nameLower.Contains("rim") || nameLower.Contains("clasp") ||
                                      nameLower.Contains("brazier") || nameLower.Contains("crown") ||
                                      nameLower.Contains("inlay") || nameLower.Contains("rune");
                Color darkColor = isRimOrCrystal ? cfg.BlackoutPlatformRimColor : cfg.BlackoutPlatformColor;

                Material mat = r.sharedMaterial;
                Color origBase = Color.white;
                Color origCol = Color.white;
                bool hasBase = mat != null && mat.HasProperty(BaseColorShaderId);
                bool hasCol = mat != null && mat.HasProperty(ColorShaderId);
                if (hasBase) origBase = mat.GetColor(BaseColorShaderId);
                if (hasCol) origCol = mat.GetColor(ColorShaderId);

                _darkenedRenderers.Add(new SavedRendererTint
                {
                    Renderer = r,
                    OriginalSharedMat = mat,
                    OriginalBaseColor = origBase,
                    OriginalColor = origCol,
                    HadBaseColor = hasBase,
                    HadColor = hasCol
                });

                r.GetPropertyBlock(_platformMpb);
                if (hasBase) _platformMpb.SetColor(BaseColorShaderId, darkColor);
                if (hasCol) _platformMpb.SetColor(ColorShaderId, darkColor);
                if (mat != null && mat.HasProperty(EmissionColorId))
                {
                    _platformMpb.SetColor(EmissionColorId, Color.black);
                }
                r.SetPropertyBlock(_platformMpb);
            }

            _platformsDarkened = true;
        }
    }
}

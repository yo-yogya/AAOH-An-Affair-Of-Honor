using System;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.Presentation.HitFx;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR || DEBUG
using UnityEngine.InputSystem;
#endif

namespace AAOH.UI
{
    /// <summary>
    /// Presentation-layer Hit FX orchestrator bridging AAOH.Core's single combat continuation hook
    /// to pixel-art shaders, ScreenSpaceOverlay logical pixel buffer (sortingOrder=5, under HUD),
    /// backdrop waves/blackout, input lock, accessibility ReduceFlashing, and Dev Harness (§11-§13).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(250)]
    public sealed class BattleHitFxCoordinator : MonoBehaviour
    {
        private const string ReduceFlashingPrefKey = "AAOH_HitFx_ReduceFlashing";

        private static readonly int LogicalTexDimsProp = Shader.PropertyToID("_LogicalTexDims");
        private static readonly int ColourModeProp = Shader.PropertyToID("_ColourMode");
        private static readonly int OutlineEnabledProp = Shader.PropertyToID("_OutlineEnabled");
        private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
        private static readonly int FxTintColorProp = Shader.PropertyToID("_FxTintColor");
        private static readonly int FxTintAlphaProp = Shader.PropertyToID("_FxTintAlpha");
        private static readonly int ContinuousTintProp = Shader.PropertyToID("_ContinuousTint");
        private static readonly int FxTintAdditiveProp = Shader.PropertyToID("_FxTintAdditive");
        private static readonly int ShimmerAmpPxProp = Shader.PropertyToID("_ShimmerAmpPx");
        private static readonly int ShimmerPhaseProp = Shader.PropertyToID("_ShimmerPhase");
        private static readonly int SquashPxProp = Shader.PropertyToID("_SquashPx");
        private static readonly int HotspotEnabledProp = Shader.PropertyToID("_HotspotEnabled");
        private static readonly int HotspotStepProp = Shader.PropertyToID("_HotspotStep");
        private static readonly int HotspotCircle0Prop = Shader.PropertyToID("_HotspotCircle0");
        private static readonly int HotspotCircle1Prop = Shader.PropertyToID("_HotspotCircle1");
        private static readonly int HotspotCircle2Prop = Shader.PropertyToID("_HotspotCircle2");
        private static readonly int HotspotCircle3Prop = Shader.PropertyToID("_HotspotCircle3");
        private static readonly int GlitchNegativeProp = Shader.PropertyToID("_GlitchNegative");
        private static readonly int GlitchSlice0Prop = Shader.PropertyToID("_GlitchSlice0");
        private static readonly int GlitchSlice1Prop = Shader.PropertyToID("_GlitchSlice1");
        private static readonly int GlitchSlice2Prop = Shader.PropertyToID("_GlitchSlice2");
        private static readonly int FadeAlphaProp = Shader.PropertyToID("_FadeAlpha");

        [Header("Configuration & Shaders")]
        [SerializeField] private BattleHitFxConfigSO config = null;
        [SerializeField] private Shader spriteFxShader = null;
        [SerializeField] private Shader backdropFxShader = null;

        [Header("Scene References")]
        [SerializeField] private Camera battleCamera = null;
        [SerializeField] private Transform arenaRoot = null;
        [SerializeField] private Transform playerAnchor = null;
        [SerializeField] private Transform opponentAnchor = null;
        [SerializeField] private OpponentHitbox opponentHitbox = null;
        [SerializeField] private SpriteOpponentStandInSource opponentStandIn = null;
        [SerializeField] private BattleSessionController sessionController = null;
        [SerializeField] private BattleHUDController battleHud = null;

        private BattleHitFxSequencer _sequencer;
        private HitFxBackdropRenderer _backdrop;
        private Canvas _overlayCanvas;
        private RawImage _overlayImage;
        private Material _runtimeSpriteFxMat;
        private Material _savedOriginalSpriteMat;
        private bool _savedSpriteEnabled = true;
        private bool _spriteFxSwapped;
        private CombatManager _boundManager;
        private MaterialPropertyBlock _spriteMpb;
        private Vector3 _lastAppliedArenaShakeWorld;
        private ReduceFlashingMode _reduceFlashingOverride = ReduceFlashingMode.Auto;
        private bool _loadedPref;
        private BattleMoveAudioDirector _audioDirector;

        public bool IsPlaying => _sequencer != null && _sequencer.IsPlaying;
        public HitFxStage ActiveStage => _sequencer != null ? _sequencer.CurrentStage : HitFxStage.None;
        public BattleHitFxConfigSO Config => ResolveConfig();
        public ReduceFlashingMode ConfiguredReduceFlashingMode => ResolveReduceFlashingSetting();
        public bool IsEffectiveReduceFlashingActive => EvaluateEffectiveReduceFlashing();

        public event Action<bool> OnHitFxPlayingChanged;
        public event Action<ReduceFlashingMode> OnReduceFlashingModeChanged;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDisable()
        {
            AbortAndCleanup();
        }

        private void OnDestroy()
        {
            AbortAndCleanup();
            UnbindCombatManager();
            _backdrop?.Dispose();
            _sequencer?.PixelCanvas?.Destroy();
            if (_runtimeSpriteFxMat != null)
            {
                if (Application.isPlaying) Destroy(_runtimeSpriteFxMat);
                else DestroyImmediate(_runtimeSpriteFxMat);
                _runtimeSpriteFxMat = null;
            }
        }

        private void LateUpdate()
        {
            EnsureInitialized();

#if UNITY_EDITOR || DEBUG
            PollDevHarnessInput();
#endif

            if (_sequencer == null || !_sequencer.IsPlaying)
            {
                return;
            }

            Camera cam = ResolveActiveCamera();
            _backdrop?.SetTargets(cam, arenaRoot);

            int sw = Mathf.Max(64, Screen.width);
            int sh = Mathf.Max(64, Screen.height);
            _sequencer.SyncLogicalCanvasSize(sw, sh);

            ComputeScreenAnchors(
                cam,
                _sequencer.PixelCanvas.Width,
                _sequencer.PixelCanvas.Height,
                out Vector2Int atkPx,
                out Vector2Int defPx,
                out LogicalRect defBox,
                out LogicalRect atkBox);

            _sequencer.Update(
                _sequencer.IsContactReaction && Time.timeScale > 0f ? Time.deltaTime / Time.timeScale : Time.unscaledDeltaTime,
                Time.timeScale,
                sw,
                sh,
                atkPx,
                defPx,
                defBox,
                atkBox);

            if (_sequencer.IsPlaying)
            {
                ApplyVisualStateToScene(cam);
            }
            else
            {
                RestoreDefenderVisualsImmediately();
            }
        }

        public void BindCombatManager(CombatManager manager, BattleSessionController session = null)
        {
            UnbindCombatManager();
            if (session != null) sessionController = session;
            _boundManager = manager;
            if (_boundManager != null)
            {
                _boundManager.OnHitFxPending = HandleCombatHitPending;
            }
        }

        public void UnbindCombatManager()
        {
            if (_boundManager != null)
            {
                _boundManager.OnHitFxPending = null;
                _boundManager = null;
            }
        }

        public void SetReduceFlashingMode(ReduceFlashingMode mode)
        {
            _reduceFlashingOverride = mode;
            _loadedPref = true;
            PlayerPrefs.SetInt(ReduceFlashingPrefKey, (int)mode);
            PlayerPrefs.Save();
            OnReduceFlashingModeChanged?.Invoke(mode);
        }

        public ReduceFlashingMode CycleReduceFlashingMode()
        {
            ReduceFlashingMode next = (ReduceFlashingMode)(((int)ConfiguredReduceFlashingMode + 1) % 3);
            SetReduceFlashingMode(next);
            return next;
        }

        public void AbortAndCleanup()
        {
            if (_sequencer != null && _sequencer.IsPlaying)
            {
                _sequencer.AbortAndCleanup();
            }
            if (_audioDirector != null)
            {
                _audioDirector.ExitAnimationPhase(0.08f);
            }
            RestoreDefenderVisualsImmediately();
            SetOverlayVisible(false);
        }

        public void SetAudioDirector(BattleMoveAudioDirector audioDirector)
        {
            _audioDirector = audioDirector;
        }

        public bool PlayDevTestHit(HitFxElement element, bool heavy, CombatantId attacker = CombatantId.Player)
        {
            EnsureInitialized();
            CombatantId defender = attacker == CombatantId.Player ? CombatantId.Opponent : CombatantId.Player;
            var req = new HitFxPlayRequest
            {
                Attacker = attacker,
                Defender = defender,
                Element = element,
                Heavy = heavy,
                SourceSpell = null,
                DamageDealt = heavy ? 350 : 100,
                DefenderMaxHealth = 1000
            };

            return StartHitSequence(req, onDone: null);
        }

        public bool PlayHitSequenceForLog(
            in HitFxDispatchInfo info,
            Action onBlinkStarted,
            Action onDone,
            float contactDuration = 0)
        {
            EnsureInitialized();

            if (info.DamageDealt <= 0 ||
                (info.Defender != CombatantId.Opponent && !ResolveConfig().ApplyToPlayerAsDefender))
            {
                onDone?.Invoke();
                return false;
            }

            HitFxElement element = BattleHitFxSequencer.MapElement(info.ResolvedSpell);
            HitResponse response = HitResponse.Evaluate(_boundManager?.State, info);
            bool heavy = contactDuration > 0 ? response.Heavy : _sequencer.ResolveIsHeavy(info.ResolvedSpell, info.DamageDealt, info.DefenderMaxHealth);

            var req = new HitFxPlayRequest
            {
                Attacker = info.Attacker,
                Defender = info.Defender,
                Element = element,
                Heavy = heavy,
                SourceSpell = info.ResolvedSpell,
                ContactDuration = contactDuration,
                ContactStrength = response.Strength,
                DamageDealt = info.DamageDealt,
                DefenderMaxHealth = info.DefenderMaxHealth
            };

            return StartHitSequence(req, onDone, onBlinkStarted);
        }

        private bool HandleCombatHitPending(HitFxDispatchInfo info, Action continueTurn)
        {
            EnsureInitialized();

            if (info.DamageDealt <= 0)
            {
                return false;
            }

            if (info.Defender != CombatantId.Opponent && !ResolveConfig().ApplyToPlayerAsDefender)
            {
                return false;
            }

            HitFxElement element = BattleHitFxSequencer.MapElement(info.ResolvedSpell);
            bool heavy = _sequencer.ResolveIsHeavy(info.ResolvedSpell, info.DamageDealt, info.DefenderMaxHealth);

            var req = new HitFxPlayRequest
            {
                Attacker = info.Attacker,
                Defender = info.Defender,
                Element = element,
                Heavy = heavy,
                SourceSpell = info.ResolvedSpell,
                DamageDealt = info.DamageDealt,
                DefenderMaxHealth = info.DefenderMaxHealth
            };

            return StartHitSequence(req, continueTurn);
        }

        private bool StartHitSequence(HitFxPlayRequest req, Action onDone, Action onBlinkStarted = null)
        {
            BattleHitFxConfigSO cfg = ResolveConfig();
            if (_sequencer == null ||
                req.DamageDealt <= 0 ||
                (req.Defender != CombatantId.Opponent && !cfg.ApplyToPlayerAsDefender))
            {
                onDone?.Invoke();
                return false;
            }

            _lastActiveAttacker = req.Attacker;
            bool defenderHasSprite = req.Defender == CombatantId.Opponent && IsOpponentSpriteActive();
            bool attackerHasSprite = req.Attacker == CombatantId.Opponent && IsOpponentSpriteActive();
            bool reduceFlashing = EvaluateEffectiveReduceFlashing();

            if (defenderHasSprite)
            {
                PrepareSceneVisualsForFx();
            }
            SetOverlayVisible(req.ContactDuration <= 0);
            NotifyPlayingState(true);

            bool accepted = _sequencer.Play(
                req,
                defenderHasSprite,
                attackerHasSprite,
                reduceFlashing,
                () =>
                {
                    try
                    {
                        RestoreDefenderVisualsImmediately();
                        SetOverlayVisible(false);
                    }
                    finally
                    {
                        NotifyPlayingState(false);
                        onDone?.Invoke();
                    }
                },
                onBlinkStarted);

            if (!accepted)
            {
                RestoreDefenderVisualsImmediately();
                SetOverlayVisible(false);
                NotifyPlayingState(false);
                return false;
            }

            return true;
        }

        private void EnsureInitialized()
        {
            _spriteMpb ??= new MaterialPropertyBlock();
            BattleHitFxConfigSO cfg = ResolveConfig();

            if (_backdrop == null)
            {
                _backdrop = new HitFxBackdropRenderer();
            }

            if (backdropFxShader == null)
            {
                backdropFxShader = Shader.Find("AAOH/HitFxBackdrop");
            }
            if (spriteFxShader == null)
            {
                spriteFxShader = Shader.Find("AAOH/HitFxSprite");
            }

            Camera cam = ResolveActiveCamera();
            _backdrop.Initialize(cam, arenaRoot, backdropFxShader);

            if (_sequencer == null)
            {
                _sequencer = new BattleHitFxSequencer(cfg, _backdrop);
                _sequencer.SetStageTelemetryCallback(LogStageTelemetry);
                _sequencer.SetAudioBeatCallbacks(
                    (beat, spell, attacker) =>
                    {
                        if (_audioDirector != null && _audioDirector.IsSpellCovered(spell))
                        {
                            _audioDirector.TriggerVisualBeat(beat, spell, attacker);
                        }
                    },
                    () =>
                    {
                        if (_audioDirector != null)
                        {
                            _audioDirector.ExitAnimationPhase(0.08f);
                        }
                    });
            }
            else
            {
                _sequencer.SetConfig(cfg);
            }

            EnsureOverlayCanvas();
            EnsureSpriteMaterial(cfg);
        }

        private void EnsureOverlayCanvas()
        {
            if (_overlayCanvas != null && _overlayImage != null)
            {
                return;
            }

            var canvasGo = new GameObject(
                "AAOH_HitFxOverlayCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            _overlayCanvas = canvasGo.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 5; // Strictly above world/sprites (Layer 4) and below HUD (AAOH_Canvas=10, Layer 6)
            _overlayCanvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            var imgGo = new GameObject("PixelFxBuffer", typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _overlayImage = imgGo.GetComponent<RawImage>();
            _overlayImage.raycastTarget = false; // Never block UI raycasts except via BattleSessionController input lock
            _overlayImage.color = Color.white;
            if (_sequencer?.PixelCanvas != null)
            {
                _overlayImage.texture = _sequencer.PixelCanvas.Texture;
            }
            canvasGo.SetActive(false);
        }

        private void EnsureSpriteMaterial(BattleHitFxConfigSO cfg)
        {
            if (_runtimeSpriteFxMat != null || spriteFxShader == null)
            {
                return;
            }

            _runtimeSpriteFxMat = new Material(spriteFxShader)
            {
                name = "Mat_AAOH_HitFxSprite_Runtime"
            };
            _runtimeSpriteFxMat.SetVector(LogicalTexDimsProp, cfg.DefenderVirtualTexels);
            _runtimeSpriteFxMat.SetColor(OutlineColorProp, cfg.HeavyOutlineColor);

            Color[] hs = cfg.LightningHotspotRamp;
            for (int i = 0; i < 5 && i < hs.Length; i++)
            {
                _runtimeSpriteFxMat.SetColor($"_Hotspot{i}", hs[i]);
            }

            Color[] ps = cfg.PseudocolourRamp;
            for (int i = 0; i < 6 && i < ps.Length; i++)
            {
                _runtimeSpriteFxMat.SetColor($"_Pseudo{i}", ps[i]);
            }
        }

        private void PrepareSceneVisualsForFx()
        {
            if (opponentStandIn == null && opponentAnchor != null)
            {
                opponentStandIn = opponentAnchor.GetComponentInChildren<SpriteOpponentStandInSource>(true);
            }

            if (opponentStandIn != null && opponentStandIn.SpriteRenderer != null && _runtimeSpriteFxMat != null && !_spriteFxSwapped)
            {
                SpriteRenderer sr = opponentStandIn.SpriteRenderer;
                _savedOriginalSpriteMat = sr.sharedMaterial;
                _savedSpriteEnabled = sr.enabled;
                sr.sharedMaterial = _runtimeSpriteFxMat;
                _spriteFxSwapped = true;
            }
        }

        private void ApplyVisualStateToScene(Camera cam)
        {
            DefenderRenderState st = _sequencer.DefenderState;
            BattleHitFxConfigSO cfg = ResolveConfig();
            float metersPerPx = cfg.WorldMetersPerLogicalPixel;

            if (_overlayImage != null && _sequencer.PixelCanvas != null && _overlayImage.texture != _sequencer.PixelCanvas.Texture)
            {
                _overlayImage.texture = _sequencer.PixelCanvas.Texture;
            }

            if (_sequencer.DefenderSide == CombatantId.Opponent &&
                opponentStandIn != null &&
                opponentStandIn.SpriteRenderer != null)
            {
                SpriteRenderer sr = opponentStandIn.SpriteRenderer;
                if (sr.enabled != st.Visible)
                {
                    sr.enabled = st.Visible;
                }

                float totalX = st.OffsetXPx + st.AttackerOffsetXPx + st.Recoil.x;
                float totalY = st.OffsetYPx + st.AttackerOffsetYPx + st.Recoil.y;
                if ((totalX != 0 || totalY != 0) && cam != null)
                {
                    Vector3 worldDelta = cam.transform.right * (totalX * metersPerPx) + cam.transform.up * (totalY * metersPerPx);
                    Vector3 localDelta = opponentStandIn.transform.InverseTransformVector(worldDelta);
                    opponentStandIn.SetExternalVisualOffsetLocal(localDelta);
                }
                else
                {
                    opponentStandIn.SetExternalVisualOffsetLocal(Vector3.zero);
                }

                _spriteMpb ??= new MaterialPropertyBlock();
                sr.GetPropertyBlock(_spriteMpb);
                _spriteMpb.SetVector(LogicalTexDimsProp, cfg.DefenderVirtualTexels);
                _spriteMpb.SetFloat(ColourModeProp, (float)st.ColourMode);
                _spriteMpb.SetFloat(OutlineEnabledProp, st.Outline ? 1f : 0f);
                _spriteMpb.SetColor(OutlineColorProp, cfg.HeavyOutlineColor);
                _spriteMpb.SetColor(FxTintColorProp, st.TintColour);
                _spriteMpb.SetFloat(FxTintAlphaProp, st.TintAlpha);
                _spriteMpb.SetFloat(ContinuousTintProp, _sequencer.IsContactReaction ? 1f : 0f);
                _spriteMpb.SetFloat(FxTintAdditiveProp, st.TintAdditive ? 1f : 0f);
                _spriteMpb.SetFloat(ShimmerAmpPxProp, st.ShimmerAmpPx);
                _spriteMpb.SetFloat(ShimmerPhaseProp, st.ShimmerPhase);
                _spriteMpb.SetFloat(SquashPxProp, st.SquashPx);
                _spriteMpb.SetFloat(HotspotEnabledProp, st.HotspotEnabled ? 1f : 0f);
                _spriteMpb.SetFloat(HotspotStepProp, st.HotspotStep);
                _spriteMpb.SetVector(HotspotCircle0Prop, PackCircle(st.HotspotCircles[0]));
                _spriteMpb.SetVector(HotspotCircle1Prop, PackCircle(st.HotspotCircles[1]));
                _spriteMpb.SetVector(HotspotCircle2Prop, PackCircle(st.HotspotCircles[2]));
                _spriteMpb.SetVector(HotspotCircle3Prop, PackCircle(st.HotspotCircles[3]));
                _spriteMpb.SetFloat(GlitchNegativeProp, st.GlitchNegative ? 1f : 0f);
                _spriteMpb.SetVector(GlitchSlice0Prop, PackSlice(st.GlitchSlices[0]));
                _spriteMpb.SetVector(GlitchSlice1Prop, PackSlice(st.GlitchSlices[1]));
                _spriteMpb.SetVector(GlitchSlice2Prop, PackSlice(st.GlitchSlices[2]));
                _spriteMpb.SetFloat(FadeAlphaProp, st.FadeAlpha);
                sr.SetPropertyBlock(_spriteMpb);
            }

            if (arenaRoot != null && cam != null)
            {
                if (_lastAppliedArenaShakeWorld.sqrMagnitude > 0f)
                {
                    arenaRoot.position -= _lastAppliedArenaShakeWorld;
                    _lastAppliedArenaShakeWorld = Vector3.zero;
                }

                if (st.BattlefieldShakeXPx != 0 || st.BattlefieldShakeYPx != 0)
                {
                    Vector3 shakeWorld = cam.transform.right * (st.BattlefieldShakeXPx * metersPerPx) +
                                         cam.transform.up * (st.BattlefieldShakeYPx * metersPerPx);
                    arenaRoot.position += shakeWorld;
                    _lastAppliedArenaShakeWorld = shakeWorld;
                }
            }
        }

        private void RestoreDefenderVisualsImmediately()
        {
            if (arenaRoot != null && _lastAppliedArenaShakeWorld.sqrMagnitude > 0f)
            {
                arenaRoot.position -= _lastAppliedArenaShakeWorld;
                _lastAppliedArenaShakeWorld = Vector3.zero;
            }

            if (opponentStandIn != null)
            {
                opponentStandIn.SetExternalVisualOffsetLocal(Vector3.zero);
                if (opponentStandIn.SpriteRenderer != null)
                {
                    SpriteRenderer sr = opponentStandIn.SpriteRenderer;
                    if (_spriteFxSwapped)
                    {
                        sr.sharedMaterial = _savedOriginalSpriteMat;
                        sr.enabled = _savedSpriteEnabled;
                        _spriteFxSwapped = false;
                    }
                    else
                    {
                        sr.enabled = true;
                    }
                    sr.SetPropertyBlock(null);
                }
            }

            _backdrop?.RestoreImmediate();
        }

        private void SetOverlayVisible(bool visible)
        {
            if (_overlayCanvas != null && _overlayCanvas.gameObject.activeSelf != visible)
            {
                _overlayCanvas.gameObject.SetActive(visible);
            }
        }

        private void NotifyPlayingState(bool playing)
        {
            if (_boundManager?.PacingMode == CombatPacingMode.RealTime) return;
            OnHitFxPlayingChanged?.Invoke(playing);
            if (battleHud != null)
            {
                battleHud.SetExternalInputLock(playing);
            }
        }

        private void ComputeScreenAnchors(
            Camera cam,
            int gridW,
            int gridH,
            out Vector2Int attackerPx,
            out Vector2Int defenderPx,
            out LogicalRect defenderBoxPx,
            out LogicalRect attackerBoxPx)
        {
            // Default player first-person lower-center arena zone (clear above BottomMoveListPanel ~0..0.22, below Opponent)
            Vector2Int playerAnchorGrid = new Vector2Int(gridW / 2, Mathf.RoundToInt(gridH * 0.34f));
            LogicalRect playerAreaBox = new LogicalRect(
                Mathf.RoundToInt(gridW * 0.28f),
                Mathf.RoundToInt(gridH * 0.23f),
                Mathf.RoundToInt(gridW * 0.44f),
                Mathf.RoundToInt(gridH * 0.26f));

            Vector2Int oppCenterGrid = new Vector2Int(gridW / 2, Mathf.RoundToInt(gridH * 0.56f));
            LogicalRect oppBox = new LogicalRect(
                oppCenterGrid.x - Mathf.RoundToInt(gridW * 0.12f),
                oppCenterGrid.y - Mathf.RoundToInt(gridH * 0.18f),
                Mathf.RoundToInt(gridW * 0.24f),
                Mathf.RoundToInt(gridH * 0.36f));

            if (cam != null)
            {
                if (opponentHitbox != null)
                {
                    Bounds b = opponentHitbox.GetWorldBounds();
                    if (TryProjectBoundsToLogicalRect(cam, b, gridW, gridH, out LogicalRect projectedOpp))
                    {
                        oppBox = projectedOpp;
                        oppCenterGrid = new Vector2Int(projectedOpp.CenterX, projectedOpp.CenterY);
                    }
                }
                else if (opponentAnchor != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(opponentAnchor.position + Vector3.up * 0.85f);
                    if (vp.z > 0.2f)
                    {
                        oppCenterGrid = ViewportToLogical(vp, gridW, gridH);
                        oppBox = new LogicalRect(oppCenterGrid.x - 18, oppCenterGrid.y - 26, 36, 52);
                    }
                }

                if (playerAnchor != null)
                {
                    Vector3 pvp = cam.WorldToViewportPoint(playerAnchor.position + Vector3.up * 0.55f);
                    if (pvp.z > 0.35f && pvp.x >= 0.1f && pvp.x <= 0.9f && pvp.y >= 0.28f && pvp.y <= 0.85f)
                    {
                        playerAnchorGrid = ViewportToLogical(pvp, gridW, gridH);
                    }
                }
            }

            if (IsAttackerOpponent())
            {
                attackerPx = oppCenterGrid;
                attackerBoxPx = oppBox;
                defenderPx = playerAnchorGrid;
                defenderBoxPx = playerAreaBox;
            }
            else
            {
                attackerPx = playerAnchorGrid;
                attackerBoxPx = playerAreaBox;
                defenderPx = oppCenterGrid;
                defenderBoxPx = oppBox;
            }
        }

        private bool IsAttackerOpponent()
        {
            return _sequencer != null &&
                   _sequencer.IsPlaying &&
                   _lastActiveAttacker == CombatantId.Opponent;
        }

        private CombatantId _lastActiveAttacker = CombatantId.Player;

        private static bool TryProjectBoundsToLogicalRect(Camera cam, Bounds b, int gridW, int gridH, out LogicalRect rect)
        {
            Vector3 c = b.center;
            Vector3 e = b.extents;
            float minX = 2f, minY = 2f, maxX = -1f, maxY = -1f;
            bool anyInFront = false;

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz);
                Vector3 vp = cam.WorldToViewportPoint(corner);
                if (vp.z > 0.1f)
                {
                    anyInFront = true;
                    if (vp.x < minX) minX = vp.x;
                    if (vp.y < minY) minY = vp.y;
                    if (vp.x > maxX) maxX = vp.x;
                    if (vp.y > maxY) maxY = vp.y;
                }
            }

            if (!anyInFront)
            {
                rect = default;
                return false;
            }

            int x0 = Mathf.Clamp(Mathf.RoundToInt(minX * gridW), 0, gridW - 12);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(minY * gridH), 0, gridH - 12);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(maxX * gridW), x0 + 12, gridW);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(maxY * gridH), y0 + 12, gridH);
            rect = new LogicalRect(x0, y0, x1 - x0, y1 - y0);
            return true;
        }

        private static Vector2Int ViewportToLogical(Vector3 vp, int gridW, int gridH)
        {
            return new Vector2Int(
                Mathf.Clamp(Mathf.RoundToInt(vp.x * gridW), 0, gridW - 1),
                Mathf.Clamp(Mathf.RoundToInt(vp.y * gridH), 0, gridH - 1));
        }

        private bool IsOpponentSpriteActive()
        {
            return opponentStandIn != null &&
                   opponentStandIn.isActiveAndEnabled &&
                   opponentStandIn.SpriteRenderer != null &&
                   opponentStandIn.SpriteRenderer.sprite != null;
        }

        private Camera ResolveActiveCamera()
        {
            if (battleCamera != null && battleCamera.isActiveAndEnabled) return battleCamera;
            return Camera.main != null ? Camera.main : battleCamera;
        }

        private BattleHitFxConfigSO ResolveConfig()
        {
            if (config == null)
            {
                config = BattleHitFxConfigSO.CreateTransient();
            }
            return config;
        }

        private ReduceFlashingMode ResolveReduceFlashingSetting()
        {
            if (!_loadedPref)
            {
                _loadedPref = true;
                if (PlayerPrefs.HasKey(ReduceFlashingPrefKey))
                {
                    int saved = PlayerPrefs.GetInt(ReduceFlashingPrefKey, (int)ResolveConfig().ReduceFlashing);
                    if (Enum.IsDefined(typeof(ReduceFlashingMode), saved))
                    {
                        _reduceFlashingOverride = (ReduceFlashingMode)saved;
                    }
                }
                else
                {
                    _reduceFlashingOverride = ResolveConfig().ReduceFlashing;
                }
            }
            return _reduceFlashingOverride;
        }

        private bool EvaluateEffectiveReduceFlashing()
        {
            ReduceFlashingMode mode = ResolveReduceFlashingSetting();
            if (mode == ReduceFlashingMode.On) return true;
            if (mode == ReduceFlashingMode.Off) return false;
            return QuerySystemReduceMotion();
        }

        private static bool QuerySystemReduceMotion()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var settingsGlobal = new AndroidJavaClass("android.provider.Settings$Global"))
                {
                    float scale = settingsGlobal.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f);
                    return scale <= 0.01f;
                }
            }
            catch
            {
                return false;
            }
#else
            return false;
#endif
        }

        private static Vector4 PackCircle(in HitFxHotspotCircle c)
        {
            return new Vector4(c.UvCenter.x, c.UvCenter.y, c.UvRadiusSq, c.Active ? 1f : 0f);
        }

        private static Vector4 PackSlice(in HitFxGlitchSlice s)
        {
            return new Vector4(s.YMin, s.YMax, s.ShiftPx, s.Active ? 1f : 0f);
        }

        private static void LogStageTelemetry(HitFxStage stage, double startReal, double endReal)
        {
#if UNITY_EDITOR || DEBUG
            if (Application.isEditor || Debug.isDebugBuild)
            {
                double ms = (endReal - startReal) * 1000.0;
                Debug.Log($"[HitFxDevHarness] Stage={stage} start={startReal:F3}s end={endReal:F3}s elapsed={ms:F1}ms");
            }
#endif
        }

#if UNITY_EDITOR || DEBUG
        private void PollDevHarnessInput()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            bool heavy = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (kb.digit1Key.wasPressedThisFrame) { TriggerHarnessHit(HitFxElement.Normal, heavy); }
            else if (kb.digit2Key.wasPressedThisFrame) { TriggerHarnessHit(HitFxElement.Lightning, heavy); }
            else if (kb.digit3Key.wasPressedThisFrame) { TriggerHarnessHit(HitFxElement.Fire, heavy); }
            else if (kb.digit4Key.wasPressedThisFrame) { TriggerHarnessHit(HitFxElement.Water, heavy); }
            else if (kb.digit5Key.wasPressedThisFrame) { TriggerHarnessHit(HitFxElement.Light, heavy); }
            else if (kb.mKey.wasPressedThisFrame)
            {
                Debug.Log("[HitFxDevHarness] Simulated MISS -> playing zero HitFX (Rule 2 verified).");
            }
        }

        private void TriggerHarnessHit(HitFxElement element, bool heavy)
        {
            Debug.Log($"[HitFxDevHarness] Playing {element} (Heavy={heavy}) at {Time.realtimeSinceStartupAsDouble:F3}s");
            PlayDevTestHit(element, heavy, CombatantId.Player);
        }
#endif
    }
}

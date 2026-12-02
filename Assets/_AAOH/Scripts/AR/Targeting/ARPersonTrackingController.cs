using System;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Selects which live person-detection pipeline feeds <see cref="RealTimePersonDetectionBridge"/>
    /// when live AR tracking is enabled.
    /// </summary>
    public enum PersonTrackingBackendMode
    {
        AutoLiveTracking = 0,
        ARKitHumanBody = 1,
        InferenceEngine = 2,
        SpriteStandInOnly = 3
    }

    /// <summary>
    /// Coordinates real-time AR person detection (<see cref="ARHumanBodyManager"/> and optional
    /// <c>com.unity.ai.inference</c> vision detection) behind a clean runtime toggle while keeping
    /// <see cref="SpriteOpponentStandInSource"/> as the deterministic Tabletop/Editor fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARPersonTrackingController : MonoBehaviour
    {
        [Header("Targeting & Mode Dependencies")]
        [SerializeField] private OpponentHitbox opponentHitbox = null;
        [SerializeField] private SpriteOpponentStandInSource spriteStandInSource = null;
        [SerializeField] private RealTimePersonDetectionBridge realTimeBridge = null;
        [SerializeField] private ArenaModeController arenaModeController = null;

        [Header("Live AR Hardware & Camera")]
        [SerializeField] private Camera arCamera = null;
        [SerializeField] private ARCameraManager arCameraManager = null;
        [SerializeField] private ARHumanBodyManager humanBodyManager = null;

        [Header("Tracking Toggle & Backend")]
        [SerializeField] private bool liveTrackingEnabled = false;
        [SerializeField] private PersonTrackingBackendMode preferredBackend = PersonTrackingBackendMode.AutoLiveTracking;

        [Header("ARKit Human Body Settings")]
        [Range(0f, 1f)] [SerializeField] private float humanBodyConfidence = 0.95f;
        [Min(0.2f)] [SerializeField] private float defaultHumanWidthMeters = 0.68f;
        [Min(0.5f)] [SerializeField] private float defaultHumanHeightMeters = 1.75f;
        [Min(0.15f)] [SerializeField] private float defaultHumanDepthMeters = 0.45f;

        [Header("Unity AI Inference (Optional ModelAsset)")]
        [SerializeField] private ModelAsset personDetectorModel = null;
        [SerializeField] private BackendType inferenceBackend = BackendType.CPU;
        [Min(64)] [SerializeField] private int inferenceInputWidth = 320;
        [Min(64)] [SerializeField] private int inferenceInputHeight = 320;
        [Min(0.03f)] [SerializeField] private float inferenceIntervalSeconds = 0.12f;
        [Min(0.5f)] [SerializeField] private float defaultEstimatedDistanceMeters = 1.85f;
        [Range(0.05f, 1f)] [SerializeField] private float minInferenceConfidence = 0.45f;
        [SerializeField] private bool inferenceBoxesAreCenterFormat = true;
        [SerializeField] private bool inferenceOutputTransposed = false;

        private Action<ArenaPlayMode> _onModeChanged;
        private Action<OpponentTrackingFrame> _onRealTimeFrameChanged;
        private Action<ARTrackablesChangedEventArgs<ARHumanBody>> _onHumanBodiesChanged;
        private Action<ARCameraFrameEventArgs> _onCameraFrameReceived;

        private Worker _inferenceWorker;
        private Tensor<float> _inputTensor;
        private Tensor _outputReusableTensor;
        private TextureTransform _tensorTransform;
        private bool _inferencePendingReadback;
        private float _nextInferenceAllowedTime;
        private bool _isSubscribedToSensors;
        private bool _isUsingLiveDetector;

        public bool IsLiveTrackingEnabled => liveTrackingEnabled;
        public bool IsUsingLiveDetector => _isUsingLiveDetector;

        public PersonTrackingBackendMode PreferredBackend
        {
            get => preferredBackend;
            set
            {
                if (preferredBackend == value)
                {
                    return;
                }

                preferredBackend = value;
                SyncTrackingState();
            }
        }

        public bool IsTabletopFallbackForced =>
            arenaModeController != null && arenaModeController.IsNonARMode;

        public event Action<bool> OnLiveTrackingStateChanged;

        private void Awake()
        {
            _onModeChanged = HandleArenaModeChanged;
            _onRealTimeFrameChanged = HandleRealTimeFrameChanged;
            _onHumanBodiesChanged = HandleHumanBodiesChanged;
            _onCameraFrameReceived = HandleCameraFrameReceived;

            _tensorTransform = new TextureTransform()
                .SetTensorLayout(TensorLayout.NCHW)
                .SetCoordOrigin(CoordOrigin.TopLeft);

            AutoResolveLocalReferences();
        }

        private void OnEnable()
        {
            AutoResolveLocalReferences();

            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged += _onModeChanged;
            }

            if (realTimeBridge != null)
            {
                realTimeBridge.OnTrackingFrameUpdated += _onRealTimeFrameChanged;
            }

            SyncTrackingState();
        }

        private void OnDisable()
        {
            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged -= _onModeChanged;
            }

            if (realTimeBridge != null)
            {
                realTimeBridge.OnTrackingFrameUpdated -= _onRealTimeFrameChanged;
            }

            UnsubscribeSensorStreams();
        }

        private void OnDestroy()
        {
            DisposeInferenceResources();
        }

        private void Update()
        {
            if (_inferencePendingReadback && _outputReusableTensor != null && _outputReusableTensor.IsReadbackRequestDone())
            {
                _inferencePendingReadback = false;
                ConsumeInferenceOutputTensor();
            }
        }

        /// <summary>
        /// Assigns tracking dependencies when constructed from tests or scene builders.
        /// </summary>
        public void BindDependencies(
            OpponentHitbox hitbox,
            SpriteOpponentStandInSource standInSource,
            RealTimePersonDetectionBridge bridge,
            ArenaModeController modeController = null,
            Camera cameraRef = null,
            ARCameraManager cameraMgr = null,
            ARHumanBodyManager bodyMgr = null)
        {
            opponentHitbox = hitbox != null ? hitbox : opponentHitbox;
            spriteStandInSource = standInSource != null ? standInSource : spriteStandInSource;
            realTimeBridge = bridge != null ? bridge : realTimeBridge;
            arenaModeController = modeController != null ? modeController : arenaModeController;
            arCamera = cameraRef != null ? cameraRef : arCamera;
            arCameraManager = cameraMgr != null ? cameraMgr : arCameraManager;
            humanBodyManager = bodyMgr != null ? bodyMgr : humanBodyManager;

            if (isActiveAndEnabled)
            {
                SyncTrackingState();
            }
        }

        /// <summary>
        /// Toggles between live AR person tracking (AR mode only) and Sprite Stand-In fallback.
        /// </summary>
        public void ToggleLiveTracking()
        {
            SetLiveTrackingEnabled(!liveTrackingEnabled);
        }

        /// <summary>
        /// Enables or disables live AR person tracking cleanly. Non-AR Tabletop always resolves back
        /// to the deterministic <see cref="SpriteOpponentStandInSource"/> hitbox.
        /// </summary>
        public void SetLiveTrackingEnabled(bool enabled)
        {
            if (liveTrackingEnabled == enabled)
            {
                SyncTrackingState();
                return;
            }

            liveTrackingEnabled = enabled;
            if (!enabled && realTimeBridge != null)
            {
                realTimeBridge.MarkDetectionLost();
            }

            SyncTrackingState();
            OnLiveTrackingStateChanged?.Invoke(liveTrackingEnabled);
        }

        /// <summary>
        /// Forwards a normalized camera-space bounding box detection through <see cref="RealTimePersonDetectionBridge"/>
        /// and updates the active hitbox source when live tracking is active.
        /// </summary>
        public void PushExternalViewportDetection(Rect normalizedViewportRect, float confidence, float estimatedDistanceMeters = -1f)
        {
            if (realTimeBridge == null)
            {
                return;
            }

            Camera cam = ResolveTrackingCamera();
            if (cam == null)
            {
                return;
            }

            float dist = estimatedDistanceMeters > 0.1f ? estimatedDistanceMeters : defaultEstimatedDistanceMeters;
            realTimeBridge.PushViewportBoundingBox(normalizedViewportRect, dist, cam, confidence, defaultHumanDepthMeters);
            ResolveAndApplyHitboxSource();
        }

        /// <summary>
        /// Forwards a 3D world-space person detection through <see cref="RealTimePersonDetectionBridge"/>
        /// and updates the active hitbox source when live tracking is active.
        /// </summary>
        public void PushExternalWorldDetection(Vector3 worldFeetPosition, Vector3 boundsSize, float confidence, Quaternion? facingRotation = null)
        {
            if (realTimeBridge == null)
            {
                return;
            }

            realTimeBridge.PushWorldPersonDetection(worldFeetPosition, boundsSize, confidence, facingRotation);
            ResolveAndApplyHitboxSource();
        }

        /// <summary>
        /// Decodes the highest-confidence bounding box from a flat YOLO/SSD-style detection tensor buffer.
        /// Supports layouts [N, 5+] (<c>transposed == false</c>) or [5+, N] (<c>transposed == true</c>).
        /// Returns false if no box meets <paramref name="minConfidence"/>.
        /// </summary>
        public static bool TrySelectBestDetectionBox(
            ReadOnlySpan<float> tensorData,
            int attributesPerBox,
            int boxCount,
            bool transposed,
            bool centerFormat,
            float minConfidence,
            out Rect normalizedViewportRect,
            out float bestConfidence)
        {
            normalizedViewportRect = default;
            bestConfidence = 0f;

            if (attributesPerBox < 5 || boxCount <= 0 || tensorData.Length < attributesPerBox * boxCount)
            {
                return false;
            }

            int bestIndex = -1;
            for (int i = 0; i < boxCount; i++)
            {
                float conf = transposed
                    ? tensorData[4 * boxCount + i]
                    : tensorData[i * attributesPerBox + 4];

                // Support multi-class heads ([x,y,w,h,obj,class0,...]) when attr 4 is objectness or max class score.
                if (attributesPerBox > 5 && conf > 0f)
                {
                    float personScore = transposed
                        ? tensorData[5 * boxCount + i]
                        : tensorData[i * attributesPerBox + 5];
                    conf = Mathf.Min(conf, personScore) > 0f ? conf * personScore : conf;
                }

                if (conf >= minConfidence && conf > bestConfidence)
                {
                    bestConfidence = conf;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
            {
                return false;
            }

            float v0 = transposed ? tensorData[0 * boxCount + bestIndex] : tensorData[bestIndex * attributesPerBox + 0];
            float v1 = transposed ? tensorData[1 * boxCount + bestIndex] : tensorData[bestIndex * attributesPerBox + 1];
            float v2 = transposed ? tensorData[2 * boxCount + bestIndex] : tensorData[bestIndex * attributesPerBox + 2];
            float v3 = transposed ? tensorData[3 * boxCount + bestIndex] : tensorData[bestIndex * attributesPerBox + 3];

            float xMin;
            float yMin;
            float width;
            float height;

            if (centerFormat)
            {
                width = Mathf.Clamp01(v2);
                height = Mathf.Clamp01(v3);
                xMin = Mathf.Clamp01(v0 - width * 0.5f);
                yMin = Mathf.Clamp01(v1 - height * 0.5f);
            }
            else
            {
                xMin = Mathf.Clamp01(Mathf.Min(v0, v2));
                yMin = Mathf.Clamp01(Mathf.Min(v1, v3));
                width = Mathf.Clamp01(Mathf.Abs(v2 - v0));
                height = Mathf.Clamp01(Mathf.Abs(v3 - v1));
            }

            if (width <= 0.01f || height <= 0.01f)
            {
                return false;
            }

            normalizedViewportRect = new Rect(xMin, yMin, width, height);
            return true;
        }

        private void AutoResolveLocalReferences()
        {
            if (opponentHitbox == null)
            {
                opponentHitbox = GetComponent<OpponentHitbox>();
            }

            if (spriteStandInSource == null)
            {
                spriteStandInSource = GetComponent<SpriteOpponentStandInSource>();
            }

            if (realTimeBridge == null)
            {
                realTimeBridge = GetComponent<RealTimePersonDetectionBridge>();
            }
        }

        private void HandleArenaModeChanged(ArenaPlayMode _)
        {
            SyncTrackingState();
        }

        private void HandleRealTimeFrameChanged(OpponentTrackingFrame _)
        {
            ResolveAndApplyHitboxSource();
        }

        private bool ShouldRunLiveSensors()
        {
            if (!liveTrackingEnabled || preferredBackend == PersonTrackingBackendMode.SpriteStandInOnly)
            {
                return false;
            }

            if (IsTabletopFallbackForced)
            {
                return false;
            }

            return realTimeBridge != null;
        }

        private bool UseHumanBodyStream()
        {
            return humanBodyManager != null &&
                   (preferredBackend == PersonTrackingBackendMode.AutoLiveTracking ||
                    preferredBackend == PersonTrackingBackendMode.ARKitHumanBody);
        }

        private bool UseInferenceStream()
        {
            return personDetectorModel != null &&
                   arCameraManager != null &&
                   (preferredBackend == PersonTrackingBackendMode.AutoLiveTracking ||
                    preferredBackend == PersonTrackingBackendMode.InferenceEngine);
        }

        private void SyncTrackingState()
        {
            bool runSensors = ShouldRunLiveSensors();

            if (realTimeBridge != null)
            {
                realTimeBridge.enabled = runSensors;
            }

            if (runSensors)
            {
                SubscribeSensorStreams();
            }
            else
            {
                UnsubscribeSensorStreams();
            }

            ResolveAndApplyHitboxSource();
        }

        private void SubscribeSensorStreams()
        {
            bool enableBodies = UseHumanBodyStream();
            bool enableInference = UseInferenceStream();

            if (humanBodyManager != null)
            {
                humanBodyManager.enabled = enableBodies;
            }

            if (_isSubscribedToSensors)
            {
                return;
            }

            if (humanBodyManager != null && enableBodies)
            {
                humanBodyManager.trackablesChanged.AddListener(HandleHumanBodiesUnityEvent);
            }

            if (arCameraManager != null && enableInference)
            {
                EnsureInferenceWorker();
                arCameraManager.frameReceived += _onCameraFrameReceived;
            }

            _isSubscribedToSensors = true;
        }

        private void UnsubscribeSensorStreams()
        {
            if (humanBodyManager != null)
            {
                humanBodyManager.trackablesChanged.RemoveListener(HandleHumanBodiesUnityEvent);
                humanBodyManager.enabled = false;
            }

            if (arCameraManager != null)
            {
                arCameraManager.frameReceived -= _onCameraFrameReceived;
            }

            _inferencePendingReadback = false;
            _isSubscribedToSensors = false;
        }

        private void HandleHumanBodiesUnityEvent(ARTrackablesChangedEventArgs<ARHumanBody> args)
        {
            _onHumanBodiesChanged(args);
        }

        private void HandleHumanBodiesChanged(ARTrackablesChangedEventArgs<ARHumanBody> args)
        {
            if (!ShouldRunLiveSensors() || realTimeBridge == null)
            {
                return;
            }

            ARHumanBody bestBody = SelectBestTrackedBody(args);
            if (bestBody == null)
            {
                realTimeBridge.MarkDetectionLost();
                ResolveAndApplyHitboxSource();
                return;
            }

            float scale = bestBody.estimatedHeightScaleFactor > 0.25f ? bestBody.estimatedHeightScaleFactor : 1f;
            float height = defaultHumanHeightMeters * scale;
            Vector3 bounds = new Vector3(defaultHumanWidthMeters * scale, height, defaultHumanDepthMeters * scale);
            Vector3 feetPos = bestBody.pose.position;

            realTimeBridge.PushWorldPersonDetection(feetPos, bounds, humanBodyConfidence, bestBody.pose.rotation);
            ResolveAndApplyHitboxSource();
        }

        private ARHumanBody SelectBestTrackedBody(ARTrackablesChangedEventArgs<ARHumanBody> args)
        {
            foreach (ARHumanBody updated in args.updated)
            {
                if (updated != null && updated.trackingState == TrackingState.Tracking)
                {
                    return updated;
                }
            }

            foreach (ARHumanBody added in args.added)
            {
                if (added != null && added.trackingState == TrackingState.Tracking)
                {
                    return added;
                }
            }

            if (humanBodyManager != null)
            {
                foreach (ARHumanBody trackable in humanBodyManager.trackables)
                {
                    if (trackable != null && trackable.trackingState == TrackingState.Tracking)
                    {
                        return trackable;
                    }
                }
            }

            return null;
        }

        private void HandleCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            if (!ShouldRunLiveSensors() || !UseInferenceStream() || _inferencePendingReadback)
            {
                return;
            }

            if (Time.unscaledTime < _nextInferenceAllowedTime || args.textures == null || args.textures.Count == 0)
            {
                return;
            }

            Texture cameraTexture = args.textures[0];
            if (cameraTexture == null)
            {
                return;
            }

            EnsureInferenceWorker();
            if (_inferenceWorker == null || _inputTensor == null)
            {
                return;
            }

            _nextInferenceAllowedTime = Time.unscaledTime + inferenceIntervalSeconds;
            TextureConverter.ToTensor(cameraTexture, _inputTensor, _tensorTransform);
            _inferenceWorker.Schedule(_inputTensor);
            _inferenceWorker.CopyOutput(0, ref _outputReusableTensor);
            _outputReusableTensor.ReadbackRequest();
            _inferencePendingReadback = true;
        }

        private void ConsumeInferenceOutputTensor()
        {
            if (_outputReusableTensor is not Tensor<float> outputFloat)
            {
                return;
            }

            TensorShape shape = outputFloat.shape;
            if (shape.rank < 2 || realTimeBridge == null)
            {
                return;
            }

            int dimA = shape[shape.rank - 2];
            int dimB = shape[shape.rank - 1];
            int attributes = inferenceOutputTransposed ? dimA : dimB;
            int boxCount = inferenceOutputTransposed ? dimB : dimA;

            bool parsed;
            Rect bestRect;
            float bestConf;

            if (inferenceBackend == BackendType.CPU)
            {
                parsed = TrySelectBestDetectionBox(
                    outputFloat.AsReadOnlySpan(),
                    attributes,
                    boxCount,
                    inferenceOutputTransposed,
                    inferenceBoxesAreCenterFormat,
                    minInferenceConfidence,
                    out bestRect,
                    out bestConf);
            }
            else
            {
                using Tensor<float> cpuClone = outputFloat.ReadbackAndClone();
                parsed = TrySelectBestDetectionBox(
                    cpuClone.AsReadOnlySpan(),
                    attributes,
                    boxCount,
                    inferenceOutputTransposed,
                    inferenceBoxesAreCenterFormat,
                    minInferenceConfidence,
                    out bestRect,
                    out bestConf);
            }

            if (parsed)
            {
                PushExternalViewportDetection(bestRect, bestConf, defaultEstimatedDistanceMeters);
            }
            else
            {
                realTimeBridge.MarkDetectionLost();
                ResolveAndApplyHitboxSource();
            }
        }

        private void ResolveAndApplyHitboxSource()
        {
            if (opponentHitbox == null)
            {
                return;
            }

            bool useLive = ShouldRunLiveSensors() &&
                           realTimeBridge != null &&
                           realTimeBridge.CurrentFrame.IsTracked;

            if (useLive)
            {
                if (opponentHitbox.ActiveTrackingSource != realTimeBridge)
                {
                    opponentHitbox.SetTrackingSource(realTimeBridge);
                }
            }
            else if (spriteStandInSource != null && opponentHitbox.ActiveTrackingSource != spriteStandInSource)
            {
                opponentHitbox.SetTrackingSource(spriteStandInSource);
            }

            _isUsingLiveDetector = useLive;
        }

        private Camera ResolveTrackingCamera()
        {
            if (arCamera != null)
            {
                return arCamera;
            }

            arCamera = Camera.main;
            return arCamera;
        }

        private void EnsureInferenceWorker()
        {
            if (_inferenceWorker != null || personDetectorModel == null)
            {
                return;
            }

            Model runtimeModel = ModelLoader.Load(personDetectorModel);
            if (runtimeModel == null)
            {
                return;
            }

            _inferenceWorker = new Worker(runtimeModel, inferenceBackend);
            _inputTensor = new Tensor<float>(new TensorShape(1, 3, inferenceInputHeight, inferenceInputWidth));
        }

        private void DisposeInferenceResources()
        {
            _inferenceWorker?.Dispose();
            _inferenceWorker = null;

            _inputTensor?.Dispose();
            _inputTensor = null;

            _outputReusableTensor?.Dispose();
            _outputReusableTensor = null;

            _inferencePendingReadback = false;
        }
    }
}

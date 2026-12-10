using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace AAOH.AR
{
    /// <summary>
    /// Automatically selects AR Foundation on supported mobile devices or Non-AR Tabletop Mode
    /// in the Unity Editor / unsupported phones so the full game can be tested immediately.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaModeController : MonoBehaviour
    {
        [Header("Mode Selection")]
        [SerializeField] private ArenaPlayMode requestedMode = ArenaPlayMode.NonARTabletop;
        [Tooltip("When true, forces Non-AR Tabletop Mode in the Unity Editor unless switched explicitly.")]
        [SerializeField] private bool forceNonArInEditor = true;
        [SerializeField] private bool fallbackToTabletopWhenUnsupported = true;

        [Header("AR Foundation Rig")]
        [SerializeField] private ARSession arSession = null;
        [SerializeField] private XROrigin xrOrigin = null;
        [SerializeField] private Camera arCamera = null;
        [SerializeField] private ARPlaneManager arPlaneManager = null;
        [SerializeField] private ARRaycastManager arRaycastManager = null;
        [SerializeField] private ARCameraManager arCameraManager = null;
        [SerializeField] private ARCameraBackground arCameraBackground = null;
        [SerializeField] private Behaviour trackedPoseDriver = null;
        [SerializeField] private bool resetPlacementWhenSwitchingToAr = false;

        [Header("AR Camera (First-Person Player Spot POV)")]
        [SerializeField] private bool autoPlaceInArCameraView = true;
        [UnityEngine.Serialization.FormerlySerializedAs("arOpponentDistanceMeters")]
        [SerializeField] private float arArenaCenterDistanceMeters = 1.05f;
        [SerializeField] private float arCameraHeightOffsetMeters = -1.14f;
        [Min(0.2f)] [SerializeField] private float arArenaScale = 0.90f;
        [SerializeField] private bool snapArToFirstDetectedPlane = true;

        [Header("Non-AR Tabletop Rig")]
        [Tooltip("Optional dedicated camera for Tabletop mode. When null, positions the main/AR camera cleanly.")]
        [SerializeField] private Camera tabletopCamera = null;
        [SerializeField] private Vector3 tabletopCameraPosition = new Vector3(0f, 1.40f, -1.28f);
        [SerializeField] private Vector3 tabletopCameraEuler = new Vector3(17.0f, 0f, 0f);
        [Min(0.25f)] [SerializeField] private float tabletopDistanceMeters = 1.28f;
        [SerializeField] private float tabletopHeightOffsetMeters = -1.40f;
        [Min(0.1f)] [SerializeField] private float tabletopArenaScale = 1.0f;
        [Range(35f, 85f)] [SerializeField] private float tabletopPortraitFov = 72f;
        [Range(35f, 85f)] [SerializeField] private float tabletopLandscapeFov = 66f;

        private float _lastAppliedTabletopAspect = -1f;
        private bool _pendingArInitialTrackingSync;
        private bool _awaitingFirstArFloorSnap;
        private float _arSwitchStartTime;
        private float _arSessionTrackingStartTime = -1f;
        private float _arFloorSnapCheckTimer;
        private Quaternion _arInitialCamRot = Quaternion.identity;
#if UNITY_EDITOR
        private bool _editorSimEnvHiddenOnce;
        private float _editorSimEnvRetryTimer;
#endif
        [SerializeField] private bool autoPlaceInTabletopMode = true;
        [SerializeField] private bool lockImmediatelyInTabletopMode = false;

        [Header("Arena References")]
        [SerializeField] private ARArenaManager arenaManager = null;
        [SerializeField] private ArenaVisualController arenaVisualController = null;
        [SerializeField] private Transform arenaRoot = null;

        private ArenaPlayMode _activeMode = ArenaPlayMode.NonARTabletop;

        public ArenaPlayMode RequestedMode => requestedMode;
        public ArenaPlayMode ActiveMode => _activeMode;
        public bool IsNonARMode => _activeMode == ArenaPlayMode.NonARTabletop;

        public event Action<ArenaPlayMode> OnActiveModeChanged;

        private void Awake()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
            }

            if (EvaluateEffectiveMode() == ArenaPlayMode.NonARTabletop)
            {
                if (arSession != null) arSession.enabled = false;
                if (arPlaneManager != null) arPlaneManager.enabled = false;
                if (arRaycastManager != null) arRaycastManager.enabled = false;
                if (arCameraManager != null) arCameraManager.enabled = false;
                if (arCameraBackground != null) arCameraBackground.enabled = false;
                if (trackedPoseDriver != null) trackedPoseDriver.enabled = false;
                if (xrOrigin != null) xrOrigin.enabled = false;
            }
        }

        private void OnEnable()
        {
            ARSession.stateChanged += HandleArSessionStateChanged;
        }

        private void Start()
        {
            ApplyResolvedMode();
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= HandleArSessionStateChanged;
        }

        /// <summary>
        /// Explicitly switches between Auto, ARFoundation, and NonARTabletop modes at runtime.
        /// </summary>
        public void SetRequestedMode(ArenaPlayMode mode)
        {
            requestedMode = mode;
            ApplyResolvedMode();
        }

        /// <summary>
        /// UI-friendly toggle between Non-AR Tabletop Mode and AR Foundation Mode.
        /// </summary>
        public void ToggleNonARMode()
        {
            SetRequestedMode(_activeMode == ArenaPlayMode.NonARTabletop
                ? ArenaPlayMode.ARFoundation
                : ArenaPlayMode.NonARTabletop);
        }

        public ArenaPlayMode EvaluateEffectiveMode()
        {
            return ResolveEffectiveMode(
                requestedMode,
                Application.isEditor,
                forceNonArInEditor,
                fallbackToTabletopWhenUnsupported,
                ARSession.state);
        }

        /// <summary>
        /// Pure mode-resolution rule exposed for deterministic testing across Editor and device AR states.
        /// </summary>
        public static ArenaPlayMode ResolveEffectiveMode(
            ArenaPlayMode requested,
            bool isEditor,
            bool forceNonArInEditor,
            bool fallbackWhenUnsupported,
            ARSessionState sessionState)
        {
            if (requested == ArenaPlayMode.NonARTabletop)
            {
                return ArenaPlayMode.NonARTabletop;
            }

            if (requested == ArenaPlayMode.Auto && isEditor && forceNonArInEditor)
            {
                return ArenaPlayMode.NonARTabletop;
            }

            if (requested == ArenaPlayMode.ARFoundation)
            {
                if (fallbackWhenUnsupported && sessionState == ARSessionState.Unsupported)
                {
                    return ArenaPlayMode.NonARTabletop;
                }
                return ArenaPlayMode.ARFoundation;
            }

            // Auto on device
            if (fallbackWhenUnsupported && sessionState == ARSessionState.Unsupported)
            {
                return ArenaPlayMode.NonARTabletop;
            }

            return ArenaPlayMode.ARFoundation;
        }

        private void ApplyResolvedMode()
        {
            ArenaPlayMode resolved = EvaluateEffectiveMode();
            bool modeChanged = resolved != _activeMode;
            _activeMode = resolved;

            bool useAr = _activeMode == ArenaPlayMode.ARFoundation;

            if (arSession != null)
            {
                arSession.enabled = useAr;
            }

            if (arPlaneManager != null)
            {
                arPlaneManager.enabled = useAr;
            }

            if (arRaycastManager != null)
            {
                arRaycastManager.enabled = useAr;
            }

            if (arCameraManager != null)
            {
                arCameraManager.enabled = useAr;
            }

            if (arCameraBackground != null)
            {
                arCameraBackground.enabled = useAr;
            }

            if (trackedPoseDriver != null)
            {
                trackedPoseDriver.enabled = useAr;
            }

            Camera activeCam = ConfigureCameras(useAr);
            ArenaVisualController visuals = ResolveArenaVisualController();
            if (visuals != null)
            {
                visuals.SetArPassthroughStageVisuals(useAr);
            }

            if (arenaManager != null)
            {
                arenaManager.SetActiveCamera(activeCam);
                arenaManager.SetActivePlayMode(_activeMode);
                if (useAr && modeChanged && resetPlacementWhenSwitchingToAr)
                {
                    arenaManager.ResetPlacement();
                }
            }

            if (!useAr)
            {
                _pendingArInitialTrackingSync = false;
                _awaitingFirstArFloorSnap = false;
                if (autoPlaceInTabletopMode)
                {
                    PlaceTabletopArenaInFrontOfCamera(activeCam);
                }
            }
            else if (autoPlaceInArCameraView)
            {
                if (modeChanged || arenaManager == null || !arenaManager.IsArenaPlaced)
                {
                    BeginArCameraWorldSpawn(activeCam);
                }
            }

            if (modeChanged)
            {
                OnActiveModeChanged?.Invoke(_activeMode);
            }
        }

        /// <summary>
        /// Immediately spawns or re-centers the opponent cleanly in front of the live AR camera,
        /// settling onto the real tracking pose / detected floor without hiding the opponent.
        /// </summary>
        public void RecenterArArenaInFrontOfCamera()
        {
            Camera activeCam = (xrOrigin != null && xrOrigin.Camera != null)
                ? xrOrigin.Camera
                : (arCamera != null ? arCamera : tabletopCamera);

            if (IsNonARMode)
            {
                PlaceTabletopArenaInFrontOfCamera(activeCam);
                return;
            }

            if (arenaManager != null)
            {
                arenaManager.ResetPlacement();
            }

            BeginArCameraWorldSpawn(activeCam);
        }

        private ArenaVisualController ResolveArenaVisualController()
        {
            if (arenaVisualController == null)
            {
                arenaVisualController = GetComponent<ArenaVisualController>();
                if (arenaVisualController == null)
                {
                    arenaVisualController = FindFirstObjectByType<ArenaVisualController>(FindObjectsInactive.Include);
                }
            }
            return arenaVisualController;
        }

        private void BeginArCameraWorldSpawn(Camera activeCam)
        {
            if (arenaManager != null)
            {
                arenaManager.ResetUserAdjustmentFlag();
            }

            PlaceArArenaInFrontOfCamera(activeCam, snapToPlaneIfFound: true);
            _pendingArInitialTrackingSync = true;
            _awaitingFirstArFloorSnap = snapArToFirstDetectedPlane;
            _arSwitchStartTime = Time.unscaledTime;
            _arSessionTrackingStartTime = -1f;
            _arFloorSnapCheckTimer = 0f;
            _arInitialCamRot = activeCam != null ? activeCam.transform.rotation : Quaternion.identity;
        }

        /// <summary>
        /// If the user rotated or moved away during Setup in AR Mode, recenters the Wizard in front of
        /// the camera at match start unless the user explicitly locked or customized placement.
        /// </summary>
        public void EnsureOpponentInCameraViewIfOffscreen()
        {
            if (IsNonARMode || !autoPlaceInArCameraView)
            {
                return;
            }

            if (arenaManager != null && (arenaManager.IsArenaLocked || arenaManager.HasUserAdjustedPlacement))
            {
                return;
            }

            Camera activeCam = (xrOrigin != null && xrOrigin.Camera != null)
                ? xrOrigin.Camera
                : (arCamera != null ? arCamera : tabletopCamera);
            Transform targetRoot = arenaRoot != null ? arenaRoot : (arenaManager != null ? arenaManager.ArenaRoot : null);
            if (activeCam == null || targetRoot == null)
            {
                return;
            }

            Transform oppAnchor = targetRoot.Find("OpponentAnchor");
            Vector3 targetPos = oppAnchor != null ? oppAnchor.position : targetRoot.position;
            Vector3 toOpp = targetPos - activeCam.transform.position;
            toOpp.y = 0f;
            Vector3 camFlatForward = activeCam.transform.forward;
            camFlatForward.y = 0f;

            if (toOpp.sqrMagnitude < 0.001f || camFlatForward.sqrMagnitude < 0.001f)
            {
                RecenterArArenaInFrontOfCamera();
                return;
            }

            float dot = Vector3.Dot(camFlatForward.normalized, toOpp.normalized);
            if (dot < 0.55f)
            {
                RecenterArArenaInFrontOfCamera();
            }
        }

        private Camera ConfigureCameras(bool useAr)
        {
            if (tabletopCamera != null && tabletopCamera != arCamera)
            {
                tabletopCamera.gameObject.SetActive(!useAr);
                if (arCamera != null)
                {
                    arCamera.gameObject.SetActive(useAr);
                }

                return useAr ? arCamera : tabletopCamera;
            }

            Camera targetCam = (xrOrigin != null && xrOrigin.Camera != null)
                ? xrOrigin.Camera
                : (arCamera != null ? arCamera : tabletopCamera);

            if (targetCam != null)
            {
                if (!useAr)
                {
                    targetCam.clearFlags = CameraClearFlags.SolidColor;
                    if (xrOrigin != null)
                    {
                        xrOrigin.enabled = false;
                        xrOrigin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        if (xrOrigin.CameraFloorOffsetObject != null)
                        {
                            xrOrigin.CameraFloorOffsetObject.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        }
                    }
                    targetCam.transform.SetPositionAndRotation(
                        tabletopCameraPosition,
                        Quaternion.Euler(tabletopCameraEuler));
                    _lastAppliedTabletopAspect = -1f;
                    ApplyTabletopCameraFov(targetCam);
                }
                else
                {
                    if (xrOrigin != null)
                    {
                        xrOrigin.enabled = true;
                        xrOrigin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    }
                    targetCam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    targetCam.fieldOfView = 60f;
                    _lastAppliedTabletopAspect = -1f;
                }
            }

#if UNITY_EDITOR
            _editorSimEnvHiddenOnce = false;
            _editorSimEnvRetryTimer = 0f;
            SetEditorSimulationEnvironmentVisible(useAr);
#endif

            return targetCam;
        }

        private void LateUpdate()
        {
            Camera targetCam = (xrOrigin != null && xrOrigin.Camera != null)
                ? xrOrigin.Camera
                : (arCamera != null ? arCamera : tabletopCamera);

            if (!IsNonARMode)
            {
                UpdateArWorldPlacementSync(targetCam);
                return;
            }

#if UNITY_EDITOR
            if (!_editorSimEnvHiddenOnce)
            {
                _editorSimEnvRetryTimer += Time.unscaledDeltaTime;
                if (_editorSimEnvRetryTimer >= 0.1f)
                {
                    _editorSimEnvRetryTimer = 0f;
                    if (SetEditorSimulationEnvironmentVisible(false))
                    {
                        _editorSimEnvHiddenOnce = true;
                    }
                }
            }
#endif

            if (targetCam == null)
            {
                return;
            }

            if (xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null)
            {
                Transform offsetTr = xrOrigin.CameraFloorOffsetObject.transform;
                if (offsetTr.localPosition.sqrMagnitude > 0.00001f || offsetTr.localRotation != Quaternion.identity)
                {
                    offsetTr.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
            }

            ApplyTabletopCameraFov(targetCam);
        }

        private void UpdateArWorldPlacementSync(Camera activeCam)
        {
            if (activeCam == null || !autoPlaceInArCameraView)
            {
                return;
            }

            if (arenaManager != null && (arenaManager.HasUserAdjustedPlacement || arenaManager.IsArenaLocked))
            {
                _pendingArInitialTrackingSync = false;
                _awaitingFirstArFloorSnap = false;
                return;
            }

            if (_pendingArInitialTrackingSync)
            {
                float elapsed = Time.unscaledTime - _arSwitchStartTime;
                bool sessionTracking = ARSession.state == ARSessionState.SessionTracking;
                if (sessionTracking && _arSessionTrackingStartTime < 0f)
                {
                    _arSessionTrackingStartTime = Time.unscaledTime;
                }

                bool camPoseUpdated = Quaternion.Angle(activeCam.transform.rotation, _arInitialCamRot) > 0.5f ||
                                      activeCam.transform.position.sqrMagnitude > 0.0001f;
                bool postTrackingReady = sessionTracking &&
                                         (camPoseUpdated || (Time.unscaledTime - _arSessionTrackingStartTime) >= 0.30f);

                bool settled = postTrackingReady || elapsed >= 5.0f;
                if (!settled)
                {
                    PlaceArArenaInFrontOfCamera(activeCam, snapToPlaneIfFound: false);
                    return;
                }

                bool snapped = PlaceArArenaInFrontOfCamera(activeCam, snapToPlaneIfFound: snapArToFirstDetectedPlane);
                _pendingArInitialTrackingSync = false;
                if (snapped)
                {
                    _awaitingFirstArFloorSnap = false;
                }
                return;
            }

            if (_awaitingFirstArFloorSnap && arenaManager != null)
            {
                _arFloorSnapCheckTimer += Time.unscaledDeltaTime;
                if (_arFloorSnapCheckTimer < 0.25f)
                {
                    return;
                }
                _arFloorSnapCheckTimer = 0f;

                if (arenaManager.TryGetDetectedPlaneAtViewport(new Vector2(0.5f, 0.35f), 1.4f, 4.5f, out Vector3 planeHit))
                {
                    float deltaY = activeCam.transform.position.y - planeHit.y;
                    if (deltaY >= 0.55f && deltaY <= 1.65f)
                    {
                        Transform targetRoot = arenaRoot != null ? arenaRoot : arenaManager.ArenaRoot;
                        if (targetRoot != null)
                        {
                            Vector3 candidatePos = new Vector3(targetRoot.position.x, planeHit.y, targetRoot.position.z);
                            Transform oppAnchor = targetRoot.Find("OpponentAnchor");
                            Vector3 oppLocal = oppAnchor != null ? oppAnchor.localPosition : new Vector3(0f, 0.005f, 1.14f);
                            Vector3 scaledOppOffset = Vector3.Scale(oppLocal, targetRoot.localScale);
                            Vector3 candidateOppPos = candidatePos + (targetRoot.rotation * scaledOppOffset);
                            Vector3 vp = activeCam.WorldToViewportPoint(candidateOppPos);
                            if (vp.z > 0.5f && vp.y >= 0.24f && vp.y <= 0.65f)
                            {
                                targetRoot.position = candidatePos;
                                _awaitingFirstArFloorSnap = false;
                            }
                        }
                    }
                }
            }
        }

        private bool PlaceArArenaInFrontOfCamera(Camera cam, bool snapToPlaneIfFound)
        {
            Transform targetRoot = arenaRoot != null ? arenaRoot : (arenaManager != null ? arenaManager.ArenaRoot : null);
            if (targetRoot == null)
            {
                return false;
            }

            targetRoot.localScale = new Vector3(arArenaScale, arArenaScale, arArenaScale);

            Transform oppAnchor = targetRoot.Find("OpponentAnchor");
            Transform playerAnchor = targetRoot.Find("PlayerAnchor");
            float localPlayerZ = playerAnchor != null ? playerAnchor.localPosition.z : -1.28f;
            float localOppZ = oppAnchor != null ? oppAnchor.localPosition.z : 1.14f;
            float oppHorizDist = Mathf.Max(1.5f, (localOppZ - localPlayerZ) * arArenaScale);

            Vector3 playerSpotPos;
            Quaternion spawnRot;
            if (cam != null)
            {
                Vector3 flatForward = cam.transform.forward;
                flatForward.y = 0f;
                if (flatForward.sqrMagnitude < 0.0001f)
                {
                    flatForward = Vector3.forward;
                }
                flatForward.Normalize();

                // Anchor the arena right under the player's camera XZ (standing inside the player's circle)
                // and orient the arena floor toward the camera yaw so the Wizard stands directly across the lane.
                float targetGroundY = cam.transform.position.y + arCameraHeightOffsetMeters;
                Ray viewRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.35f, 1f));
                Vector3 rayFlat = viewRay.direction;
                rayFlat.y = 0f;
                float rayHorizMag = rayFlat.magnitude;
                if (rayHorizMag > 0.22f)
                {
                    float pitchAnchoredY = cam.transform.position.y + (viewRay.direction.y / rayHorizMag) * oppHorizDist;
                    targetGroundY = Mathf.Clamp(
                        pitchAnchoredY,
                        cam.transform.position.y - 1.38f,
                        cam.transform.position.y - 0.68f);
                }

                playerSpotPos = new Vector3(cam.transform.position.x, targetGroundY, cam.transform.position.z);
                spawnRot = Quaternion.LookRotation(flatForward, Vector3.up);
            }
            else
            {
                playerSpotPos = new Vector3(0f, arCameraHeightOffsetMeters, -arArenaCenterDistanceMeters);
                spawnRot = Quaternion.identity;
            }

            bool snappedHeightToFloor = false;
            if (snapToPlaneIfFound &&
                arenaManager != null &&
                cam != null &&
                arenaManager.TryGetDetectedPlaneAtViewport(new Vector2(0.5f, 0.35f), 1.4f, 4.5f, out Vector3 planeHit))
            {
                float deltaY = cam.transform.position.y - planeHit.y;
                if (deltaY >= 0.55f && deltaY <= 1.65f)
                {
                    Vector3 flatForward = spawnRot * Vector3.forward;
                    Vector3 candidateOpp = playerSpotPos + flatForward * oppHorizDist;
                    candidateOpp.y = planeHit.y + (oppAnchor != null ? oppAnchor.localPosition.y * arArenaScale : 0.05f * arArenaScale);
                    Vector3 vp = cam.WorldToViewportPoint(candidateOpp);
                    if (vp.z > 0.5f && vp.y >= 0.24f && vp.y <= 0.65f)
                    {
                        playerSpotPos.y = planeHit.y;
                        snappedHeightToFloor = true;
                    }
                }
            }

            if (arenaManager != null)
            {
                arenaManager.PlacePlayerSpotAtWorldPoint(playerSpotPos, spawnRot, lockImmediately: false);
            }
            else
            {
                Vector3 localPlayer = playerAnchor != null ? playerAnchor.localPosition : new Vector3(0f, 0f, -1.25f);
                Vector3 horizOffset = new Vector3(localPlayer.x * arArenaScale, 0f, localPlayer.z * arArenaScale);
                targetRoot.SetPositionAndRotation(playerSpotPos - (spawnRot * horizOffset), spawnRot);
                targetRoot.gameObject.SetActive(true);
            }

            return snappedHeightToFloor;
        }

#if UNITY_EDITOR
        private static bool SetEditorSimulationEnvironmentVisible(bool visible)
        {
            GameObject simEnv = GameObject.Find("DefaultSimulationEnvironment(Clone)");
            if (simEnv == null)
            {
                return false;
            }

            Renderer[] renderers = simEnv.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }

            return true;
        }
#endif

        private void ApplyTabletopCameraFov(Camera cam)
        {
            if (cam == null || cam.orthographic)
            {
                return;
            }

            float aspect = cam.aspect > 0.01f
                ? cam.aspect
                : (Screen.height > 0 ? (float)Screen.width / Screen.height : 1f);

            if (Mathf.Abs(_lastAppliedTabletopAspect - aspect) < 0.005f)
            {
                return;
            }

            _lastAppliedTabletopAspect = aspect;
            cam.fieldOfView = aspect < 1f ? tabletopPortraitFov : tabletopLandscapeFov;
        }

        private void PlaceTabletopArenaInFrontOfCamera(Camera cam)
        {
            Transform targetRoot = arenaRoot != null ? arenaRoot : (arenaManager != null ? arenaManager.ArenaRoot : null);
            if (targetRoot == null)
            {
                return;
            }

            targetRoot.localScale = new Vector3(tabletopArenaScale, tabletopArenaScale, tabletopArenaScale);

            Vector3 playerSpotPos;
            Quaternion spawnRot;

            if (cam != null)
            {
                Vector3 flatForward = cam.transform.forward;
                flatForward.y = 0f;
                if (flatForward.sqrMagnitude < 0.0001f)
                {
                    flatForward = Vector3.forward;
                }
                flatForward.Normalize();

                playerSpotPos = new Vector3(cam.transform.position.x, cam.transform.position.y + tabletopHeightOffsetMeters, cam.transform.position.z);
                spawnRot = Quaternion.LookRotation(flatForward, Vector3.up);
            }
            else
            {
                playerSpotPos = new Vector3(0f, tabletopHeightOffsetMeters, -tabletopDistanceMeters);
                spawnRot = Quaternion.identity;
            }

            if (arenaManager != null)
            {
                arenaManager.PlacePlayerSpotAtWorldPoint(playerSpotPos, spawnRot, lockImmediatelyInTabletopMode);
            }
            else
            {
                Transform playerAnchor = targetRoot.Find("PlayerAnchor");
                Vector3 localPlayer = playerAnchor != null ? playerAnchor.localPosition : new Vector3(0f, 0f, -1.28f);
                Vector3 horizOffset = new Vector3(localPlayer.x * tabletopArenaScale, 0f, localPlayer.z * tabletopArenaScale);
                targetRoot.SetPositionAndRotation(playerSpotPos - (spawnRot * horizOffset), spawnRot);
                targetRoot.gameObject.SetActive(true);
            }
        }

        private void HandleArSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            if (args.state == ARSessionState.Unsupported &&
                fallbackToTabletopWhenUnsupported &&
                _activeMode != ArenaPlayMode.NonARTabletop)
            {
                ApplyResolvedMode();
            }
        }
    }
}

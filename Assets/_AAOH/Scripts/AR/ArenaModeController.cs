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
        [SerializeField] private ArenaPlayMode requestedMode = ArenaPlayMode.Auto;
        [Tooltip("When true, forces Non-AR Tabletop Mode in the Unity Editor for instant playtesting.")]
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
        [SerializeField] private bool resetPlacementWhenSwitchingToAr = true;

        [Header("Non-AR Tabletop Rig")]
        [Tooltip("Optional dedicated camera for Tabletop mode. When null, positions the main/AR camera cleanly.")]
        [SerializeField] private Camera tabletopCamera = null;
        [SerializeField] private Vector3 tabletopCameraPosition = new Vector3(0f, 1.45f, -2.6f);
        [SerializeField] private Vector3 tabletopCameraEuler = new Vector3(18f, 0f, 0f);
        [Min(0.5f)] [SerializeField] private float tabletopDistanceMeters = 2.6f;
        [SerializeField] private float tabletopHeightOffsetMeters = -0.35f;
        [Min(0.1f)] [SerializeField] private float tabletopArenaScale = 1.0f;
        [SerializeField] private bool autoPlaceInTabletopMode = true;
        [SerializeField] private bool lockImmediatelyInTabletopMode = false;

        [Header("Arena References")]
        [SerializeField] private ARArenaManager arenaManager = null;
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

            if (arenaManager != null)
            {
                arenaManager.SetActiveCamera(activeCam);
                arenaManager.SetActivePlayMode(_activeMode);
                if (useAr && modeChanged && resetPlacementWhenSwitchingToAr)
                {
                    arenaManager.ResetPlacement();
                }
            }

            if (!useAr && autoPlaceInTabletopMode)
            {
                PlaceTabletopArenaInFrontOfCamera(activeCam);
            }

            if (modeChanged)
            {
                OnActiveModeChanged?.Invoke(_activeMode);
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
                        xrOrigin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    }
                    targetCam.transform.SetPositionAndRotation(
                        tabletopCameraPosition,
                        Quaternion.Euler(tabletopCameraEuler));
                }
                else
                {
                    if (xrOrigin != null)
                    {
                        xrOrigin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    }
                    targetCam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
            }

            return targetCam;
        }

        private void PlaceTabletopArenaInFrontOfCamera(Camera cam)
        {
            Transform targetRoot = arenaRoot != null ? arenaRoot : (arenaManager != null ? arenaManager.ArenaRoot : null);
            if (targetRoot == null)
            {
                return;
            }

            Vector3 spawnPos;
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

                spawnPos = cam.transform.position + flatForward * tabletopDistanceMeters;
                spawnPos.y = cam.transform.position.y + tabletopHeightOffsetMeters;
                spawnRot = Quaternion.LookRotation(-flatForward, Vector3.up);
            }
            else
            {
                spawnPos = new Vector3(0f, 0f, tabletopDistanceMeters);
                spawnRot = Quaternion.identity;
            }

            targetRoot.localScale = new Vector3(tabletopArenaScale, tabletopArenaScale, tabletopArenaScale);

            if (arenaManager != null)
            {
                arenaManager.PlaceArenaAtPose(new Pose(spawnPos, spawnRot), lockImmediatelyInTabletopMode);
            }
            else
            {
                targetRoot.SetPositionAndRotation(spawnPos, spawnRot);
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

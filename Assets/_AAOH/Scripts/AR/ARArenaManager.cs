using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace AAOH.AR
{
    /// <summary>
    /// Manages mobile AR horizontal plane detection, tap-to-place arena anchoring,
    /// one-finger drag repositioning, two-finger pinch scaling, two-finger twist rotation,
    /// and locking the arena prior to combat—without desktop gizmos or ARMagicBar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARArenaManager : MonoBehaviour
    {
        [Header("AR Foundation Dependencies")]
        [SerializeField] private ARPlaneManager planeManager = null;
        [SerializeField] private ARRaycastManager raycastManager = null;
        [SerializeField] private Camera activeCamera = null;

        [Header("Arena Root & Placement")]
        [SerializeField] private Transform arenaRoot = null;
        [SerializeField] private Transform playerAnchor = null;
        [SerializeField] private Transform opponentAnchor = null;
        [SerializeField] private bool hideArenaUntilPlaced = false;
        [SerializeField] private bool keepPlaneVisualsHiddenInAr = true;

        [Header("Scale & Gesture Tuning")]
        [Min(0.1f)] [SerializeField] private float minArenaScale = 0.35f;
        [Min(0.2f)] [SerializeField] private float maxArenaScale = 2.50f;
        [Range(0.25f, 3f)] [SerializeField] private float twistSensitivity = 1.0f;
        [Min(1.0f)] [SerializeField] private float minArPlacementDistanceMeters = 2.40f;
        [Min(0.1f)] [SerializeField] private float tabletopFallbackDragMaxDistance = 12f;

        private readonly List<ARRaycastHit> _arRaycastHits = new List<ARRaycastHit>(8);
        private readonly List<EnhancedTouch> _validTouches = new List<EnhancedTouch>(4);
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(16);
        private PointerEventData _reusablePointerData;

        private ArenaPlacementState _placementState = ArenaPlacementState.SearchingPlane;
        private ArenaPlayMode _activePlayMode = ArenaPlayMode.NonARTabletop;
        private bool _hasDetectedHorizontalPlane;
        private bool _isDraggingSingleFinger;
        private bool _wasTwoFingerGestureActive;
        private bool _hasUserAdjustedPlacement;
        private bool _touchStartedOverUi;
        private bool _hasDraggedThisTouch;
        private Vector2 _touchDownScreenPos;

        public ArenaPlacementState PlacementState => _placementState;
        public bool IsArenaPlaced => _placementState == ArenaPlacementState.PlacedAdjustable || _placementState == ArenaPlacementState.Locked;
        public bool IsArenaLocked => _placementState == ArenaPlacementState.Locked;
        public bool HasUserAdjustedPlacement => _hasUserAdjustedPlacement;
        public Transform ArenaRoot => arenaRoot;

        public event Action<ArenaPlacementState> OnPlacementStateChanged;
        public event Action<Pose> OnArenaPlaced;
        public event Action<bool> OnArenaLockChanged;

        private void Awake()
        {
            if (activeCamera == null)
            {
                activeCamera = Camera.main;
            }

            if (arenaRoot != null && hideArenaUntilPlaced && _activePlayMode == ArenaPlayMode.ARFoundation)
            {
                arenaRoot.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            SubscribePlaneEvents();
            SyncPlaneDetectionState();
        }

        private void OnDisable()
        {
            UnsubscribePlaneEvents();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (_placementState == ArenaPlacementState.Locked || _activePlayMode == ArenaPlayMode.NonARTabletop)
            {
                _isDraggingSingleFinger = false;
                _wasTwoFingerGestureActive = false;
                return;
            }

            ProcessTouchGestures();

            if (Application.isEditor)
            {
                ProcessEditorMouseFallback();
            }
        }

        public void SetActivePlayMode(ArenaPlayMode resolvedMode)
        {
            _activePlayMode = resolvedMode;
            _isDraggingSingleFinger = false;
            _wasTwoFingerGestureActive = false;

            if (resolvedMode == ArenaPlayMode.NonARTabletop)
            {
                SetPlanesVisible(false);
                if (planeManager != null)
                {
                    planeManager.enabled = false;
                }

                if (_placementState == ArenaPlacementState.SearchingPlane)
                {
                    SetPlacementState(ArenaPlacementState.ReadyToPlace);
                }
            }
            else
            {
                if (planeManager != null)
                {
                    planeManager.enabled = true;
                    planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
                }

                SyncPlaneDetectionState();
                SetPlanesVisible(!keepPlaneVisualsHiddenInAr && _placementState != ArenaPlacementState.Locked && !IsArenaPlaced);

                if (arenaRoot != null && hideArenaUntilPlaced && !IsArenaPlaced)
                {
                    arenaRoot.gameObject.SetActive(false);
                }
            }
        }

        public void SetActiveCamera(Camera cam)
        {
            if (cam != null)
            {
                activeCamera = cam;
            }
        }

        public void SetOpponentAnchor(Transform anchor)
        {
            opponentAnchor = anchor;
        }

        public void ResetUserAdjustmentFlag()
        {
            _hasUserAdjustedPlacement = false;
        }

        /// <summary>
        /// Places or repositions the arena so PlayerAnchor (the player's designated circle spot)
        /// aligns horizontally with <paramref name="playerSpotWorldPos"/> while the arena floor sits
        /// at <c>playerSpotWorldPos.y</c> and extends forward along <paramref name="arenaYawRotation"/>
        /// toward the Opponent Wizard.
        /// </summary>
        public void PlacePlayerSpotAtWorldPoint(Vector3 playerSpotWorldPos, Quaternion arenaYawRotation, bool lockImmediately = false)
        {
            if (arenaRoot == null)
            {
                PlaceArenaAtPose(new Pose(playerSpotWorldPos, arenaYawRotation), lockImmediately);
                return;
            }

            Transform pAnchor = ResolvePlayerAnchor();
            Vector3 localPlayer = pAnchor != null ? pAnchor.localPosition : new Vector3(0f, 0f, -1.25f);
            Vector3 scaledHorizontalOffset = new Vector3(
                localPlayer.x * arenaRoot.localScale.x,
                0f,
                localPlayer.z * arenaRoot.localScale.z);
            Vector3 rootPos = playerSpotWorldPos - (arenaYawRotation * scaledHorizontalOffset);
            PlaceArenaAtPose(new Pose(rootPos, arenaYawRotation), lockImmediately);
        }

        /// <summary>
        /// Places the entire 3D arena centered directly at a world coordinate and facing the given yaw rotation.
        /// Used by Pokemon GO-style initial AR framing and floor-plane relocation so the whole colosseum fits in view.
        /// </summary>
        public void PlaceArenaCenterAtWorldPoint(Vector3 arenaCenterWorldPos, Quaternion arenaYawRotation, bool lockImmediately = false)
        {
            PlaceArenaAtPose(new Pose(arenaCenterWorldPos, arenaYawRotation), lockImmediately);
        }

        /// <summary>
        /// Places or repositions the arena so the opponent stands at <paramref name="opponentWorldPos"/>,
        /// facing back toward the camera (Pokemon GO style encounter positioning).
        /// </summary>
        public void PlaceOpponentAtWorldPoint(Vector3 opponentWorldPos, Quaternion arenaYawRotation, bool lockImmediately = false)
        {
            if (arenaRoot == null)
            {
                PlaceArenaAtPose(new Pose(opponentWorldPos, arenaYawRotation), lockImmediately);
                return;
            }

            Transform opp = ResolveOpponentAnchor();
            if (opp != null)
            {
                Vector3 scaledOffset = Vector3.Scale(opp.localPosition, arenaRoot.localScale);
                Vector3 rootPos = opponentWorldPos - (arenaYawRotation * scaledOffset);
                PlaceArenaAtPose(new Pose(rootPos, arenaYawRotation), lockImmediately);
            }
            else
            {
                PlaceArenaAtPose(new Pose(opponentWorldPos, arenaYawRotation), lockImmediately);
            }
        }

        /// <summary>
        /// Attempts a horizontal AR plane raycast from a normalized viewport point (e.g., 0.5, 0.38).
        /// </summary>
        public bool TryGetDetectedPlaneAtViewport(Vector2 normalizedViewport, float minDistMeters, float maxDistMeters, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            if (raycastManager == null || activeCamera == null)
            {
                return false;
            }

            Vector2 screenPoint = new Vector2(
                Mathf.Clamp01(normalizedViewport.x) * Screen.width,
                Mathf.Clamp01(normalizedViewport.y) * Screen.height);

            _arRaycastHits.Clear();
            if (raycastManager.Raycast(screenPoint, _arRaycastHits, TrackableType.PlaneWithinPolygon) && _arRaycastHits.Count > 0)
            {
                for (int i = 0; i < _arRaycastHits.Count; i++)
                {
                    Vector3 candidate = _arRaycastHits[i].pose.position;
                    float dist = Vector3.Distance(activeCamera.transform.position, candidate);
                    if (dist >= minDistMeters && dist <= maxDistMeters)
                    {
                        worldPoint = candidate;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Places or repositions the arena at an explicit world pose (used by AR tap and Non-AR Tabletop setup).
        /// </summary>
        public void PlaceArenaAtPose(Pose worldPose, bool lockImmediately = false)
        {
            if (arenaRoot == null)
            {
                return;
            }

            arenaRoot.SetPositionAndRotation(worldPose.position, worldPose.rotation);
            if (!arenaRoot.gameObject.activeSelf)
            {
                arenaRoot.gameObject.SetActive(true);
            }

            SetPlacementState(lockImmediately ? ArenaPlacementState.Locked : ArenaPlacementState.PlacedAdjustable);
            OnArenaPlaced?.Invoke(worldPose);

            if (lockImmediately)
            {
                ApplyLockState(true);
            }
        }

        /// <summary>
        /// Locks arena position/scale/rotation and disables AR plane rendering for distraction-free combat.
        /// </summary>
        public void LockArena()
        {
            if (!IsArenaPlaced || _placementState == ArenaPlacementState.Locked)
            {
                return;
            }

            SetPlacementState(ArenaPlacementState.Locked);
            ApplyLockState(true);
        }

        /// <summary>
        /// Re-enables 1-finger drag, 2-finger pinch scale, and 2-finger twist rotation adjustments.
        /// </summary>
        public void UnlockArena()
        {
            if (_placementState != ArenaPlacementState.Locked)
            {
                return;
            }

            SetPlacementState(ArenaPlacementState.PlacedAdjustable);
            ApplyLockState(false);
        }

        public void ToggleArenaLock()
        {
            if (_placementState == ArenaPlacementState.Locked)
            {
                UnlockArena();
            }
            else if (IsArenaPlaced)
            {
                LockArena();
            }
        }

        /// <summary>
        /// Clears placement so the user can pick a fresh surface or recenter in camera view.
        /// </summary>
        public void ResetPlacement()
        {
            _isDraggingSingleFinger = false;
            _wasTwoFingerGestureActive = false;
            _hasUserAdjustedPlacement = false;

            if (_activePlayMode == ArenaPlayMode.ARFoundation)
            {
                if (arenaRoot != null && hideArenaUntilPlaced)
                {
                    arenaRoot.gameObject.SetActive(false);
                }

                ApplyLockState(false);
                SyncPlaneDetectionState();
                if (hideArenaUntilPlaced)
                {
                    SetPlacementState(_hasDetectedHorizontalPlane ? ArenaPlacementState.ReadyToPlace : ArenaPlacementState.SearchingPlane);
                }
                else
                {
                    SetPlacementState(ArenaPlacementState.PlacedAdjustable);
                }
            }
            else
            {
                SetPlacementState(ArenaPlacementState.PlacedAdjustable);
            }
        }

        private void ProcessTouchGestures()
        {
            var activeTouches = EnhancedTouch.activeTouches;
            if (activeTouches.Count == 0)
            {
                _isDraggingSingleFinger = false;
                _wasTwoFingerGestureActive = false;
                _touchStartedOverUi = false;
                _hasDraggedThisTouch = false;
                return;
            }

            _validTouches.Clear();
            for (int i = 0; i < activeTouches.Count; i++)
            {
                EnhancedTouch t = activeTouches[i];
                if (t.phase == InputTouchPhase.Began)
                {
                    if (IsScreenPointOverUI(t.screenPosition, t.touchId))
                    {
                        if (activeTouches.Count == 1)
                        {
                            _touchStartedOverUi = true;
                        }
                        continue;
                    }

                    if (activeTouches.Count == 1)
                    {
                        _touchStartedOverUi = false;
                    }
                }

                if (_touchStartedOverUi)
                {
                    continue;
                }

                _validTouches.Add(t);
            }

            if (_validTouches.Count >= 2 && IsArenaPlaced)
            {
                _isDraggingSingleFinger = false;
                HandleTwoFingerPinchAndTwist(_validTouches[0], _validTouches[1]);
                _wasTwoFingerGestureActive = true;
                return;
            }

            // Prevent accidental 1-finger jump right after lifting one finger of a 2-finger gesture
            if (_wasTwoFingerGestureActive)
            {
                if (activeTouches.Count <= 1)
                {
                    _wasTwoFingerGestureActive = false;
                }
                return;
            }

            if (_validTouches.Count == 1)
            {
                HandleSingleTouch(_validTouches[0]);
            }
        }

        private void HandleSingleTouch(EnhancedTouch touch)
        {
            if (touch.phase == InputTouchPhase.Began)
            {
                _touchDownScreenPos = touch.screenPosition;
                _hasDraggedThisTouch = false;

                if (!IsArenaPlaced)
                {
                    TryPlaceFromScreenPoint(touch.screenPosition);
                }
                else
                {
                    _isDraggingSingleFinger = true;
                }
            }
            else if ((touch.phase == InputTouchPhase.Moved || touch.phase == InputTouchPhase.Stationary) &&
                     _isDraggingSingleFinger &&
                     IsArenaPlaced)
            {
                if (!_hasDraggedThisTouch && Vector2.Distance(touch.screenPosition, _touchDownScreenPos) > 14f)
                {
                    _hasDraggedThisTouch = true;
                }

                if (_hasDraggedThisTouch)
                {
                    _hasUserAdjustedPlacement = true;
                    TryRepositionFromScreenPoint(touch.screenPosition);
                }
            }
            else if ((touch.phase == InputTouchPhase.Ended || touch.phase == InputTouchPhase.Canceled))
            {
                if (touch.phase == InputTouchPhase.Ended && !_hasDraggedThisTouch && !IsScreenPointOverUI(touch.screenPosition, touch.touchId))
                {
                    _hasUserAdjustedPlacement = true;
                    TryPlaceFromScreenPoint(touch.screenPosition);
                }

                _isDraggingSingleFinger = false;
                _hasDraggedThisTouch = false;
            }
        }

        private void HandleTwoFingerPinchAndTwist(EnhancedTouch t0, EnhancedTouch t1)
        {
            if (arenaRoot == null)
            {
                return;
            }

            Vector2 prev0 = t0.screenPosition - t0.delta;
            Vector2 prev1 = t1.screenPosition - t1.delta;

            if (ArenaGestureEvaluator.EvaluateTwoFingerGesture(
                prev0, t0.screenPosition,
                prev1, t1.screenPosition,
                out float scaleFactor,
                out float deltaYawDegrees))
            {
                _hasUserAdjustedPlacement = true;
                ArenaGestureEvaluator.ApplyClampedUniformScale(arenaRoot, scaleFactor, minArenaScale, maxArenaScale);
                arenaRoot.Rotate(Vector3.up, -deltaYawDegrees * twistSensitivity, Space.World);
            }
        }

        private void ProcessEditorMouseFallback()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || EnhancedTouch.activeTouches.Count > 0)
            {
                return;
            }

            if (!IsArenaPlaced)
            {
                if (mouse.leftButton.wasPressedThisFrame && !IsScreenPointOverUI(mouse.position.ReadValue(), -1))
                {
                    _hasUserAdjustedPlacement = true;
                    TryPlaceFromScreenPoint(mouse.position.ReadValue());
                }
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !IsScreenPointOverUI(mouse.position.ReadValue(), -1))
            {
                _isDraggingSingleFinger = true;
                _hasDraggedThisTouch = false;
                _touchDownScreenPos = mouse.position.ReadValue();
            }
            else if (mouse.leftButton.isPressed && _isDraggingSingleFinger)
            {
                Vector2 curPos = mouse.position.ReadValue();
                if (!_hasDraggedThisTouch && Vector2.Distance(curPos, _touchDownScreenPos) > 10f)
                {
                    _hasDraggedThisTouch = true;
                }

                if (_hasDraggedThisTouch)
                {
                    _hasUserAdjustedPlacement = true;
                    TryRepositionFromScreenPoint(curPos);
                }
            }
            else if (mouse.leftButton.wasReleasedThisFrame && _isDraggingSingleFinger)
            {
                if (!_hasDraggedThisTouch && !IsScreenPointOverUI(mouse.position.ReadValue(), -1))
                {
                    _hasUserAdjustedPlacement = true;
                    TryPlaceFromScreenPoint(mouse.position.ReadValue());
                }
                _isDraggingSingleFinger = false;
                _hasDraggedThisTouch = false;
            }

            if (mouse.rightButton.isPressed && arenaRoot != null && !IsScreenPointOverUI(mouse.position.ReadValue(), -1))
            {
                float deltaX = mouse.delta.ReadValue().x;
                if (Mathf.Abs(deltaX) > 0.01f)
                {
                    _hasUserAdjustedPlacement = true;
                    arenaRoot.Rotate(Vector3.up, -deltaX * 0.25f * twistSensitivity, Space.World);
                }
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f && arenaRoot != null)
            {
                _hasUserAdjustedPlacement = true;
                float factor = 1f + Mathf.Clamp(scrollY * 0.001f, -0.15f, 0.15f);
                ArenaGestureEvaluator.ApplyClampedUniformScale(arenaRoot, factor, minArenaScale, maxArenaScale);
            }
        }

        public bool TryPlaceFromScreenPoint(Vector2 screenPoint)
        {
            if (TryGetPlacementPoint(screenPoint, requireDetectedArPlane: false, out Vector3 hitPoint))
            {
                Quaternion facingRot = ComputeCameraFacingYaw(hitPoint);
                if (_activePlayMode == ArenaPlayMode.ARFoundation && activeCamera != null)
                {
                    Vector3 camPos = activeCamera.transform.position;
                    PlacePlayerSpotAtWorldPoint(new Vector3(camPos.x, hitPoint.y, camPos.z), facingRot, lockImmediately: false);
                }
                else
                {
                    hitPoint = ClampMinimumArDistance(hitPoint);
                    PlaceArenaCenterAtWorldPoint(hitPoint, facingRot, lockImmediately: false);
                }
                return true;
            }

            return false;
        }

        private void TryRepositionFromScreenPoint(Vector2 screenPoint)
        {
            if (arenaRoot == null)
            {
                return;
            }

            if (TryGetPlacementPoint(screenPoint, requireDetectedArPlane: false, out Vector3 hitPoint))
            {
                Quaternion facingRot = ComputeCameraFacingYaw(hitPoint);
                if (_activePlayMode == ArenaPlayMode.ARFoundation && activeCamera != null)
                {
                    Vector3 camPos = activeCamera.transform.position;
                    PlacePlayerSpotAtWorldPoint(new Vector3(camPos.x, hitPoint.y, camPos.z), facingRot, lockImmediately: false);
                }
                else
                {
                    hitPoint = ClampMinimumArDistance(hitPoint);
                    PlaceArenaCenterAtWorldPoint(hitPoint, facingRot, lockImmediately: false);
                }
            }
        }

        private Vector3 ClampMinimumArDistance(Vector3 worldPoint)
        {
            if (_activePlayMode != ArenaPlayMode.ARFoundation || activeCamera == null)
            {
                return worldPoint;
            }

            Vector3 camPos = activeCamera.transform.position;
            Vector3 flatOffset = worldPoint - camPos;
            flatOffset.y = 0f;
            float dist = flatOffset.magnitude;
            if (dist < minArPlacementDistanceMeters)
            {
                Vector3 dir = dist > 0.001f ? flatOffset / dist : activeCamera.transform.forward;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
                worldPoint.x = camPos.x + dir.x * minArPlacementDistanceMeters;
                worldPoint.z = camPos.z + dir.z * minArPlacementDistanceMeters;
            }

            return worldPoint;
        }

        private Transform ResolvePlayerAnchor()
        {
            if (playerAnchor != null)
            {
                return playerAnchor;
            }

            if (arenaRoot != null)
            {
                playerAnchor = arenaRoot.Find("PlayerAnchor");
            }

            return playerAnchor;
        }

        private Transform ResolveOpponentAnchor()
        {
            if (opponentAnchor != null)
            {
                return opponentAnchor;
            }

            if (arenaRoot != null)
            {
                opponentAnchor = arenaRoot.Find("OpponentAnchor");
            }

            return opponentAnchor;
        }

        private bool TryGetPlacementPoint(Vector2 screenPoint, bool requireDetectedArPlane, out Vector3 worldPoint)
        {
            if (_activePlayMode == ArenaPlayMode.ARFoundation && raycastManager != null)
            {
                _arRaycastHits.Clear();
                if (raycastManager.Raycast(screenPoint, _arRaycastHits, TrackableType.PlaneWithinPolygon) && _arRaycastHits.Count > 0)
                {
                    worldPoint = _arRaycastHits[0].pose.position;
                    return true;
                }

                if (requireDetectedArPlane)
                {
                    worldPoint = Vector3.zero;
                    return false;
                }
            }

            // Fallback horizontal plane at current Wizard floor height (for Tabletop mode or instant AR placement without waiting on plane meshes)
            if (activeCamera != null)
            {
                Transform opp = ResolveOpponentAnchor();
                float planeY = opp != null
                    ? opp.position.y
                    : (arenaRoot != null ? arenaRoot.position.y : 0f);
                var horizontalPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
                Ray ray = activeCamera.ScreenPointToRay(screenPoint);
                if (horizontalPlane.Raycast(ray, out float enter) && enter > 0.75f && enter <= tabletopFallbackDragMaxDistance)
                {
                    worldPoint = ray.GetPoint(enter);
                    return true;
                }
            }

            worldPoint = Vector3.zero;
            return false;
        }

        private Quaternion ComputeCameraFacingYaw(Vector3 worldPoint)
        {
            if (activeCamera == null)
            {
                return Quaternion.identity;
            }

            // Orient the arena lane away from the player camera (+Z toward OpponentAnchor, -Z toward PlayerAnchor).
            Vector3 awayFromCam = worldPoint - activeCamera.transform.position;
            awayFromCam.y = 0f;
            return awayFromCam.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(awayFromCam.normalized, Vector3.up)
                : Quaternion.identity;
        }

        private void ApplyLockState(bool locked)
        {
            if (_activePlayMode == ArenaPlayMode.ARFoundation)
            {
                if (planeManager != null)
                {
                    planeManager.enabled = !locked;
                }
                SetPlanesVisible(!keepPlaneVisualsHiddenInAr && !locked && !IsArenaPlaced);
            }

            OnArenaLockChanged?.Invoke(locked);
        }

        private void SetPlanesVisible(bool visible)
        {
            if (planeManager == null)
            {
                return;
            }

            // Keep ARPlane components active for background floor raycasting, and toggle only visuals
            // so ARPlaneMeshVisualizer cannot re-enable cyan polygons over the real camera feed.
            foreach (ARPlane plane in planeManager.trackables)
            {
                SetPlaneVisualEnabled(plane, visible);
            }
        }

        private void SubscribePlaneEvents()
        {
            if (planeManager != null)
            {
                planeManager.trackablesChanged.RemoveListener(HandleTrackablesChanged);
                planeManager.trackablesChanged.AddListener(HandleTrackablesChanged);
            }
        }

        private void UnsubscribePlaneEvents()
        {
            if (planeManager != null)
            {
                planeManager.trackablesChanged.RemoveListener(HandleTrackablesChanged);
            }
        }

        private void HandleTrackablesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            SyncPlaneDetectionState();
            if (_activePlayMode == ArenaPlayMode.ARFoundation &&
                (keepPlaneVisualsHiddenInAr || _placementState == ArenaPlacementState.Locked || IsArenaPlaced))
            {
                HidePlanesInArgs(args.added);
                HidePlanesInArgs(args.updated);
            }
        }

        private static void HidePlanesInArgs(IReadOnlyList<ARPlane> planes)
        {
            if (planes == null)
            {
                return;
            }

            for (int i = 0; i < planes.Count; i++)
            {
                SetPlaneVisualEnabled(planes[i], false);
            }
        }

        private static void SetPlaneVisualEnabled(ARPlane plane, bool visible)
        {
            if (plane == null)
            {
                return;
            }

            ARPlaneMeshVisualizer[] visualizers = plane.GetComponentsInChildren<ARPlaneMeshVisualizer>(true);
            for (int i = 0; i < visualizers.Length; i++)
            {
                if (visualizers[i] != null && visualizers[i].enabled != visible)
                {
                    visualizers[i].enabled = visible;
                }
            }

            Renderer[] renderers = plane.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled != visible)
                {
                    renderers[i].enabled = visible;
                }
            }
        }

        private void SyncPlaneDetectionState()
        {
            if (planeManager == null)
            {
                _hasDetectedHorizontalPlane = false;
                return;
            }

            _hasDetectedHorizontalPlane = planeManager.trackables.count > 0;
            if (_activePlayMode == ArenaPlayMode.ARFoundation && !IsArenaPlaced)
            {
                SetPlacementState(_hasDetectedHorizontalPlane
                    ? ArenaPlacementState.ReadyToPlace
                    : ArenaPlacementState.SearchingPlane);
            }
        }

        private void SetPlacementState(ArenaPlacementState newState)
        {
            if (_placementState == newState)
            {
                return;
            }

            _placementState = newState;
            OnPlacementStateChanged?.Invoke(newState);
        }

        private bool IsScreenPointOverUI(Vector2 screenPos, int pointerId)
        {
            EventSystem es = EventSystem.current;
            if (es == null)
            {
                return false;
            }

            if (pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject())
            {
                return true;
            }

            // InputSystemUIInputModule can miss EnhancedTouch pointerId on Began/Ended frames,
            // so explicitly raycast GraphicRaycasters at screenPos with a reusable buffer.
            if (_reusablePointerData == null)
            {
                _reusablePointerData = new PointerEventData(es);
            }

            _reusablePointerData.Reset();
            _reusablePointerData.position = screenPos;
            _uiRaycastResults.Clear();
            es.RaycastAll(_reusablePointerData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }
    }
}

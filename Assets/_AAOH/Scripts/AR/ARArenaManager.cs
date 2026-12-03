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
        [SerializeField] private bool hideArenaUntilPlaced = true;

        [Header("Scale & Gesture Tuning")]
        [Min(0.1f)] [SerializeField] private float minArenaScale = 0.35f;
        [Min(0.2f)] [SerializeField] private float maxArenaScale = 2.50f;
        [Range(0.25f, 3f)] [SerializeField] private float twistSensitivity = 1.0f;
        [Min(0.1f)] [SerializeField] private float tabletopFallbackDragMaxDistance = 12f;

        private readonly List<ARRaycastHit> _arRaycastHits = new List<ARRaycastHit>(8);
        private readonly List<EnhancedTouch> _validTouches = new List<EnhancedTouch>(4);

        private ArenaPlacementState _placementState = ArenaPlacementState.SearchingPlane;
        private ArenaPlayMode _activePlayMode = ArenaPlayMode.NonARTabletop;
        private bool _hasDetectedHorizontalPlane;
        private bool _isDraggingSingleFinger;
        private bool _wasTwoFingerGestureActive;

        public ArenaPlacementState PlacementState => _placementState;
        public bool IsArenaPlaced => _placementState == ArenaPlacementState.PlacedAdjustable || _placementState == ArenaPlacementState.Locked;
        public bool IsArenaLocked => _placementState == ArenaPlacementState.Locked;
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
                SetPlanesVisible(_placementState != ArenaPlacementState.Locked);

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
        /// Clears placement so the user can pick a fresh surface via tap-to-place.
        /// </summary>
        public void ResetPlacement()
        {
            _isDraggingSingleFinger = false;
            _wasTwoFingerGestureActive = false;

            if (_activePlayMode == ArenaPlayMode.ARFoundation)
            {
                if (arenaRoot != null && hideArenaUntilPlaced)
                {
                    arenaRoot.gameObject.SetActive(false);
                }

                ApplyLockState(false);
                SyncPlaneDetectionState();
                SetPlacementState(_hasDetectedHorizontalPlane ? ArenaPlacementState.ReadyToPlace : ArenaPlacementState.SearchingPlane);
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
                return;
            }

            _validTouches.Clear();
            for (int i = 0; i < activeTouches.Count; i++)
            {
                EnhancedTouch t = activeTouches[i];
                if (t.phase == InputTouchPhase.Ended || t.phase == InputTouchPhase.Canceled)
                {
                    continue;
                }

                if (t.phase == InputTouchPhase.Began && IsPointerOverUI(t.touchId))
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
                TryRepositionFromScreenPoint(touch.screenPosition);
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
                if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI(-1))
                {
                    TryPlaceFromScreenPoint(mouse.position.ReadValue());
                }
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI(-1))
            {
                _isDraggingSingleFinger = true;
            }
            else if (mouse.leftButton.isPressed && _isDraggingSingleFinger)
            {
                TryRepositionFromScreenPoint(mouse.position.ReadValue());
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDraggingSingleFinger = false;
            }

            if (mouse.rightButton.isPressed && arenaRoot != null && !IsPointerOverUI(-1))
            {
                float deltaX = mouse.delta.ReadValue().x;
                if (Mathf.Abs(deltaX) > 0.01f)
                {
                    arenaRoot.Rotate(Vector3.up, -deltaX * 0.25f * twistSensitivity, Space.World);
                }
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f && arenaRoot != null)
            {
                float factor = 1f + Mathf.Clamp(scrollY * 0.001f, -0.15f, 0.15f);
                ArenaGestureEvaluator.ApplyClampedUniformScale(arenaRoot, factor, minArenaScale, maxArenaScale);
            }
        }

        public bool TryPlaceFromScreenPoint(Vector2 screenPoint)
        {
            if (TryGetPlacementPoint(screenPoint, requireDetectedArPlane: true, out Vector3 hitPoint))
            {
                Quaternion facingRot = ComputeCameraFacingYaw(hitPoint);
                PlaceArenaAtPose(new Pose(hitPoint, facingRot), lockImmediately: false);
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
                arenaRoot.position = hitPoint;
            }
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

            // Fallback horizontal plane at current arena Y height (for Tabletop mode or smooth drag between AR plane edges)
            if (activeCamera != null)
            {
                float planeY = arenaRoot != null ? arenaRoot.position.y : 0f;
                var horizontalPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
                Ray ray = activeCamera.ScreenPointToRay(screenPoint);
                if (horizontalPlane.Raycast(ray, out float enter) && enter > 0.1f && enter <= tabletopFallbackDragMaxDistance)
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
                SetPlanesVisible(!locked);
            }

            OnArenaLockChanged?.Invoke(locked);
        }

        private void SetPlanesVisible(bool visible)
        {
            if (planeManager == null)
            {
                return;
            }

            planeManager.SetTrackablesActive(visible);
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

        private static bool IsPointerOverUI(int pointerId)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}

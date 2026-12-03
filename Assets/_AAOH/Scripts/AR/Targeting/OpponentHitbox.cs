using System;
using UnityEngine;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Authoritative opponent spatial hitbox for touch/raycast targeting and projectile triggers.
    /// Driven by an OpponentTrackingSourceBehaviour so a temporary sprite stand-in can be
    /// swapped seamlessly for real-time person detection with zero downstream changes.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class OpponentHitbox : MonoBehaviour
    {
        private static readonly Vector3[] LocalCornerBuffer = new Vector3[8];
        private readonly Vector3[] _wireframePointBuffer = new Vector3[16];

        [Header("Tracking Source")]
        [Tooltip("Active tracking source driving pose and bounds (Sprite stand-in or Real-Time Person Detector).")]
        [SerializeField] private OpponentTrackingSourceBehaviour trackingSource = null;
        [Tooltip("Optional stand-in source to auto-hide if a real-time person detector source becomes active.")]
        [SerializeField] private SpriteOpponentStandInSource temporarySpriteSource = null;
        [SerializeField] private bool syncTransformFromSource = false;

        [Header("Hitbox Configuration")]
        [Range(0f, 1f)] [SerializeField] private float minimumTrackingConfidence = 0.25f;
        [SerializeField] private bool useTriggerCollider = true;
        [SerializeField] private LayerMask raycastLayerMask = ~0;

        [Header("Visual Feedback (Debug / Verification)")]
        [SerializeField] private bool drawSceneGizmos = true;
        [SerializeField] private bool showRuntimeWireframe = false;
        [SerializeField] private Color trackedGizmoColor = new Color(0.25f, 0.90f, 1.0f, 0.9f);
        [SerializeField] private Color lockedGizmoColor = new Color(0.25f, 1.0f, 0.45f, 0.95f);
        [SerializeField] private Color untrackedGizmoColor = new Color(1.0f, 0.35f, 0.30f, 0.8f);

        private BoxCollider _boxCollider;
        private LineRenderer _wireframeRenderer;
        private Material _wireframeMaterial;
        private OpponentTrackingFrame _currentFrame;
        private bool _isTargetLocked;
        private bool _wasTargetable;

        public BoxCollider HitboxCollider => _boxCollider;
        public OpponentTrackingSourceBehaviour ActiveTrackingSource => trackingSource;
        public OpponentTrackingFrame CurrentFrame => _currentFrame;
        public bool IsTargetLocked => _isTargetLocked;

        public bool IsTargetable =>
            gameObject.activeInHierarchy &&
            _boxCollider != null &&
            _boxCollider.enabled &&
            _currentFrame.IsTracked &&
            _currentFrame.Confidence >= minimumTrackingConfidence;

        public event Action<OpponentHitbox, bool> OnTargetableChanged;
        public event Action<OpponentHitbox, bool> OnLockStateChanged;
        public event Action<OpponentHitbox, OpponentHitReport> OnHitDetected;

        private void Awake()
        {
            EnsureCollider();
            ResolveDefaultSource();
            BindSource(trackingSource);
            ConfigureWireframeRenderer();
        }

        private void OnEnable()
        {
            EnsureCollider();
            BindSource(trackingSource);
        }

        private void OnDisable()
        {
            UnbindSource(trackingSource);
        }

        private void OnDestroy()
        {
            if (_wireframeMaterial != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_wireframeMaterial);
                }
                else
                {
                    DestroyImmediate(_wireframeMaterial);
                }
                _wireframeMaterial = null;
            }
        }

        private void OnValidate()
        {
            EnsureCollider();
            if (trackingSource != null)
            {
                ApplyTrackingFrame(trackingSource.CurrentFrame);
            }
            ConfigureWireframeRenderer();
        }

        /// <summary>
        /// Swaps the active tracking source at runtime (for example, switching from
        /// SpriteOpponentStandInSource to RealTimePersonDetectionBridge).
        /// </summary>
        public void SetTrackingSource(OpponentTrackingSourceBehaviour newSource)
        {
            if (trackingSource == newSource)
            {
                return;
            }

            UnbindSource(trackingSource);
            trackingSource = newSource;
            BindSource(trackingSource);
        }

        /// <summary>
        /// Updates lock state for targeting UI/reticles and notifies listeners.
        /// </summary>
        public void SetTargetLocked(bool locked)
        {
            if (_isTargetLocked == locked)
            {
                return;
            }

            _isTargetLocked = locked;
            UpdateWireframeVisuals();
            OnLockStateChanged?.Invoke(this, locked);
        }

        /// <summary>
        /// Performs a physics raycast from screen coordinates against this opponent hitbox.
        /// </summary>
        public bool TryScreenRaycast(
            Vector2 screenPoint,
            Camera cam,
            float maxDistanceMeters,
            out OpponentHitReport report)
        {
            report = default;
            if (!IsTargetable || cam == null)
            {
                return false;
            }

            Ray ray = cam.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistanceMeters, raycastLayerMask, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            if (hit.collider != _boxCollider)
            {
                return false;
            }

            OpponentHitZone zone = EvaluateHitZone(hit.point);
            report = new OpponentHitReport(
                hit.point,
                hit.normal,
                zone,
                _currentFrame.Confidence,
                trackingSource != null ? trackingSource.SourceId : "MANUAL");
            return true;
        }

        /// <summary>
        /// Checks whether a world-space point (such as a spell projectile position) lies inside the hitbox.
        /// </summary>
        public bool ContainsWorldPoint(Vector3 worldPoint)
        {
            if (!IsTargetable || _boxCollider == null)
            {
                return false;
            }

            Vector3 local = transform.InverseTransformPoint(worldPoint) - _boxCollider.center;
            Vector3 half = _boxCollider.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>
        /// Records a confirmed hit against this opponent hitbox and fires OnHitDetected.
        /// </summary>
        public OpponentHitReport NotifyHit(Vector3 worldHitPoint, Vector3 worldHitNormal, string sourceTag = null)
        {
            OpponentHitZone zone = EvaluateHitZone(worldHitPoint);
            var report = new OpponentHitReport(
                worldHitPoint,
                worldHitNormal,
                zone,
                _currentFrame.Confidence,
                sourceTag ?? (trackingSource != null ? trackingSource.SourceId : "DIRECT"));

            OnHitDetected?.Invoke(this, report);
            return report;
        }

        /// <summary>
        /// Maps a world-space hit position into a normalized vertical body zone.
        /// </summary>
        public OpponentHitZone EvaluateHitZone(Vector3 worldPoint)
        {
            if (_boxCollider == null || _boxCollider.size.y <= 0.001f)
            {
                return OpponentHitZone.Torso;
            }

            Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
            float bottomY = _boxCollider.center.y - (_boxCollider.size.y * 0.5f);
            float normalizedY = Mathf.Clamp01((localPoint.y - bottomY) / _boxCollider.size.y);

            if (normalizedY >= 0.78f)
            {
                return OpponentHitZone.Head;
            }

            if (normalizedY >= 0.35f)
            {
                return OpponentHitZone.Torso;
            }

            return OpponentHitZone.LowerBody;
        }

        /// <summary>
        /// Returns an axis-aligned world-space bounding box enclosing the rotated BoxCollider.
        /// </summary>
        public Bounds GetWorldBounds()
        {
            EnsureCollider();
            return _boxCollider != null ? _boxCollider.bounds : new Bounds(transform.position, Vector3.one);
        }

        /// <summary>
        /// Projects the 3D hitbox corners into screen space for HUD reticle or nameplate framing.
        /// </summary>
        public bool TryGetScreenRect(Camera cam, out Rect screenRect)
        {
            screenRect = default;
            if (cam == null || _boxCollider == null)
            {
                return false;
            }

            Vector3 c = _boxCollider.center;
            Vector3 h = _boxCollider.size * 0.5f;

            LocalCornerBuffer[0] = c + new Vector3(-h.x, -h.y, -h.z);
            LocalCornerBuffer[1] = c + new Vector3(h.x, -h.y, -h.z);
            LocalCornerBuffer[2] = c + new Vector3(-h.x, h.y, -h.z);
            LocalCornerBuffer[3] = c + new Vector3(h.x, h.y, -h.z);
            LocalCornerBuffer[4] = c + new Vector3(-h.x, -h.y, h.z);
            LocalCornerBuffer[5] = c + new Vector3(h.x, -h.y, h.z);
            LocalCornerBuffer[6] = c + new Vector3(-h.x, h.y, h.z);
            LocalCornerBuffer[7] = c + new Vector3(h.x, h.y, h.z);

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            bool anyInFront = false;

            for (int i = 0; i < 8; i++)
            {
                Vector3 worldCorner = transform.TransformPoint(LocalCornerBuffer[i]);
                Vector3 screen = cam.WorldToScreenPoint(worldCorner);
                if (screen.z <= 0f)
                {
                    continue;
                }

                anyInFront = true;
                if (screen.x < minX) minX = screen.x;
                if (screen.y < minY) minY = screen.y;
                if (screen.x > maxX) maxX = screen.x;
                if (screen.y > maxY) maxY = screen.y;
            }

            if (!anyInFront)
            {
                return false;
            }

            screenRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        private void EnsureCollider()
        {
            if (_boxCollider == null)
            {
                _boxCollider = GetComponent<BoxCollider>();
            }

            if (_boxCollider != null)
            {
                _boxCollider.isTrigger = useTriggerCollider;
            }
        }

        private void ResolveDefaultSource()
        {
            if (temporarySpriteSource == null)
            {
                temporarySpriteSource = GetComponent<SpriteOpponentStandInSource>();
            }

            if (trackingSource == null)
            {
                trackingSource = temporarySpriteSource != null
                    ? (OpponentTrackingSourceBehaviour)temporarySpriteSource
                    : GetComponent<OpponentTrackingSourceBehaviour>();
            }
        }

        private void BindSource(OpponentTrackingSourceBehaviour source)
        {
            if (source == null)
            {
                return;
            }

            source.OnTrackingFrameUpdated -= HandleTrackingFrameUpdated;
            source.OnTrackingFrameUpdated += HandleTrackingFrameUpdated;
            source.SetSourceActive(true);

            // Auto-hide temporary sprite stand-in when a real-time person detector is active.
            if (temporarySpriteSource != null && temporarySpriteSource != source)
            {
                temporarySpriteSource.SetSourceActive(!source.IsRealTimePersonDetector);
            }

            ApplyTrackingFrame(source.CurrentFrame);
        }

        private void UnbindSource(OpponentTrackingSourceBehaviour source)
        {
            if (source != null)
            {
                source.OnTrackingFrameUpdated -= HandleTrackingFrameUpdated;
            }
        }

        private void HandleTrackingFrameUpdated(OpponentTrackingFrame frame)
        {
            ApplyTrackingFrame(frame);
        }

        private void ApplyTrackingFrame(OpponentTrackingFrame frame)
        {
            _currentFrame = frame;

            if (syncTransformFromSource && frame.IsTracked)
            {
                transform.SetPositionAndRotation(frame.WorldPosition, frame.WorldRotation);
            }

            if (_boxCollider != null)
            {
                _boxCollider.center = frame.LocalCenterOffset;
                _boxCollider.size = frame.HitboxSize.sqrMagnitude > 0.0001f
                    ? frame.HitboxSize
                    : new Vector3(0.75f, 1.75f, 0.45f);
                _boxCollider.enabled = frame.IsTracked && frame.Confidence >= minimumTrackingConfidence;
            }

            UpdateWireframeVisuals();

            bool targetableNow = IsTargetable;
            if (targetableNow != _wasTargetable)
            {
                _wasTargetable = targetableNow;
                OnTargetableChanged?.Invoke(this, targetableNow);
            }
        }

        private void ConfigureWireframeRenderer()
        {
            bool enableLineRenderer = showRuntimeWireframe && Application.isPlaying;
            if (!enableLineRenderer)
            {
                if (_wireframeRenderer != null)
                {
                    _wireframeRenderer.enabled = false;
                }
                return;
            }

            if (_wireframeRenderer == null)
            {
                _wireframeRenderer = GetComponent<LineRenderer>();
                if (_wireframeRenderer == null)
                {
                    _wireframeRenderer = gameObject.AddComponent<LineRenderer>();
                }
            }

            _wireframeRenderer.useWorldSpace = false;
            _wireframeRenderer.loop = false;
            _wireframeRenderer.startWidth = 0.012f;
            _wireframeRenderer.endWidth = 0.012f;
            _wireframeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _wireframeRenderer.receiveShadows = false;
            _wireframeRenderer.enabled = true;

            if (_wireframeMaterial == null && Application.isPlaying)
            {
                Shader spriteShader = Shader.Find("Sprites/Default");
                if (spriteShader != null)
                {
                    _wireframeMaterial = new Material(spriteShader);
                    _wireframeRenderer.sharedMaterial = _wireframeMaterial;
                }
            }

            UpdateWireframeVisuals();
        }

        private void UpdateWireframeVisuals()
        {
            if (_wireframeRenderer == null || !_wireframeRenderer.enabled || _boxCollider == null)
            {
                return;
            }

            Color activeColor = IsTargetable
                ? (_isTargetLocked ? lockedGizmoColor : trackedGizmoColor)
                : untrackedGizmoColor;

            _wireframeRenderer.startColor = activeColor;
            _wireframeRenderer.endColor = activeColor;

            Vector3 c = _boxCollider.center;
            Vector3 h = _boxCollider.size * 0.5f;

            Vector3 p0 = c + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p1 = c + new Vector3(h.x, -h.y, -h.z);
            Vector3 p2 = c + new Vector3(h.x, -h.y, h.z);
            Vector3 p3 = c + new Vector3(-h.x, -h.y, h.z);

            Vector3 p4 = c + new Vector3(-h.x, h.y, -h.z);
            Vector3 p5 = c + new Vector3(h.x, h.y, -h.z);
            Vector3 p6 = c + new Vector3(h.x, h.y, h.z);
            Vector3 p7 = c + new Vector3(-h.x, h.y, h.z);

            // Continuous 16-point box trace using a pre-allocated buffer (zero per-frame GC allocation).
            _wireframePointBuffer[0] = p0;
            _wireframePointBuffer[1] = p1;
            _wireframePointBuffer[2] = p2;
            _wireframePointBuffer[3] = p3;
            _wireframePointBuffer[4] = p0;
            _wireframePointBuffer[5] = p4;
            _wireframePointBuffer[6] = p5;
            _wireframePointBuffer[7] = p1;
            _wireframePointBuffer[8] = p5;
            _wireframePointBuffer[9] = p6;
            _wireframePointBuffer[10] = p2;
            _wireframePointBuffer[11] = p6;
            _wireframePointBuffer[12] = p7;
            _wireframePointBuffer[13] = p3;
            _wireframePointBuffer[14] = p7;
            _wireframePointBuffer[15] = p4;

            _wireframeRenderer.positionCount = _wireframePointBuffer.Length;
            _wireframeRenderer.SetPositions(_wireframePointBuffer);
        }

        private void OnDrawGizmos()
        {
            if (!drawSceneGizmos)
            {
                return;
            }

            EnsureCollider();
            if (_boxCollider == null)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = IsTargetable
                ? (_isTargetLocked ? lockedGizmoColor : trackedGizmoColor)
                : untrackedGizmoColor;

            Gizmos.DrawWireCube(_boxCollider.center, _boxCollider.size);
            Gizmos.matrix = previousMatrix;
        }
    }
}

using UnityEngine;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Future integration bridge for real-time person detection (ARKit Human Body Tracking,
    /// Unity AI Inference / Sentis person bounding boxes, or ARCore depth-projected detections).
    /// Feeds smoothed world-space bounds into OpponentHitbox without changing hitbox consumers.
    /// </summary>
    public sealed class RealTimePersonDetectionBridge : OpponentTrackingSourceBehaviour
    {
        [Header("Smoothing & Loss Handling")]
        [Min(0.01f)] [SerializeField] private float positionSmoothSpeed = 14f;
        [Min(0.01f)] [SerializeField] private float sizeSmoothSpeed = 10f;
        [Min(0f)] [SerializeField] private float occlusionGraceSeconds = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float minimumValidConfidence = 0.45f;

        private bool _hasDetection;
        private float _lastDetectionTime = float.NegativeInfinity;
        private Vector3 _smoothedWorldPos;
        private Quaternion _smoothedRotation = Quaternion.identity;
        private Vector3 _smoothedSize = new Vector3(0.70f, 1.75f, 0.45f);
        private Vector3 _targetWorldPos;
        private Quaternion _targetRotation = Quaternion.identity;
        private Vector3 _targetSize = new Vector3(0.70f, 1.75f, 0.45f);
        private float _lastConfidence;
        private bool _hasViewportRect;
        private Rect _lastViewportRect;

        public override string SourceId => "REALTIME_PERSON_DETECTOR";
        public override bool IsRealTimePersonDetector => true;

        private void Update()
        {
            if (!_hasDetection)
            {
                return;
            }

            bool withinGrace = (Time.unscaledTime - _lastDetectionTime) <= occlusionGraceSeconds;
            if (!withinGrace || _lastConfidence < minimumValidConfidence)
            {
                _hasDetection = false;
                PublishFrame(OpponentTrackingFrame.Untracked(_smoothedWorldPos, _smoothedRotation));
                return;
            }

            float posLerp = 1f - Mathf.Exp(-positionSmoothSpeed * Time.unscaledDeltaTime);
            float sizeLerp = 1f - Mathf.Exp(-sizeSmoothSpeed * Time.unscaledDeltaTime);

            _smoothedWorldPos = Vector3.Lerp(_smoothedWorldPos, _targetWorldPos, posLerp);
            _smoothedRotation = Quaternion.Slerp(_smoothedRotation, _targetRotation, posLerp);
            _smoothedSize = Vector3.Lerp(_smoothedSize, _targetSize, sizeLerp);

            PublishTrackedFrame();
        }

        /// <summary>
        /// Ingests a 3D world-space person bounding volume (e.g., from ARKit body tracking or AR raycast+depth).
        /// worldFeetPosition is the ground-plane anchor at the person's base.
        /// </summary>
        public void PushWorldPersonDetection(
            Vector3 worldFeetPosition,
            Vector3 boundsSize,
            float confidence,
            Quaternion? facingRotation = null)
        {
            ApplyDetectionSample(worldFeetPosition, boundsSize, confidence, facingRotation, false, default);
        }

        /// <summary>
        /// Ingests a 2D normalized camera bounding box ([0..1] viewport rect) from a vision model
        /// and projects it into a 3D world-space person hitbox at the estimated distance.
        /// </summary>
        public void PushViewportBoundingBox(
            Rect normalizedViewportBox,
            float estimatedDistanceMeters,
            Camera arCamera,
            float confidence,
            float defaultDepthMeters = 0.45f)
        {
            if (arCamera == null || estimatedDistanceMeters <= 0.1f)
            {
                return;
            }

            Vector2 centerViewport = normalizedViewportBox.center;
            Vector3 worldCenter = arCamera.ViewportToWorldPoint(
                new Vector3(centerViewport.x, centerViewport.y, estimatedDistanceMeters));

            Vector3 leftEdge = arCamera.ViewportToWorldPoint(
                new Vector3(normalizedViewportBox.xMin, centerViewport.y, estimatedDistanceMeters));
            Vector3 rightEdge = arCamera.ViewportToWorldPoint(
                new Vector3(normalizedViewportBox.xMax, centerViewport.y, estimatedDistanceMeters));
            Vector3 bottomEdge = arCamera.ViewportToWorldPoint(
                new Vector3(centerViewport.x, normalizedViewportBox.yMin, estimatedDistanceMeters));
            Vector3 topEdge = arCamera.ViewportToWorldPoint(
                new Vector3(centerViewport.x, normalizedViewportBox.yMax, estimatedDistanceMeters));

            float worldWidth = Vector3.Distance(leftEdge, rightEdge);
            float worldHeight = Vector3.Distance(bottomEdge, topEdge);

            Vector3 feetAnchor = worldCenter - new Vector3(0f, worldHeight * 0.5f, 0f);
            Vector3 toCamera = arCamera.transform.position - feetAnchor;
            toCamera.y = 0f;
            Quaternion facing = toCamera.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(toCamera.normalized, Vector3.up)
                : Quaternion.identity;

            ApplyDetectionSample(
                feetAnchor,
                new Vector3(worldWidth, worldHeight, defaultDepthMeters),
                confidence,
                facing,
                true,
                normalizedViewportBox);
        }

        private void ApplyDetectionSample(
            Vector3 worldFeetPosition,
            Vector3 boundsSize,
            float confidence,
            Quaternion? facingRotation,
            bool hasViewportRect,
            Rect viewportRect)
        {
            _targetWorldPos = worldFeetPosition;
            _targetSize = new Vector3(
                Mathf.Max(0.15f, boundsSize.x),
                Mathf.Max(0.30f, boundsSize.y),
                Mathf.Max(0.15f, boundsSize.z));
            _targetRotation = facingRotation ?? _targetRotation;
            _lastConfidence = Mathf.Clamp01(confidence);
            _lastDetectionTime = Time.unscaledTime;
            _hasViewportRect = hasViewportRect;
            _lastViewportRect = viewportRect;

            if (!_hasDetection)
            {
                _smoothedWorldPos = _targetWorldPos;
                _smoothedRotation = _targetRotation;
                _smoothedSize = _targetSize;
                _hasDetection = true;
                PublishTrackedFrame();
            }
        }

        private void PublishTrackedFrame()
        {
            PublishFrame(new OpponentTrackingFrame(
                isTracked: true,
                confidence: _lastConfidence,
                worldPosition: _smoothedWorldPos,
                worldRotation: _smoothedRotation,
                localCenterOffset: new Vector3(0f, _smoothedSize.y * 0.5f, 0f),
                hitboxSize: _smoothedSize,
                hasNormalizedViewportRect: _hasViewportRect,
                normalizedViewportRect: _lastViewportRect));
        }

        /// <summary>
        /// Immediately clears active person tracking when the detector stops seeing an opponent.
        /// </summary>
        public void MarkDetectionLost()
        {
            _hasDetection = false;
            _lastConfidence = 0f;
            PublishFrame(OpponentTrackingFrame.Untracked(_smoothedWorldPos, _smoothedRotation));
        }
    }
}

using UnityEngine;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Normalized body region struck inside an opponent hitbox.
    /// Shared across temporary sprite stand-ins and real-time person detection.
    /// </summary>
    public enum OpponentHitZone
    {
        LowerBody = 0,
        Torso = 1,
        Head = 2
    }

    /// <summary>
    /// Normalized tracking snapshot produced by any opponent tracking source
    /// (temporary sprite stand-in today, real-time person detector later).
    /// </summary>
    public readonly struct OpponentTrackingFrame
    {
        public readonly bool IsTracked;
        public readonly float Confidence;
        public readonly Vector3 WorldPosition;
        public readonly Quaternion WorldRotation;
        public readonly Vector3 LocalCenterOffset;
        public readonly Vector3 HitboxSize;
        public readonly bool HasNormalizedViewportRect;
        public readonly Rect NormalizedViewportRect;

        public OpponentTrackingFrame(
            bool isTracked,
            float confidence,
            Vector3 worldPosition,
            Quaternion worldRotation,
            Vector3 localCenterOffset,
            Vector3 hitboxSize,
            bool hasNormalizedViewportRect = false,
            Rect normalizedViewportRect = default)
        {
            IsTracked = isTracked;
            Confidence = Mathf.Clamp01(confidence);
            WorldPosition = worldPosition;
            WorldRotation = worldRotation;
            LocalCenterOffset = localCenterOffset;
            HitboxSize = new Vector3(
                Mathf.Max(0.05f, hitboxSize.x),
                Mathf.Max(0.05f, hitboxSize.y),
                Mathf.Max(0.05f, hitboxSize.z));
            HasNormalizedViewportRect = hasNormalizedViewportRect;
            NormalizedViewportRect = normalizedViewportRect;
        }

        public static OpponentTrackingFrame Untracked(Vector3 lastKnownPosition, Quaternion lastKnownRotation)
        {
            return new OpponentTrackingFrame(
                false,
                0f,
                lastKnownPosition,
                lastKnownRotation,
                new Vector3(0f, 0.875f, 0f),
                new Vector3(0.70f, 1.75f, 0.45f));
        }
    }

    /// <summary>
    /// Immutable report emitted when a raycast, tap, or projectile strikes an opponent hitbox.
    /// </summary>
    public readonly struct OpponentHitReport
    {
        public readonly Vector3 WorldHitPoint;
        public readonly Vector3 WorldHitNormal;
        public readonly OpponentHitZone HitZone;
        public readonly float TrackingConfidence;
        public readonly string SourceTag;

        public OpponentHitReport(
            Vector3 worldHitPoint,
            Vector3 worldHitNormal,
            OpponentHitZone hitZone,
            float trackingConfidence,
            string sourceTag)
        {
            WorldHitPoint = worldHitPoint;
            WorldHitNormal = worldHitNormal;
            HitZone = hitZone;
            TrackingConfidence = Mathf.Clamp01(trackingConfidence);
            SourceTag = sourceTag ?? string.Empty;
        }
    }
}

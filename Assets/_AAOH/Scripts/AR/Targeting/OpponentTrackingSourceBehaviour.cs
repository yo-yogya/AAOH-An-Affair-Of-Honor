using System;
using UnityEngine;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Serialized MonoBehaviour base class for opponent tracking sources so either a
    /// temporary sprite stand-in or a real-time person detector can be wired in the Inspector.
    /// </summary>
    public abstract class OpponentTrackingSourceBehaviour : MonoBehaviour, IOpponentTrackingSource
    {
        public abstract string SourceId { get; }
        public abstract bool IsRealTimePersonDetector { get; }
        public OpponentTrackingFrame CurrentFrame { get; protected set; }

        public event Action<OpponentTrackingFrame> OnTrackingFrameUpdated;

        /// <summary>
        /// Called by OpponentHitbox when switching active visibility/control between sources.
        /// </summary>
        public virtual void SetSourceActive(bool active)
        {
            enabled = active;
        }

        protected void PublishFrame(OpponentTrackingFrame frame)
        {
            CurrentFrame = frame;
            OnTrackingFrameUpdated?.Invoke(frame);
        }
    }
}

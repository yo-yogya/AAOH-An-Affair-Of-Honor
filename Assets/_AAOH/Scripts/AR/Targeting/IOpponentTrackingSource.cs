using System;

namespace AAOH.AR.Targeting
{
    /// <summary>
    /// Abstraction over how opponent spatial pose and bounding volume are supplied.
    /// Implementations can drive OpponentHitbox from a temporary sprite stand-in
    /// or from a real-time person detection pipeline (ARKit, Sentis, ML Kit, etc.).
    /// </summary>
    public interface IOpponentTrackingSource
    {
        string SourceId { get; }
        bool IsRealTimePersonDetector { get; }
        OpponentTrackingFrame CurrentFrame { get; }

        event Action<OpponentTrackingFrame> OnTrackingFrameUpdated;
    }
}

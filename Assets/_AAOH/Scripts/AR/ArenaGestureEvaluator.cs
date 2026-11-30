using UnityEngine;

namespace AAOH.AR
{
    /// <summary>
    /// Pure stateless math utility for two-finger pinch scaling and two-finger twist rotation.
    /// Decoupled from Input System and AR Foundation for deterministic unit testing.
    /// </summary>
    public static class ArenaGestureEvaluator
    {
        /// <summary>
        /// Computes pinch scale multiplier and twist yaw angle delta (in degrees) from two touch samples.
        /// Returns false if finger separation is too narrow to evaluate reliably.
        /// </summary>
        public static bool EvaluateTwoFingerGesture(
            Vector2 finger0PreviousPos,
            Vector2 finger0CurrentPos,
            Vector2 finger1PreviousPos,
            Vector2 finger1CurrentPos,
            out float scaleFactor,
            out float deltaYawDegrees,
            float minSeparationPx = 12f)
        {
            Vector2 prevDelta = finger1PreviousPos - finger0PreviousPos;
            Vector2 currDelta = finger1CurrentPos - finger0CurrentPos;

            float prevDist = prevDelta.magnitude;
            float currDist = currDelta.magnitude;

            if (prevDist < minSeparationPx || currDist < minSeparationPx)
            {
                scaleFactor = 1f;
                deltaYawDegrees = 0f;
                return false;
            }

            scaleFactor = currDist / prevDist;
            deltaYawDegrees = Vector2.SignedAngle(prevDelta, currDelta);
            return true;
        }

        /// <summary>
        /// Applies clamped uniform scale to a target transform.
        /// </summary>
        public static float ApplyClampedUniformScale(
            Transform target,
            float scaleFactor,
            float minScale,
            float maxScale)
        {
            if (target == null)
            {
                return 1f;
            }

            float current = target.localScale.x;
            float clamped = Mathf.Clamp(current * scaleFactor, minScale, maxScale);
            target.localScale = new Vector3(clamped, clamped, clamped);
            return clamped;
        }
    }
}

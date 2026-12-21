using Game.Core.Evil;
using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Draws overlapping bubbles in the order taps hit them: the higher a bubble's escape cost (life, then points, then
    /// nothing), the closer to the camera it sits. It moves along its line of sight and is scaled to match, so it looks
    /// the same size at the same place on screen and taps on the gameplay plane still line up.
    /// </summary>
    public static class BubbleDepth
    {
        /// <summary>World units toward the camera per rank: more than the largest regular bubble's radius.</summary>
        public const float StepPerRank = 1.5f;

        /// <summary>
        /// Places <paramref name="view"/> for a bubble at <paramref name="planePosition"/> (local to its parent, z = 0)
        /// with <paramref name="scale"/>, pulled toward <paramref name="cameraLocal"/> (the camera in the same space).
        /// </summary>
        public static void Place(Transform view, Vector3 planePosition, Vector3 scale, EscapePenalty rank, Vector3 cameraLocal)
        {
            float distance = planePosition.z - cameraLocal.z;
            float offset = (int)rank * StepPerRank;
            if (offset <= 0f || distance <= offset * 2f)
            {
                view.localPosition = planePosition;
                view.localScale = scale;
                return;
            }

            float k = (distance - offset) / distance;
            view.localPosition = cameraLocal + (planePosition - cameraLocal) * k;
            view.localScale = scale * k;
        }
    }
}

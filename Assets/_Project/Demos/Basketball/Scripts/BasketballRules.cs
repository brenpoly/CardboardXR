using UnityEngine;

namespace CardboardXR.Demos.Basketball
{
    public static class BasketballRules
    {
        public const float BallRadius = 0.12f;
        public const float BallMass = 0.62f;
        public const float RimRadius = 0.23f;
        public const float RimHeight = 2.45f;
        public const float MaxThrowSpeed = 8.5f;
        public const float LostDepth = -2.25f;

        // A basket is the ball centre crossing the rim plane from above to below while moving down,
        // within the clear opening. Sampling the segment makes the result independent of FixedUpdate
        // frequency and prevents a fast shot from tunnelling through a thin trigger plane.
        public static bool TryScore(Vector3 previous, Vector3 current, Vector3 velocity,
            Vector3 rimCenter, float scoringRadius, out Vector3 crossing)
        {
            crossing = default;
            if (velocity.y >= 0f || previous.y < rimCenter.y || current.y >= rimCenter.y)
                return false;
            var drop = previous.y - current.y;
            if (drop <= Mathf.Epsilon)
                return false;
            var t = (previous.y - rimCenter.y) / drop;
            if (t < 0f || t > 1f)
                return false;
            crossing = Vector3.Lerp(previous, current, t);
            var offset = new Vector2(crossing.x - rimCenter.x, crossing.z - rimCenter.z);
            return offset.sqrMagnitude <= scoringRadius * scoringRadius;
        }

        public static Vector3 ClampThrow(Vector3 velocity) =>
            velocity.sqrMagnitude <= MaxThrowSpeed * MaxThrowSpeed
                ? velocity
                : velocity.normalized * MaxThrowSpeed;
    }
}

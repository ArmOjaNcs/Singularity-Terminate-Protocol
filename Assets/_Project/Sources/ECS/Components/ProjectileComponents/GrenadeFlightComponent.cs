using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileComponents
{
    public struct GrenadeFlightComponent : IComponent
    {
        public Vector3 StartPosition;
        public Vector3 LandingPosition;
        public Vector3 LateralDirection;
        public float ArcOffset;
        public float Duration;
        public float Elapsed;
        public float ExplosionDuration;
        public float ClusterProjectileScale;
        public float LaunchOffset;
        public float ForwardDistance;
        public float? FixedArcLength;
        public bool IsAwaitingLaunch;

        internal static float CalculateArcLength(float forwardDistance, float arcOffset)
        {
            const int samples = 24;
            Vector2 previous = Vector2.zero;
            float length = 0f;
            for (int i = 1; i <= samples; i++)
            {
                float progress = (float)i / samples;
                Vector2 point = new Vector2(
                    forwardDistance * progress,
                    4f * progress * (1f - progress) * arcOffset);
                length += Vector2.Distance(previous, point);
                previous = point;
            }

            return length;
        }
    }
}

using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileComponents
{
    public struct ArcTrajectoryComponent : IComponent
    {
        public Vector3 Direction;
        public ArcTrajectoryAnchor Anchor;
        public Entity AnchorTarget;
        public Vector3 AnchorPosition;
        public Vector3 ColliderOffset;
        public Vector2 BaseColliderCenter;
        public float DistanceFromSource;
        public float Radius;
        public float StartAngle;
        public float EndAngle;
        public float Duration;
        public float CurrentTime;
        public int SwingCount;
        public float StartRotationAngle;
        public float EndRotationAngle;

        public float Progress => Duration > 0f ? Mathf.Clamp01(CurrentTime / Duration) : 0f;

        public float SwingProgress
        {
            get
            {
                float progress = Progress;
                return SwingCount > 1 && progress < 1f
                    ? Mathf.Repeat(progress * SwingCount, 1f)
                    : progress;
            }
        }
    }
}

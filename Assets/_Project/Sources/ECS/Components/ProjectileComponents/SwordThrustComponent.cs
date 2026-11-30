using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileComponents
{
    public struct SwordThrustComponent : IComponent
    {
        public Entity Owner;
        public Vector3 StartPosition;
        public Vector3 EndPosition;
        public Vector3 Forward;
        public float ThrustDistance;
        public float ZigZagWidth;
        public bool FollowOwner;
        public float Duration;
        public float SegmentInterval;
        public float CurrentTime;
        public int SegmentIndex;
        public int SegmentCount;

        public float Progress => Duration <= 0f ? 1f : Mathf.Clamp01(CurrentTime / Duration);
        public bool HasNextSegment => SegmentIndex + 1 < SegmentCount;
        public bool CanAdvanceSegment => HasNextSegment && CurrentTime >= SegmentInterval;
        public bool HasReachedSegmentEnd => CurrentTime >= Duration;
        public bool IsComplete => HasReachedSegmentEnd && !HasNextSegment;

        public Vector3 GetSegmentOffset(int index)
        {
            Vector3 lateral = new Vector3(-Forward.y, Forward.x, 0f);
            float lateralStep = index == 0
                ? -ZigZagWidth
                : (index % 2 == 1 ? 2f * ZigZagWidth : -2f * ZigZagWidth);
            return Forward * ThrustDistance + lateral * lateralStep;
        }

        public void AdvanceSegment()
        {
            CurrentTime -= SegmentInterval;
            SegmentIndex++;
            StartPosition = EndPosition;
            EndPosition += GetSegmentOffset(SegmentIndex);
        }
    }
}

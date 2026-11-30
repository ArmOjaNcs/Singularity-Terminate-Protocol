using System.Collections.Generic;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.AttackComponents
{
    public struct AttackSequenceComponent : IComponent
    {
        public int Id;
        public bool IsActive;
        public Entity LockedTarget;
        public Entity AttackTarget;
        public Vector3 FallbackDirection;
        public bool HasFallbackDirection;
        public bool OrbitClockwise;
        public bool HasOrbitDirection;
        public bool OrbitDirectionAssigned;
        public int SwordUsedSectorMask;
        public List<Entity> VisitedTargets;
        public int ReleasesCreated;
        public int OutstandingProjectiles;
        public int RicochetsCount;
        public bool RicochetPending;
        public Entity PendingTarget;
        public List<Entity> PendingRicochetTargets;

        // Earlier series can still ricochet after a new attack starts.
        internal List<SwordAttackSeries> SwordSeries;

        internal SwordAttackSeries FindSwordSeries(int id)
        {
            if (SwordSeries != null)
            {
                for (int i = SwordSeries.Count - 1; i >= 0; i--)
                {
                    if (SwordSeries[i].Id == id)
                        return SwordSeries[i];
                }
            }

            return null;
        }
    }

    internal struct SwordAttackCycleState
    {
        public Entity Projectile;
        public bool HasPendingRicochet;
    }

    internal sealed class SwordAttackSeries
    {
        public readonly int Id;
        public readonly List<SwordAttackCycleState> Cycles = new();
        public bool MainReleasesFinished;
        public int RicochetsCount;

        public SwordAttackSeries(int id)
        {
            Id = id;
        }
    }
}

using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileSystems
{
    public sealed class AttackSequenceSystem : ISystem
    {
        private Filter _projectileFilter;
        private Filter _sequenceFilter;

        private Stash<ArcTrajectoryComponent> _arcTrajectoryStash;
        private Stash<SwordThrustComponent> _thrustStash;
        private Stash<RipperTrajectoryComponent> _ripperTrajectoryStash;
        private Stash<ProjectileComponent> _projectileStash;
        private Stash<AttackSequenceComponent> _sequenceStash;
        private Stash<WeaponComponent> _weaponStash;
        private Stash<AttackComponent> _attackStash;
        private Stash<ProjectileCreationComponent> _creationStash;
        private Stash<AttackStatusComponent> _attackStatusStash;
        private Stash<TargetComponent> _targetStash;
        private Stash<DeathComponent> _deathStash;
        private Stash<PositionComponent> _positionStash;
        private ProjectileCleanup _cleanup;

        public World World { get; set; }

        public void OnAwake()
        {
            _projectileFilter = World.Filter
                .With<ProjectileComponent>()
                .Build();
            _sequenceFilter = World.Filter
                .With<WeaponComponent>()
                .With<AttackSequenceComponent>()
                .With<AttackComponent>()
                .With<ProjectileCreationComponent>()
                .With<AttackStatusComponent>()
                .Build();

            _arcTrajectoryStash = World.GetStash<ArcTrajectoryComponent>();
            _thrustStash = World.GetStash<SwordThrustComponent>();
            _ripperTrajectoryStash =
                World.GetStash<RipperTrajectoryComponent>();
            _projectileStash = World.GetStash<ProjectileComponent>();
            _sequenceStash = World.GetStash<AttackSequenceComponent>();
            _weaponStash = World.GetStash<WeaponComponent>();
            _attackStash = World.GetStash<AttackComponent>();
            _creationStash = World.GetStash<ProjectileCreationComponent>();
            _attackStatusStash = World.GetStash<AttackStatusComponent>();
            _targetStash = World.GetStash<TargetComponent>();
            _deathStash = World.GetStash<DeathComponent>();
            _positionStash = World.GetStash<PositionComponent>();
            _cleanup = new ProjectileCleanup(World);
        }

        public void OnUpdate(float deltaTime)
        {
            ReportCompletedProjectiles();

            foreach (Entity weapon in _sequenceFilter)
            {
                ref AttackSequenceComponent sequence =
                    ref _sequenceStash.Get(weapon);
                Entity pendingTarget;

                AttackComponent attack = _attackStash.Get(weapon);
                if (_weaponStash.Get(weapon).Type.UsesSwordAttack() ||
                    !sequence.IsActive ||
                    attack.CompletionPolicy !=
                    AttackCompletionPolicy.AfterTrajectories)
                {
                    continue;
                }

                ref ProjectileCreationComponent creation =
                    ref _creationStash.Get(weapon);
                if (attack.RicochetPolicy != RicochetPolicyType.AttackSeries)
                {
                    if (creation.RemainingCount <= 0 &&
                        sequence.OutstandingProjectiles <= 0)
                    {
                        FinishSequence(weapon);
                    }

                    continue;
                }

                if (creation.RemainingCount > 0 ||
                    sequence.OutstandingProjectiles > 0)
                {
                    continue;
                }

                if (sequence.RicochetPending &&
                    sequence.RicochetsCount <
                    attack.MaxRicochets &&
                    TryGetLivingPendingTarget(
                        ref sequence,
                        out pendingTarget))
                {
                    BeginRicochetSequence(weapon, pendingTarget);
                }
                else
                {
                    FinishSequence(weapon);
                }
            }
        }

        private void ReportCompletedProjectiles()
        {
            foreach (Entity projectileEntity in _projectileFilter)
            {
                ref ProjectileComponent projectile =
                    ref _projectileStash.Get(projectileEntity);
                if (projectile.AttackCompletionReported)
                {
                    if (projectile.WeaponType.UsesSwordAttack() &&
                        !projectile.CleanupRequested && World.IsDisposed(projectile.Weapon))
                    {
                        _cleanup.Request(projectileEntity);
                    }

                    continue;
                }

                bool trajectoryCompleted = false;
                bool cleanupAfterCompletion = false;
                if (_thrustStash.Has(projectileEntity))
                {
                    SwordThrustComponent thrust =
                        _thrustStash.Get(projectileEntity);
                    trajectoryCompleted = thrust.IsComplete;
                    cleanupAfterCompletion = true;
                }
                else if (_ripperTrajectoryStash.Has(projectileEntity))
                {
                    RipperTrajectoryComponent trajectory =
                        _ripperTrajectoryStash.Get(projectileEntity);
                    trajectoryCompleted =
                        trajectory.CurrentTime >= trajectory.Duration;
                    cleanupAfterCompletion = true;
                }
                else if (_arcTrajectoryStash.Has(projectileEntity))
                {
                    ArcTrajectoryComponent trajectory =
                        _arcTrajectoryStash.Get(projectileEntity);
                    trajectoryCompleted =
                        trajectory.CurrentTime >= trajectory.Duration;
                }

                if (!projectile.CleanupRequested && !trajectoryCompleted)
                    continue;

                projectile.AttackCompletionReported = true;
                if (projectile.WeaponType.UsesSwordAttack())
                {
                    bool retained = trajectoryCompleted && !projectile.CleanupRequested &&
                                    HasPendingSwordRicochet(projectileEntity, projectile);
                    if (retained)
                        projectile.CollisionEnabled = false;
                    else if (cleanupAfterCompletion)
                        _cleanup.Request(projectileEntity);
                    continue;
                }
                if (_sequenceStash.Has(projectile.Weapon) &&
                    _attackStash.Has(projectile.Weapon))
                {
                    ref AttackSequenceComponent sequence =
                        ref _sequenceStash.Get(projectile.Weapon);
                    if (sequence.IsActive &&
                        sequence.Id == projectile.SequenceId &&
                        _attackStash.Get(projectile.Weapon).CompletionPolicy ==
                            AttackCompletionPolicy.AfterTrajectories)
                    {
                        sequence.OutstandingProjectiles =
                            System.Math.Max(0, sequence.OutstandingProjectiles - 1);
                    }
                }

                if (cleanupAfterCompletion)
                    _cleanup.Request(projectileEntity);
            }
        }

        private bool HasPendingSwordRicochet(Entity entity, in ProjectileComponent projectile)
        {
            if (!_sequenceStash.Has(projectile.Weapon))
                return false;

            SwordAttackSeries series = _sequenceStash.Get(projectile.Weapon)
                .FindSwordSeries(projectile.SequenceId);
            if (series == null || projectile.CycleIndex >= series.Cycles.Count)
                return false;

            SwordAttackCycleState cycle = series.Cycles[projectile.CycleIndex];
            return entity == cycle.Projectile && cycle.HasPendingRicochet;
        }

        private bool IsLivingTarget(Entity target)
        {
            return target != default &&
                   !World.IsDisposed(target) &&
                   _positionStash.Has(target) &&
                   !_deathStash.Has(target);
        }

        private bool TryGetLivingPendingTarget(
            ref AttackSequenceComponent sequence,
            out Entity target)
        {
            var pendingTargets = sequence.PendingRicochetTargets;
            if (pendingTargets != null)
            {
                for (int i = 0; i < pendingTargets.Count; i++)
                {
                    if (!IsLivingTarget(pendingTargets[i]))
                        continue;

                    target = pendingTargets[i];
                    sequence.PendingTarget = target;
                    return true;
                }
            }

            if (IsLivingTarget(sequence.PendingTarget))
            {
                target = sequence.PendingTarget;
                return true;
            }

            target = default;
            return false;
        }

        private void BeginRicochetSequence(Entity weapon, Entity nextTarget)
        {
            ref AttackSequenceComponent sequence =
                ref _sequenceStash.Get(weapon);
            ref ProjectileCreationComponent creation =
                ref _creationStash.Get(weapon);
            ref AttackStatusComponent attackStatus =
                ref _attackStatusStash.Get(weapon);
            AttackComponent attack = _attackStash.Get(weapon);
            int oldSequenceId = sequence.Id;
            WeaponType weaponType = _weaponStash.Get(weapon).Type;

            CancelProjectiles(weapon, oldSequenceId);

            sequence.Id++;
            sequence.RicochetsCount++;
            sequence.LockedTarget = nextTarget;
            sequence.RicochetPending = false;
            sequence.PendingTarget = default;
            sequence.PendingRicochetTargets?.Clear();
            sequence.ReleasesCreated = 0;
            sequence.OutstandingProjectiles = 0;
            if (sequence.VisitedTargets == null)
                sequence.VisitedTargets = new System.Collections.Generic.List<Entity>();
            if (!sequence.VisitedTargets.Contains(nextTarget))
                sequence.VisitedTargets.Add(nextTarget);

            creation.IsInitialized = true;
            creation.RemainingCount = weaponType.UsesOrbitAttack()
                ? Mathf.Min(attack.EffectiveCycles, 1)
                : attack.EffectiveCycles;
            creation.ElapsedTime = attack.CycleInterval;
            attackStatus.IsAttacking = true;
            attackStatus.CreationFinished = false;

            if (_targetStash.Has(weapon))
                _targetStash.Get(weapon).Target = nextTarget;
        }

        private void FinishSequence(Entity weapon)
        {
            ref AttackSequenceComponent sequence =
                ref _sequenceStash.Get(weapon);

            sequence.IsActive = false;
            sequence.RicochetPending = false;
            sequence.PendingTarget = default;
            if (sequence.PendingRicochetTargets != null)
                sequence.PendingRicochetTargets.Clear();
            _creationStash.Get(weapon) = default;
            _attackStatusStash.Get(weapon).CreationFinished = true;
        }

        private void CancelProjectiles(Entity weapon, int sequenceId)
        {
            foreach (Entity projectileEntity in _projectileFilter)
            {
                ProjectileComponent projectile =
                    _projectileStash.Get(projectileEntity);

                if (projectile.Weapon != weapon ||
                    projectile.SequenceId != sequenceId ||
                    projectile.CleanupRequested)
                {
                    continue;
                }

                _cleanup.Request(projectileEntity);
            }
        }

        public void Dispose() { }
    }
}

using System.Collections.Generic;
using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using Gameplay.View;
using ProjectileConfigs;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileSystems
{
    internal sealed class ProjectileRelease
    {
        private readonly World _world;
        private readonly ProjectileFactory _factory;
        private readonly Stash<WeaponComponent> _weaponStash;
        private readonly Stash<AttackComponent> _attackStash;
        private readonly Stash<AttackSequenceComponent> _sequenceStash;
        private readonly Stash<RipperSequenceComponent> _ripperSequenceStash;
        private readonly Stash<PositionComponent> _positionStash;
        private readonly Stash<ProjectileComponent> _projectileStash;
        private readonly Stash<TargetComponent> _targetStash;
        private readonly Stash<DeathComponent> _deathStash;
        private readonly Stash<TurretComponent> _turretStash;
        private readonly ProjectileCleanup _cleanup;

        public ProjectileRelease(World world, ProjectileFactory factory)
        {
            _world = world;
            _factory = factory;
            _weaponStash = world.GetStash<WeaponComponent>();
            _attackStash = world.GetStash<AttackComponent>();
            _sequenceStash = world.GetStash<AttackSequenceComponent>();
            _ripperSequenceStash = world.GetStash<RipperSequenceComponent>();
            _positionStash = world.GetStash<PositionComponent>();
            _projectileStash = world.GetStash<ProjectileComponent>();
            _targetStash = world.GetStash<TargetComponent>();
            _deathStash = world.GetStash<DeathComponent>();
            _turretStash = world.GetStash<TurretComponent>();
            _cleanup = new ProjectileCleanup(world);
        }

        public bool TryCreate(Entity weapon)
        {
            if (!_weaponStash.Has(weapon) ||
                !_attackStash.Has(weapon) ||
                !_positionStash.Has(weapon))
            {
                return false;
            }

            WeaponType weaponType = _weaponStash.Get(weapon).Type;
            if (!_factory.TryGetDefinition(weaponType, out ProjectileFactory.Definition definition))
            {
                return false;
            }

            ref AttackComponent attack = ref _attackStash.Get(weapon);
            int projectileCount = weaponType.UsesOrbitAttack() ? attack.EffectiveCycles : attack.EffectiveShots;
            if (projectileCount == 0)
                return false;

            ref AttackSequenceComponent sequence =
                ref _sequenceStash.Get(weapon);
            bool usesSwordAttack = weaponType.UsesSwordAttack();

            Entity target;
            if (!usesSwordAttack && attack.RicochetPolicy == RicochetPolicyType.AttackSeries &&
                sequence.LockedTarget != default)
            {
                target = sequence.LockedTarget;
            }
            else if (!attack.Pattern.SelectTargetPerCycle &&
                     sequence.AttackTarget != default)
            {
                target = sequence.AttackTarget;
            }
            else if (!attack.Pattern.SelectTargetPerCycle &&
                     sequence.HasFallbackDirection)
            {
                target = default;
            }
            else
            {
                target = _targetStash.Has(weapon)
                    ? _targetStash.Get(weapon).Target
                    : default;
            }

            TurretView turret = _turretStash.Has(weapon) ? _turretStash.Get(weapon).View : null;
            Vector3 direction;
            if (turret != null)
            {
                direction = turret.AimDirection;
            }
            else if (!TryGetDirection(weapon, target, out direction))
            {
                if (attack.Pattern.RandomDirectionFallback)
                {
                    if (!attack.Pattern.SelectTargetPerCycle &&
                        sequence.HasFallbackDirection)
                    {
                        direction = sequence.FallbackDirection;
                    }
                    else
                    {
                        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                        direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                        if (!attack.Pattern.SelectTargetPerCycle)
                        {
                            sequence.FallbackDirection = direction;
                            sequence.HasFallbackDirection = true;
                        }
                    }
                }
                else
                {
                    bool hasCachedRipperDirection =
                        weaponType.UsesRipperAttack() &&
                        _ripperSequenceStash.Has(weapon) &&
                        _ripperSequenceStash.Get(weapon).IsInitialized &&
                        _ripperSequenceStash.Get(weapon).SequenceId == sequence.Id;

                    if (!hasCachedRipperDirection)
                        return false;

                    direction = _ripperSequenceStash.Get(weapon).AttackDirection;
                }
            }

            if (usesSwordAttack)
            {
                SwordAttackSeries series = sequence.FindSwordSeries(sequence.Id);
                if (series == null || definition.Creator is not SwordProjectileCreator creator)
                    return false;

                int sector = GetSwordSector(ref sequence, direction);
                Entity projectile = _factory.Create(weapon, definition, CardinalSectors.ToDirection(sector),
                    series.Id, series.Cycles.Count);
                creator.CreateCycle(weapon, projectile);
                series.Cycles.Add(new SwordAttackCycleState { Projectile = projectile });
                if (target != default)
                {
                    if (!sequence.VisitedTargets.Contains(target))
                        sequence.VisitedTargets.Add(target);
                    if (!attack.Pattern.SelectTargetPerCycle)
                        sequence.AttackTarget = target;
                }
                return true;
            }

            if (attack.RicochetPolicy == RicochetPolicyType.AttackSeries &&
                sequence.LockedTarget == default)
            {
                sequence.LockedTarget = target;
            }

            Entity[] projectiles = CreateProjectiles(weapon, definition, direction, sequence.Id,
                sequence.ReleasesCreated, projectileCount, turret != null ? turret.ShotOrigin : null);

            definition.Creator?.Create(weapon, projectiles);

            float shotInterval = GetShotInterval(weaponType, attack);
            if (turret != null)
            {
                if (weaponType == WeaponType.ElectricTurret)
                    turret.PlayDischarge(attack.ProjectileLifetime);
                else
                    turret.PlayBurst(shotInterval, projectiles.Length);
            }

            for (int i = 1; i < projectiles.Length; i++)
            {
                float startDelay = shotInterval * i;
                if (startDelay <= 0f || !_projectileStash.Has(projectiles[i]))
                    continue;

                ref ProjectileComponent shot = ref _projectileStash.Get(projectiles[i]);
                shot.CurrentLifetime = -startDelay;
                shot.CollisionEnabled = false;
            }

            if (definition.Config is not ArmageddonProjectileConfig &&
                target != default &&
                !sequence.VisitedTargets.Contains(target))
                sequence.VisitedTargets.Add(target);

            if (target != default &&
                !attack.Pattern.SelectTargetPerCycle &&
                sequence.AttackTarget == default)
            {
                sequence.AttackTarget = target;
            }

            sequence.ReleasesCreated++;
            if (attack.CompletionPolicy ==
                AttackCompletionPolicy.AfterTrajectories)
            {
                sequence.OutstandingProjectiles += projectiles.Length;
            }

            return true;
        }

        public void UpdateSwordRicochets(Entity weapon)
        {
            List<SwordAttackSeries> swordSeries = _sequenceStash.Get(weapon).SwordSeries;
            if (swordSeries == null || swordSeries.Count == 0)
                return;

            WeaponComponent weaponComponent = _weaponStash.Get(weapon);
            if (_deathStash.Has(weaponComponent.Owner) ||
                !_factory.TryGetDefinition(weaponComponent.Type, out ProjectileFactory.Definition definition) ||
                definition.Creator is not SwordProjectileCreator creator)
            {
                CancelSwordRicochets(weapon);
                return;
            }

            ref AttackComponent attack = ref _attackStash.Get(weapon);
            for (int seriesIndex = 0; seriesIndex < swordSeries.Count;)
            {
                SwordAttackSeries series = swordSeries[seriesIndex];
                bool hasMovingProjectiles = false;
                for (int cycleIndex = 0; cycleIndex < series.Cycles.Count; cycleIndex++)
                {
                    SwordAttackCycleState cycle = series.Cycles[cycleIndex];
                    Entity projectile = cycle.Projectile;
                    if (!TryGetSwordProjectile(projectile, out ProjectileComponent data))
                    {
                        series.Cycles[cycleIndex] = default;
                        continue;
                    }

                    if (!data.AttackCompletionReported)
                    {
                        hasMovingProjectiles = true;
                        continue;
                    }

                    if (cycle.HasPendingRicochet &&
                        attack.RicochetPolicy == RicochetPolicyType.AttackSeries &&
                        series.RicochetsCount < attack.MaxRicochets)
                    {
                        creator.Redirect(projectile);
                        cycle.HasPendingRicochet = false;
                        series.Cycles[cycleIndex] = cycle;
                        hasMovingProjectiles = true;
                        series.RicochetsCount++;
                    }
                    else
                    {
                        _cleanup.Request(projectile);
                        series.Cycles[cycleIndex] = default;
                    }
                }

                if (series.MainReleasesFinished && !hasMovingProjectiles)
                    swordSeries.RemoveAt(seriesIndex);
                else
                    seriesIndex++;
            }
        }

        public void CancelSwordRicochets(Entity weapon)
        {
            List<SwordAttackSeries> swordSeries = _sequenceStash.Get(weapon).SwordSeries;
            if (swordSeries == null)
                return;

            foreach (SwordAttackSeries series in swordSeries)
            {
                foreach (SwordAttackCycleState cycle in series.Cycles)
                {
                    if (TryGetSwordProjectile(cycle.Projectile, out ProjectileComponent data) &&
                        data.AttackCompletionReported)
                    {
                        _cleanup.Request(cycle.Projectile);
                    }
                }
            }
            swordSeries.Clear();
        }

        private bool TryGetSwordProjectile(Entity projectile, out ProjectileComponent data)
        {
            data = default;
            if (projectile == default || _world.IsDisposed(projectile) || !_projectileStash.Has(projectile))
                return false;

            data = _projectileStash.Get(projectile);
            return !data.CleanupRequested;
        }

        private Entity[] CreateProjectiles(Entity weapon, in ProjectileFactory.Definition definition,
            Vector3 direction, int sequenceId, int cycleIndex, int count, Vector3? origin = null)
        {
            Entity[] projectiles = new Entity[count];
            for (int i = 0; i < projectiles.Length; i++)
                projectiles[i] = _factory.Create(weapon, definition, direction, sequenceId, cycleIndex, origin);
            return projectiles;
        }

        private static float GetShotInterval(WeaponType type, in AttackComponent attack)
        {
            if (type.UsesRipperAttack())
                return Mathf.Max(attack.ShotInterval, attack.Trajectory.Duration * RipperProjectileCreator.MotionDurationMultiplier);

            return type.UsesOrbitAttack() ? 0f : attack.ShotInterval;
        }

        private bool TryGetDirection(
            Entity weapon,
            Entity target,
            out Vector3 direction)
        {
            direction = Vector3.zero;

            if (weapon == default ||
                _world.IsDisposed(weapon) ||
                !_positionStash.Has(weapon) ||
                !IsLivingTarget(target))
            {
                return false;
            }

            direction =
                _positionStash.Get(target).Position -
                _positionStash.Get(weapon).Position;

            direction.z = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = Vector3.zero;
                return false;
            }

            direction.Normalize();
            return true;
        }

        private bool IsLivingTarget(Entity target)
        {
            return target != default && !_world.IsDisposed(target) &&
                   _positionStash.Has(target) && !_deathStash.Has(target);
        }

        private static int GetSwordSector(
            ref AttackSequenceComponent sequence,
            Vector3 targetDirection)
        {
            int preferredSector = CardinalSectors.FromDirection(targetDirection);
            int sector = CardinalSectors.FindAvailable(preferredSector, sequence.SwordUsedSectorMask);
            if (sector < 0)
            {
                sequence.SwordUsedSectorMask = 0;
                sector = preferredSector;
            }

            sequence.SwordUsedSectorMask |= 1 << sector;
            return sector;
        }
    }
}

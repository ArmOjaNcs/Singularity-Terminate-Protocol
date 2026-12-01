using System.Collections.Generic;
using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.DamageComponents;
using ECS.EnemyComponents;
using ECS.PlayerComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using Gameplay;
using Gameplay.Spatial;
using Scellecs.Morpeh;
using UnityEngine;
using ECS.DamageableComponents;

namespace ECS.ProjectileSystems
{
    public sealed class ProjectileCollisionCheckSystem : ISystem
    {
        public World World { get; set; }

        private readonly SpatialGrid _grid;
        private readonly SecondaryProjectileSpawner _secondaryProjectiles;
        private readonly ProjectileViewport _viewport;
        private readonly List<Entity> _candidates = new List<Entity>();

        private Filter _filter;
        private Filter _enemyFilter;
        private Filter _damageableFilter;
        private Filter _playerFilter;

        private Stash<ProjectileComponent> _projectileStash;
        private Stash<AreaExpansionComponent> _areaExpansionStash;
        private Stash<WeaponComponent> _weaponStash;
        private Stash<StatsComponent> _statsStash;
        private Stash<HitBoxComponent> _hitBoxStash;
        private Stash<PositionComponent> _positionStash;
        private Stash<DamageRequest> _damageRequestStash;
        private ProjectileCleanup _cleanup;
        private Stash<ProjectileHitComponent> _projectileHitStash;
        private Stash<RicochetRequest> _ricochetRequestStash;
        private Stash<ShrapnelFragmentComponent> _shrapnelStash;
        private Stash<VoltAttackComponent> _voltAttackStash;
        private Stash<EmpWaveRequest> _empWaveRequestStash;

        internal ProjectileCollisionCheckSystem(
            SpatialGrid grid, SecondaryProjectileSpawner secondaryProjectiles, ProjectileViewport viewport)
        {
            _grid = grid;
            _secondaryProjectiles = secondaryProjectiles;
            _viewport = viewport;
        }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<ProjectileComponent>()
                .With<PositionComponent>()
                .With<HitBoxComponent>()
                .Build();

            _enemyFilter = World.Filter
                .With<EnemyTag>()
                .Without<DeathComponent>()
                .Build();

            _damageableFilter = World.Filter
                .With<DamageableTag>()
                .Without<DeathComponent>()
                .Build();

            _playerFilter = World.Filter
                .With<PlayerTag>()
                .Without<DeathComponent>()
                .Build();

            _projectileStash = World.GetStash<ProjectileComponent>();
            _areaExpansionStash = World.GetStash<AreaExpansionComponent>();
            _weaponStash = World.GetStash<WeaponComponent>();
            _statsStash = World.GetStash<StatsComponent>();
            _hitBoxStash = World.GetStash<HitBoxComponent>();
            _positionStash = World.GetStash<PositionComponent>();
            _damageRequestStash = World.GetStash<DamageRequest>();
            _cleanup = new ProjectileCleanup(World);
            _projectileHitStash = World.GetStash<ProjectileHitComponent>();
            _ricochetRequestStash = World.GetStash<RicochetRequest>();
            _shrapnelStash = World.GetStash<ShrapnelFragmentComponent>();
            _voltAttackStash = World.GetStash<VoltAttackComponent>();
            _empWaveRequestStash = World.GetStash<EmpWaveRequest>();
        }

        public void OnUpdate(float deltaTime)
        {
            bool viewportChecked = false;
            bool hasViewport = false;
            Rect viewport = default;

            foreach (Entity projectile in _filter)
            {
                ref ProjectileComponent projectileComponent = ref _projectileStash.Get(projectile);

                if (!projectileComponent.CollisionEnabled ||
                    projectileComponent.CleanupRequested ||
                    projectileComponent.RicochetPending)
                    continue;

                bool suppressHitRegistration =
                    projectileComponent.CurrentLifetime <
                    projectileComponent.HitSuppressionUntilTime;

                ColliderComponent projectileCollider =
                    _hitBoxStash.Get(projectile).Collider;
                Vector3 projectilePosition = ColliderGeometry.GetColliderWorldCenter(
                    _positionStash.Get(projectile).Position, projectileCollider);
                bool isShrapnelFragment = _shrapnelStash.Has(projectile);
                bool isShrapnelCharge = projectileComponent.WeaponType == WeaponType.ShrapnelStorm &&
                    !isShrapnelFragment;
                bool hitViewport = false;
                if (isShrapnelCharge)
                {
                    if (!viewportChecked)
                    {
                        hasViewport = _viewport.TryGetBounds(out viewport);
                        viewportChecked = true;
                    }

                    if (hasViewport)
                    {
                        Vector3 travel = projectileComponent.Direction * projectileComponent.Speed * deltaTime;
                        hitViewport = ProjectileViewport.TryGetImpact(
                            viewport, projectileCollider.Radius, projectilePosition - travel,
                            projectilePosition, out Vector3 impact);
                        if (hitViewport)
                        {
                            _positionStash.Get(projectile).Position += impact - projectilePosition;
                            projectilePosition = impact;
                        }
                    }
                }

                ClearIgnoredTargetAfterSeparation(
                    projectile,
                    ref projectileComponent);

                float queryRadius = GetQueryRadius(projectile);
                Entity shrapnelImpactTarget = default;

                _grid.Query(projectilePosition, queryRadius, _candidates);

                for (int i = 0; i < _candidates.Count; i++)
                {
                    Entity target = _candidates[i];

                    if (isShrapnelFragment &&
                        (target == _shrapnelStash.Get(projectile).SourceTarget || !_enemyFilter.Has(target)))
                    {
                        continue;
                    }

                    if (target == projectileComponent.Weapon ||
                        !_hitBoxStash.Has(target) ||
                        !AttackTargetRules.IsValidTarget(
                            target, projectileComponent.TargetTypes, _damageableFilter, _enemyFilter, _playerFilter))
                    {
                        continue;
                    }

                    bool overlaps = CheckCollision(projectile, target);

                    if (target == projectileComponent.TemporarilyIgnoredTarget)
                    {
                        if (overlaps)
                            continue;

                        projectileComponent.TemporarilyIgnoredTarget = default;
                    }

                    if (!overlaps)
                        continue;

                    // Keep all overlap detection in this system, but don't
                    // register a hit until the ricochet grace window ends.
                    if (suppressHitRegistration)
                        continue;

                    if (!TryRegisterHit(projectile, target))
                        continue;

                    CreateDamageRequest(projectile, target);

                    if (isShrapnelFragment)
                    {
                        ReflectShrapnelFragment(projectile, target, projectilePosition, ref projectileComponent);
                        break;
                    }

                    if (isShrapnelCharge)
                    {
                        if (_enemyFilter.Has(target))
                        {
                            shrapnelImpactTarget = target;
                            break;
                        }

                        if (hitViewport)
                            break;
                    }

                    if (projectileComponent.WeaponType == WeaponType.Volt &&
                        !_areaExpansionStash.Has(projectile) && _enemyFilter.Has(target))
                    {
                        RegisterVoltHit(projectileComponent, _positionStash.Get(target).Position);
                    }

                    CreateRicochetRequest(projectile, target);
                    projectileComponent.RicochetPending =
                        projectileComponent.RicochetPolicy !=
                            RicochetPolicyType.None &&
                        projectileComponent.RicochetChance > 0f;

                    if (projectileComponent.HitPolicy != HitPolicyType.Pierce)
                    {
                        if (projectileComponent.RicochetPending)
                            break;
                        continue;
                    }

                    if (projectileComponent.Pierce <= 0)
                    {
                        _cleanup.Request(projectile);
                        break;
                    }

                    projectileComponent.Pierce--;
                    if (projectileComponent.RicochetPending)
                        break;
                }

                if (hitViewport || shrapnelImpactTarget != default)
                {
                    _cleanup.Request(projectile);
                    _secondaryProjectiles.SpawnShrapnelImpact(projectile, shrapnelImpactTarget);
                }
            }
        }

        private void ReflectShrapnelFragment(
            Entity projectile, Entity target, Vector3 impactPosition, ref ProjectileComponent fragment)
        {
            Vector3 center = ColliderGeometry.GetColliderWorldCenter(
                _positionStash.Get(target).Position, _hitBoxStash.Get(target).Collider);
            Vector2 normal = impactPosition - center;
            Vector2 direction = fragment.Direction;
            if (Vector2.Dot(direction, normal) >= 0f)
                normal = _shrapnelStash.Get(projectile).PreviousPosition - center;
            if (Vector2.Dot(direction, normal) >= 0f)
                normal = -direction;

            fragment.Direction = Vector2.Reflect(direction, normal.normalized);
            fragment.TemporarilyIgnoredTarget = target;
        }

        private void ClearIgnoredTargetAfterSeparation(
            Entity projectile,
            ref ProjectileComponent projectileComponent)
        {
            Entity ignoredTarget = projectileComponent.TemporarilyIgnoredTarget;
            if (ignoredTarget == default)
                return;

            if (World.IsDisposed(ignoredTarget) ||
                !_hitBoxStash.Has(ignoredTarget) ||
                !_positionStash.Has(ignoredTarget) ||
                !CheckCollision(projectile, ignoredTarget))
            {
                projectileComponent.TemporarilyIgnoredTarget = default;
            }
        }

        private void CreateRicochetRequest(Entity projectile, Entity hitTarget)
        {
            ProjectileComponent projectileComponent =
                _projectileStash.Get(projectile);
            if (projectileComponent.RicochetPolicy == RicochetPolicyType.None ||
                projectileComponent.RicochetChance <= 0f)
                return;
            Entity request = World.CreateEntity();

            _ricochetRequestStash.Set(request, new RicochetRequest
            {
                Projectile = projectile,
                Weapon = projectileComponent.Weapon,
                HitTarget = hitTarget,
                SequenceId = projectileComponent.SequenceId,
                HitPosition = projectileComponent.WeaponType.UsesSwordAttack()
                    ? _positionStash.Get(projectile).Position
                    : _positionStash.Has(hitTarget)
                        ? _positionStash.Get(hitTarget).Position
                        : _positionStash.Get(projectile).Position
            });
        }

        private bool TryRegisterHit(Entity projectile, Entity target)
        {
            if (!_projectileHitStash.Has(projectile))
                return false;

            ref ProjectileComponent projectileComponent =
                ref _projectileStash.Get(projectile);

            ref ProjectileHitComponent hitComponent =
                ref _projectileHitStash.Get(projectile);

            List<ProjectileHitRecord> records = hitComponent.Records;

            if (records == null)
            {
                records = new List<ProjectileHitRecord>();
                hitComponent.Records = records;
            }

            int recordIndex = records.FindIndex(
                record => record.Target == target);

            switch (projectileComponent.HitPolicy)
            {
                case HitPolicyType.Pierce:
                case HitPolicyType.OncePerTarget:
                    {
                        if (recordIndex >= 0)
                            return false;

                        records.Add(new ProjectileHitRecord
                        {
                            Target = target,
                            NextHitTime = 0f,
                            LastHitLeg = projectileComponent.RicochetLeg
                        });

                        break;
                    }

                case HitPolicyType.PeriodicPerTarget:
                    {
                        float currentTime = projectileComponent.CurrentLifetime;
                        float hitInterval = Mathf.Max(
                            0.01f,
                            projectileComponent.HitInterval);

                        if (recordIndex < 0)
                        {
                            records.Add(new ProjectileHitRecord
                            {
                                Target = target,
                                NextHitTime = currentTime + hitInterval
                            });

                            break;
                        }

                        ProjectileHitRecord record = records[recordIndex];

                        if (currentTime < record.NextHitTime)
                            return false;

                        record.NextHitTime = currentTime + hitInterval;
                        records[recordIndex] = record;
                        break;
                    }

                case HitPolicyType.OncePerTargetPerLeg:
                    {
                        if (recordIndex < 0)
                        {
                            records.Add(new ProjectileHitRecord
                            {
                                Target = target,
                                LastHitLeg = projectileComponent.RicochetLeg
                            });
                            break;
                        }

                        ProjectileHitRecord record = records[recordIndex];
                        if (record.LastHitLeg == projectileComponent.RicochetLeg)
                            return false;

                        record.LastHitLeg = projectileComponent.RicochetLeg;
                        records[recordIndex] = record;
                        break;
                    }

                default:
                    return false;
            }

            hitComponent.HitCount++;

            return true;
        }

        private float GetQueryRadius(Entity entity)
        {
            ColliderComponent collider = _hitBoxStash.Get(entity).Collider;

            switch (collider.Type)
            {
                case ColliderType.Circle:
                    return collider.Radius;

                case ColliderType.Box:
                    return collider.Size.magnitude * 0.5f;

                case ColliderType.Capsule:
                    return collider.Length * 0.5f +
                           collider.Radius;

                case ColliderType.Sector:
                    return collider.Radius;

                default:
                    return 0f;
            }
        }

        private bool CheckCollision(Entity projectile, Entity target)
        {
            ColliderComponent projectileCollider =
                _hitBoxStash.Get(projectile).Collider;
            ColliderComponent targetCollider =
                _hitBoxStash.Get(target).Collider;

            Vector3 projectilePosition =
                _positionStash.Get(projectile).Position;
            Vector3 targetPosition = _positionStash.Get(target).Position;

            return ColliderGeometry.Overlaps(
                projectilePosition,
                projectileCollider,
                targetPosition,
                targetCollider);
        }

        private void RegisterVoltHit(ProjectileComponent shot, Vector3 position)
        {
            if (!_voltAttackStash.Has(shot.Weapon) || !_voltAttackStash.Get(shot.Weapon).RegisterHit())
                return;

            _empWaveRequestStash.Set(World.CreateEntity(), new EmpWaveRequest
            {
                Weapon = shot.Weapon,
                Position = position,
                Damage = shot.Damage,
                Radius = shot.EmpWaveRadius,
                TargetTypes = shot.TargetTypes
            });
        }

        private void CreateDamageRequest(Entity projectile, Entity target)
        {
            ref ProjectileComponent projectileComponent =
                ref _projectileStash.Get(projectile);

            Entity weapon = projectileComponent.Weapon;

            Entity owner = _weaponStash.Get(weapon).Owner;

            CreatureType sourceType = _statsStash.Get(owner).CreatureType;

            Entity requestEntity = World.CreateEntity();

            _damageRequestStash.Set(
                requestEntity,
                new DamageRequest
                {
                    Target = target,
                    Damage = projectileComponent.Damage,
                    ImpactPosition = _positionStash.Get(projectile).Position,
                    HasImpactPosition = true,
                    Context = new DamageContext
                    {
                        Weapon = weapon,
                        DamageType = DamageType.Direct,
                        SourceType = sourceType,
                        WeaponType = projectileComponent.WeaponType,
                        KnockbackOrigin = (projectileComponent.WeaponType == WeaponType.Axe ||
                                           projectileComponent.WeaponType == WeaponType.BladeGuard) &&
                                          !_areaExpansionStash.Has(projectile)
                            ? KnockbackOriginType.WeaponOwner
                            : KnockbackOriginType.ImpactPosition,
                    },
                });
        }

        public void Dispose()
        {
        }
    }
}

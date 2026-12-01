using System.Collections.Generic;
using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.EnemyComponents;
using ECS.PlayerComponents;
using ECS.ProjectileComponents;
using Gameplay;
using Gameplay.Spatial;
using ProjectileConfigs;
using Scellecs.Morpeh;
using UnityEngine;
using ECS.DamageableComponents;

namespace ECS.ProjectileSystems
{
    public sealed class GrenadeLauncherProjectileCreator : IProjectileCreator
    {
        private readonly GrenadeLauncherProjectileConfig _config;
        private readonly World _world;
        private readonly SpatialGrid _grid;
        private readonly List<Entity> _candidates = new List<Entity>();
        private readonly Stash<AttackComponent> _attackStash;
        private readonly Stash<AttackSequenceComponent> _sequenceStash;
        private readonly Stash<DamageableTag> _damageableStash;
        private readonly Stash<EnemyTag> _enemyStash;
        private readonly Stash<PlayerTag> _playerStash;
        private readonly Stash<PositionComponent> _positionStash;
        private readonly Stash<DeathComponent> _deathStash;
        private readonly Stash<ProjectileComponent> _projectileStash;
        private readonly Stash<GrenadeFlightComponent> _flightStash;
        private readonly Stash<RotationComponent> _rotationStash;
        private readonly Stash<HitBoxComponent> _hitBoxStash;

        public GrenadeLauncherProjectileCreator(
            World world,
            GrenadeLauncherProjectileConfig config,
            SpatialGrid grid)
        {
            _config = config;
            _world = world;
            _grid = grid;
            _attackStash = world.GetStash<AttackComponent>();
            _sequenceStash = world.GetStash<AttackSequenceComponent>();
            _damageableStash = world.GetStash<DamageableTag>();
            _enemyStash = world.GetStash<EnemyTag>();
            _playerStash = world.GetStash<PlayerTag>();
            _positionStash = world.GetStash<PositionComponent>();
            _deathStash = world.GetStash<DeathComponent>();
            _projectileStash = world.GetStash<ProjectileComponent>();
            _flightStash = world.GetStash<GrenadeFlightComponent>();
            _rotationStash = world.GetStash<RotationComponent>();
            _hitBoxStash = world.GetStash<HitBoxComponent>();
        }

        public void Create(Entity weapon, Entity[] projectiles)
        {
            if (_config == null ||
                !_attackStash.Has(weapon) ||
                !_positionStash.Has(weapon))
            {
                return;
            }

            AttackComponent attack = _attackStash.Get(weapon);
            bool isCluster = _config is ArmageddonProjectileConfig;
            for (int i = 0; i < projectiles.Length; i++)
            {
                Entity entity = projectiles[i];
                float spread = isCluster
                    ? (i - (projectiles.Length - 1) * 0.5f) * attack.Pattern.SpreadAngle
                    : StraightProjectileCreator.GetSpreadAngle(attack.Pattern, i, projectiles.Length);
                ref ProjectileComponent projectile = ref _projectileStash.Get(entity);
                projectile.Direction = StraightProjectileCreator.RotateDirection(projectile.Direction, spread);
                projectile.CollisionEnabled = false;
                _flightStash.Set(entity, new GrenadeFlightComponent
                {
                    ClusterProjectileScale = isCluster ? attack.ProjectileScale : 0f,
                    LaunchOffset = attack.DistanceFromSource,
                    ForwardDistance = Mathf.Max(0.1f, attack.Trajectory.FlightDistance),
                    ArcOffset = attack.Trajectory.GrenadeArcOffset ?? _config.ArcOffset,
                    FixedArcLength = attack.Trajectory.FixedGrenadeArcLength,
                    IsAwaitingLaunch = true
                });
                _rotationStash.Set(entity, default);
            }
        }

        internal bool TryLaunchGrenade(Entity entity)
        {
            ProjectileComponent projectile = _projectileStash.Get(entity);
            Entity weapon = projectile.Weapon;
            if (_world.IsDisposed(weapon) ||
                !_attackStash.Has(weapon) ||
                !_sequenceStash.Has(weapon) ||
                !_positionStash.Has(weapon))
            {
                return false;
            }

            AttackComponent attack = _attackStash.Get(weapon);
            Vector3 origin = _positionStash.Get(weapon).Position;
            origin.z = 0f;
            Vector3 direction = projectile.Direction;
            GrenadeFlightComponent queued = _flightStash.Get(entity);
            if (_config is not ArmageddonProjectileConfig)
            {
                Vector3 start = origin + direction * queued.LaunchOffset;
                Launch(entity, start, start + direction * queued.ForwardDistance, queued.ArcOffset,
                    arcLength: queued.FixedArcLength);
                return true;
            }

            List<Entity> visited = _sequenceStash.Get(weapon).VisitedTargets;
            Entity target = FindClusterTarget(origin, attack.TargetSearchRadius, projectile.TargetTypes, visited);
            Vector3 landing = origin + direction * (queued.LaunchOffset + queued.ForwardDistance);

            if (target != default)
            {
                visited.Remove(target);
                visited.Add(target);
                landing = _positionStash.Get(target).Position;
                landing.z = 0f;
                Vector3 aim = landing - origin;
                if (aim.sqrMagnitude > 0.0001f)
                    direction = aim.normalized;
            }

            Launch(entity, origin + direction * queued.LaunchOffset,
                landing, queued.ArcOffset, queued.ClusterProjectileScale);
            return true;
        }

        private Entity FindClusterTarget(
            Vector3 origin, float radius, AttackTargetType[] targetTypes, List<Entity> visited)
        {
            _grid.Query(origin, radius, _candidates);
            Entity best = default;
            int bestVisit = int.MaxValue;
            float bestDistance = float.MaxValue;
            float radiusSquared = radius * radius;

            foreach (Entity candidate in _candidates)
            {
                if (_world.IsDisposed(candidate) ||
                    _deathStash.Has(candidate) ||
                    !_positionStash.Has(candidate) ||
                    !_hitBoxStash.Has(candidate) ||
                    !AttackTargetRules.IsValidTarget(
                        candidate, targetTypes, _damageableStash, _enemyStash, _playerStash))
                {
                    continue;
                }

                float distance = ((Vector2)(_positionStash.Get(candidate).Position - origin)).sqrMagnitude;
                int visit = visited.IndexOf(candidate);
                if (distance > radiusSquared || visit > bestVisit ||
                    (visit == bestVisit && distance >= bestDistance))
                {
                    continue;
                }

                best = candidate;
                bestVisit = visit;
                bestDistance = distance;
            }

            return best;
        }

        internal void Launch(
            Entity entity,
            Vector3 start,
            Vector3 landing,
            float arcOffset,
            float clusterProjectileScale = 0f,
            float? arcLength = null)
        {
            start.z = 0f;
            landing.z = 0f;
            Vector3 span = landing - start;
            float distance = span.magnitude;
            ref ProjectileComponent projectile = ref _projectileStash.Get(entity);
            Vector3 direction = distance > 0.0001f ? span / distance : projectile.Direction;
            Vector3 lateral = new Vector3(-direction.y, direction.x, 0f);
            if (lateral.y < 0f)
                lateral = -lateral;

            float length = arcLength ?? GrenadeFlightComponent.CalculateArcLength(distance, arcOffset);
            float duration = Mathf.Max(0.05f, length / Mathf.Max(0.01f, projectile.Speed));
            projectile.Direction = direction;
            projectile.CollisionEnabled = false;
            projectile.RicochetChance = 0f;
            projectile.HitPolicy = HitPolicyType.OncePerTarget;
            projectile.Lifetime = Mathf.Max(
                projectile.Lifetime, duration + _config.ExplosionDuration + 0.1f);

            _positionStash.Get(entity).Position = start;
            _flightStash.Set(entity, new GrenadeFlightComponent
            {
                StartPosition = start,
                LandingPosition = landing,
                LateralDirection = lateral,
                ArcOffset = arcOffset,
                Duration = duration,
                ExplosionDuration = _config.ExplosionDuration,
                ClusterProjectileScale = clusterProjectileScale
            });

            _rotationStash.Set(entity, new RotationComponent
            {
                Angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg
            });

            ref ColliderComponent collider = ref _hitBoxStash.Get(entity).Collider;
            collider.Type = ColliderType.Circle;
            collider.Center = Vector2.zero;
            collider.Radius = Mathf.Max(0f, collider.Radius);
        }

    }
}

using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using ProjectileConfigs;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileSystems
{
    public sealed class AxeProjectileCreator : IProjectileCreator
    {
        private readonly ArcProjectileConfig _config;

        private readonly Stash<AttackComponent> _attackStash;
        private readonly Stash<AttackSequenceComponent> _sequenceStash;
        private readonly Stash<PositionComponent> _positionStash;
        private readonly Stash<ProjectileComponent> _projectileStash;
        private readonly Stash<RotationComponent> _rotationStash;
        private readonly Stash<ArcTrajectoryComponent> _arcTrajectoryStash;
        private readonly Stash<HitBoxComponent> _hitBoxStash;
        private readonly Stash<ProjectileVisualFlipComponent> _visualFlipStash;

        public AxeProjectileCreator(
            World world,
            ArcProjectileConfig config)
        {
            _config = config;

            _attackStash = world.GetStash<AttackComponent>();
            _sequenceStash = world.GetStash<AttackSequenceComponent>();
            _positionStash = world.GetStash<PositionComponent>();
            _projectileStash = world.GetStash<ProjectileComponent>();
            _rotationStash = world.GetStash<RotationComponent>();
            _arcTrajectoryStash = world.GetStash<ArcTrajectoryComponent>();
            _hitBoxStash = world.GetStash<HitBoxComponent>();
            _visualFlipStash = world.GetStash<ProjectileVisualFlipComponent>();
        }

        public void Create(Entity weapon, Entity[] projectiles)
        {
            if (_config == null || projectiles.Length == 0 ||
                !_attackStash.Has(weapon) ||
                !_sequenceStash.Has(weapon) ||
                !_positionStash.Has(weapon))
            {
                return;
            }

            ref AttackComponent attack = ref _attackStash.Get(weapon);
            ref AttackSequenceComponent sequence =
                ref _sequenceStash.Get(weapon);

            bool isBladeGuard = _config.WeaponType == WeaponType.BladeGuard;
            Vector3 aimDirection = _projectileStash.Get(projectiles[0]).Direction;
            if (!sequence.OrbitDirectionAssigned)
            {
                sequence.OrbitClockwise = sequence.HasOrbitDirection
                    ? !sequence.OrbitClockwise
                    : !isBladeGuard && aimDirection.x >= 0f;
                sequence.HasOrbitDirection = true;
                sequence.OrbitDirectionAssigned = true;
            }

            int swingCount = attack.EffectiveShots;
            float halfTurn = sequence.OrbitClockwise ? -180f : 180f;
            float aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            float firstStart = isBladeGuard ? _config.StartAngle : aimAngle - halfTurn * 0.5f;
            float duration = Mathf.Max(0.01f, attack.Trajectory.Duration) * swingCount;
            float radius = Mathf.Max(0f, attack.DistanceFromSource);
            CreateOrbit(weapon, projectiles, radius, firstStart, halfTurn * swingCount, duration, swingCount);
        }

        private void CreateOrbit(
            Entity weapon,
            Entity[] projectiles,
            float radius,
            float firstStart,
            float sweep,
            float duration,
            int swingCount)
        {
            Vector3 center = _positionStash.Get(weapon).Position;
            for (int i = 0; i < projectiles.Length; i++)
            {
                Entity projectile = projectiles[i];
                float start = firstStart + 360f * i / projectiles.Length;
                float end = start + sweep;
                Vector3 radial = Quaternion.Euler(0f, 0f, start) * Vector3.right;
                _positionStash.Get(projectile).Position = center + radial * radius;
                _rotationStash.Set(projectile, new RotationComponent { Angle = start });
                _projectileStash.Get(projectile).Lifetime = duration;
                _visualFlipStash.Set(projectile, new ProjectileVisualFlipComponent
                {
                    FlipY = sweep > 0f
                });

                ref ColliderComponent collider = ref _hitBoxStash.Get(projectile).Collider;
                collider.Angle = start;
                _arcTrajectoryStash.Set(projectile, new ArcTrajectoryComponent
                {
                    Anchor = ArcTrajectoryAnchor.Weapon,
                    Direction = Vector3.right,
                    Radius = radius,
                    StartAngle = start,
                    EndAngle = end,
                    StartRotationAngle = start,
                    EndRotationAngle = end,
                    Duration = duration,
                    SwingCount = swingCount,
                    BaseColliderCenter = collider.Center,
                    ColliderOffset = _config.ColliderOffset
                });
            }
        }
    }
}

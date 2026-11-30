using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.ProjectileSystems
{
    public sealed class SwordProjectileCreator : IProjectileCreator
    {
        private readonly Stash<SwordAttackComponent> _swordStash;
        private readonly Stash<AttackComponent> _attackStash;
        private readonly Stash<PositionComponent> _positionStash;
        private readonly Stash<ProjectileComponent> _projectileStash;
        private readonly Stash<RotationComponent> _rotationStash;
        private readonly Stash<HitBoxComponent> _hitBoxStash;
        private readonly Stash<ProjectileHitComponent> _projectileHitStash;
        private readonly Stash<SwordThrustComponent> _thrustStash;
        private readonly Stash<SwordSlashComponent> _swordSlashStash;

        public SwordProjectileCreator(World world)
        {
            _swordStash = world.GetStash<SwordAttackComponent>();
            _attackStash = world.GetStash<AttackComponent>();
            _positionStash = world.GetStash<PositionComponent>();
            _projectileStash = world.GetStash<ProjectileComponent>();
            _rotationStash = world.GetStash<RotationComponent>();
            _hitBoxStash = world.GetStash<HitBoxComponent>();
            _projectileHitStash = world.GetStash<ProjectileHitComponent>();
            _thrustStash = world.GetStash<SwordThrustComponent>();
            _swordSlashStash = world.GetStash<SwordSlashComponent>();
        }

        public void Create(Entity weapon, Entity[] projectiles)
        {
            foreach (Entity projectile in projectiles)
                CreateCycle(weapon, projectile);
        }

        internal void CreateCycle(Entity weapon, Entity entity)
        {
            if (!_swordStash.Has(weapon) || !_attackStash.Has(weapon) ||
                !_positionStash.Has(weapon) || !_projectileStash.Has(entity) ||
                !_positionStash.Has(entity) || !_hitBoxStash.Has(entity))
                return;

            AttackComponent attack = _attackStash.Get(weapon);
            ref ProjectileComponent projectile = ref _projectileStash.Get(entity);
            Vector3 forward = projectile.Direction;
            forward.z = 0f;
            forward = forward.sqrMagnitude > 0.0001f
                ? forward.normalized
                : Vector3.right;

            SwordAttackComponent sword = _swordStash.Get(weapon);
            float duration = Mathf.Max(0.01f, attack.Trajectory.Duration);
            var thrust = new SwordThrustComponent
            {
                Owner = weapon,
                StartPosition = forward * attack.DistanceFromSource,
                FollowOwner = true,
                Forward = forward,
                ThrustDistance = Mathf.Max(0.1f, sword.ThrustDistance),
                ZigZagWidth = Mathf.Max(0.1f, sword.ZigZagWidth),
                Duration = duration,
                SegmentInterval = Mathf.Max(duration, attack.ShotInterval),
                SegmentCount = attack.EffectiveShots,
            };
            Vector3 segment = thrust.GetSegmentOffset(0);
            thrust.EndPosition = thrust.StartPosition + segment;
            float angle = Mathf.Atan2(segment.y, segment.x) * Mathf.Rad2Deg;
            projectile.Direction = segment.normalized;
            projectile.SwingIndex = 0;
            // AttackSequenceSystem records the endpoint before cleaning up the thrust.
            projectile.Lifetime = 0f;

            _positionStash.Get(entity).Position = _positionStash.Get(weapon).Position + thrust.StartPosition;
            _rotationStash.Set(entity, new RotationComponent { Angle = angle });
            _thrustStash.Set(entity, thrust);
            _hitBoxStash.Get(entity).Collider.Angle = angle;
            _swordSlashStash.Set(entity, new SwordSlashComponent
            {
                SequenceId = projectile.SequenceId,
                MirrorY = forward.x < 0f,
            });
        }

        internal void Redirect(Entity entity)
        {
            ref ProjectileComponent projectile = ref _projectileStash.Get(entity);
            ref SwordThrustComponent thrust = ref _thrustStash.Get(entity);

            Vector3 forward = CardinalSectors.ToDirection(Random.Range(0, CardinalSectors.Count));

            thrust.Forward = forward;
            thrust.StartPosition = _positionStash.Get(entity).Position;
            thrust.EndPosition = thrust.StartPosition + thrust.GetSegmentOffset(0);
            thrust.FollowOwner = false;
            thrust.CurrentTime = 0f;
            thrust.SegmentIndex = 0;

            projectile.Direction = (thrust.EndPosition - thrust.StartPosition).normalized;
            projectile.RicochetLeg++;
            projectile.RicochetsCount++;
            projectile.AttackCompletionReported = false;
            _projectileHitStash.Get(entity).Records?.Clear();
            _swordSlashStash.Get(entity).MirrorY = forward.x < 0f;
        }
    }
}

using Configs;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using ProjectileConfigs;
using UnityEngine;

namespace ECS.AttackComponents
{
    public struct AttackGeometry
    {
        public float DistanceFromSource;
        public float ProjectileLifetime;
        public float ProjectileScaleBonusPercent;
        private float _baseScale;
        private float? _runtimeProjectileScale;
        private float _rearExtent;
        private float _flightDistance;
        private float _zigZagAmplitude;
        private float _shakeAmplitude;
        private float? _grenadeArcOffset;
        private float? _empWaveRadius;
        private float _thrustDistance;
        private float _zigZagWidth;
        private bool _isTurret;
        private bool _isElectricFlight;
        private bool _hasFixedGrenadeArc;

        public AttackGeometry(WeaponType type, AttackConfig config, ProjectileConfig projectile)
        {
            DistanceFromSource = config.DistanceFromSource;
            ProjectileLifetime = config.ProjectileLifetime;
            ProjectileScaleBonusPercent = 0f;
            _baseScale = Mathf.Max(0f, config.ProjectileScale);
            _runtimeProjectileScale = null;
            _rearExtent = GetRearExtent(projectile);
            _flightDistance = config.Trajectory.FlightDistance;
            _zigZagAmplitude = config.Trajectory.ZigZagAmplitude;
            _shakeAmplitude = config.Trajectory.ShakeAmplitude;
            _grenadeArcOffset = (projectile as GrenadeLauncherProjectileConfig)?.ArcOffset;
            _empWaveRadius = (projectile as VoltProjectileConfig)?.WaveRadius;
            _thrustDistance = config.ThrustDistance;
            _zigZagWidth = config.ZigZagWidth;
            _isTurret = type.IsTurret();
            _isElectricFlight = type == WeaponType.ElectricRifle || type == WeaponType.Volt;
            _hasFixedGrenadeArc = type == WeaponType.GrenadeLauncher;
        }

        private float ScaleRatio => _runtimeProjectileScale is float scale
            ? scale / (_baseScale > 0f ? _baseScale : 1f)
            : Mathf.Max(0f, 1f + (ProjectileScaleBonusPercent / 100f));

        public static void Recalculate(ref AttackComponent attack)
        {
            AttackGeometry geometry = attack.Geometry;
            float trajectoryScale = geometry.GetTrajectoryScale(attack.ScaleAttackGeometryWithProjectile);
            attack.ProjectileScale = geometry._runtimeProjectileScale ?? geometry._baseScale * geometry.ScaleRatio;
            attack.DistanceFromSource = geometry.DistanceFromSource + geometry.GetRearClearance(attack.ProjectileScale);
            attack.Trajectory.FlightDistance = geometry._flightDistance * trajectoryScale;
            attack.Trajectory.ZigZagAmplitude = geometry._zigZagAmplitude * trajectoryScale;
            attack.Trajectory.ShakeAmplitude = geometry._shakeAmplitude * trajectoryScale;
            attack.Trajectory.GrenadeArcOffset = geometry._grenadeArcOffset * trajectoryScale;
            geometry.UpdateFixedGrenadeArcLength(ref attack.Trajectory);
            attack.EmpWaveRadius = geometry._empWaveRadius * trajectoryScale;
            attack.ProjectileLifetime = geometry.ProjectileLifetime * (geometry._isElectricFlight ? trajectoryScale : 1f);
        }

        public SwordAttackComponent GetSwordAttack(in AttackComponent attack)
        {
            float scale = GetTrajectoryScale(attack.ScaleAttackGeometryWithProjectile);
            return new SwordAttackComponent
            {
                ThrustDistance = _thrustDistance * scale,
                ZigZagWidth = _zigZagWidth * scale,
            };
        }

        internal static bool ApplyRuntimeTuning(ref AttackComponent attack, in AttackComponent previous)
        {
            ref AttackGeometry geometry = ref attack.Geometry;
            float oldTrajectoryScale = geometry.GetTrajectoryScale(previous.ScaleAttackGeometryWithProjectile);
            if (attack.DistanceFromSource != previous.DistanceFromSource)
            {
                geometry.DistanceFromSource = attack.DistanceFromSource - geometry.GetRearClearance(previous.ProjectileScale);
            }

            geometry._flightDistance = UpdateTuningBase(
                geometry._flightDistance, previous.Trajectory.FlightDistance, attack.Trajectory.FlightDistance, oldTrajectoryScale);
            geometry._zigZagAmplitude = UpdateTuningBase(
                geometry._zigZagAmplitude, previous.Trajectory.ZigZagAmplitude, attack.Trajectory.ZigZagAmplitude, oldTrajectoryScale);
            geometry._shakeAmplitude = UpdateTuningBase(
                geometry._shakeAmplitude, previous.Trajectory.ShakeAmplitude, attack.Trajectory.ShakeAmplitude, oldTrajectoryScale);
            geometry.ProjectileLifetime = UpdateTuningBase(
                geometry.ProjectileLifetime,
                previous.ProjectileLifetime,
                attack.ProjectileLifetime,
                geometry._isElectricFlight ? oldTrajectoryScale : 1f);

            bool scaleChanged = attack.ProjectileScale != previous.ProjectileScale;
            if (scaleChanged)
                geometry._runtimeProjectileScale = Mathf.Max(0f, attack.ProjectileScale);

            bool recalculate = scaleChanged ||
                               attack.ScaleAttackGeometryWithProjectile != previous.ScaleAttackGeometryWithProjectile;
            if (recalculate)
                Recalculate(ref attack);
            else if (attack.Trajectory.FlightDistance != previous.Trajectory.FlightDistance)
                geometry.UpdateFixedGrenadeArcLength(ref attack.Trajectory);

            return recalculate;
        }

        internal void CaptureSwordTuning(bool scaleGeometry, in SwordAttackComponent previous, in SwordAttackComponent sword)
        {
            float scale = GetTrajectoryScale(scaleGeometry);
            _thrustDistance = UpdateTuningBase(_thrustDistance, previous.ThrustDistance, sword.ThrustDistance, scale);
            _zigZagWidth = UpdateTuningBase(_zigZagWidth, previous.ZigZagWidth, sword.ZigZagWidth, scale);
        }

        private static float UpdateTuningBase(float baseline, float previous, float current, float scale)
        {
            if (current == previous)
                return baseline;

            return scale > 0f ? current / scale : current;
        }

        private static float GetRearExtent(ProjectileConfig projectile)
        {
            if (projectile is GrenadeLauncherProjectileConfig or RocketLauncherProjectileConfig or TacticalComplexProjectileConfig)
                return GetFlightSpriteRearExtent(projectile);

            ColliderConfig collider = projectile?.Collider;
            if (collider == null)
                return 0f;

            float radius = Mathf.Max(0f, collider.Radius);
            float rear = collider.Type switch
            {
                ColliderType.Box => Mathf.Max(0f, collider.Size.x) * 0.5f,
                ColliderType.Capsule when collider.CapsuleOrientation == CapsuleOrientation.X =>
                    Mathf.Max(radius, collider.Length * 0.5f),
                ColliderType.Sector => -radius * Mathf.Min(0f, Mathf.Cos(
                    Mathf.Clamp(collider.Size.x, 0f, 360f) * 0.5f * Mathf.Deg2Rad)),
                _ => radius
            };
            return Mathf.Max(0f, rear - collider.Center.x);
        }

        private static float GetFlightSpriteRearExtent(ProjectileConfig projectile)
        {
            if (projectile.Prefab == null)
                return 0f;

            Transform root = projectile.Prefab.transform;
            SpriteRenderer renderer = root.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null || renderer.sprite == null)
                return 0f;

            Bounds bounds = renderer.sprite.bounds;
            Vector3 center = bounds.center;
            if (renderer.flipX)
                center.x = -center.x;
            if (renderer.flipY)
                center.y = -center.y;
            Transform spriteTransform = renderer.transform;
            Vector3 forward = root.right;
            float centerOffset = Vector3.Dot(spriteTransform.TransformPoint(center) - root.position, forward);
            float width = Mathf.Abs(Vector3.Dot(
                spriteTransform.TransformVector(Vector3.right * bounds.extents.x), forward));
            float height = Mathf.Abs(Vector3.Dot(
                spriteTransform.TransformVector(Vector3.up * bounds.extents.y), forward));
            return Mathf.Max(0f, width + height - centerOffset);
        }

        private float GetTrajectoryScale(bool scaleGeometry) => scaleGeometry ? ScaleRatio : 1f;

        private float GetRearClearance(float projectileScale) => _isTurret
            ? 0f
            : _rearExtent * Mathf.Max(0f, projectileScale - _baseScale);

        private void UpdateFixedGrenadeArcLength(ref TrajectoryComponent trajectory)
        {
            if (_hasFixedGrenadeArc && trajectory.GrenadeArcOffset is float arcOffset)
            {
                trajectory.FixedGrenadeArcLength = GrenadeFlightComponent.CalculateArcLength(
                    Mathf.Max(0.1f, trajectory.FlightDistance), arcOffset);
            }
        }
    }
}

using ECS.CommonSystems;
using ECS.ProjectileSystems;
using ECS.TrajectorySystems;
using Gameplay.Navigation;
using Gameplay.Spatial;
using ProjectileConfigs;
using Scellecs.Morpeh;
using UnityEngine;
using Zenject;

namespace ECS.WeaponSystems
{
    public sealed class WeaponCombatSystems
    {
        private readonly SpatialGrid _grid;
        private readonly ProjectileDatabase _database;
        private readonly Transform _container;
        private readonly NavigationGrid _navigation;
        private readonly ProjectileViewport _viewport;
        private readonly SecondaryProjectileSpawner _secondaryProjectiles;

        public WeaponCombatSystems(
            World world,
            ProjectileDatabase database,
            ProjectileFactory factory,
            SpatialGrid grid,
            NavigationGrid navigation,
            ProjectileViewport viewport,
            [Inject(Id = "ProjectileContainer")] Transform container)
        {
            _grid = grid;
            _database = database;
            _container = container;
            _navigation = navigation;
            _viewport = viewport;
            _secondaryProjectiles = new SecondaryProjectileSpawner(world, factory);

            Releases = new ProjectileReleaseScheduler(world, factory);
        }

        public ProjectileReleaseScheduler Releases { get; }

        public void AddAttacks(SystemsGroup systems)
        {
            systems.AddSystem(new TurretDeploymentSystem(_container, _navigation));
            systems.AddSystem(new AttackCooldownSystem());
            systems.AddSystem(new AttackSystem());
            systems.AddSystem(new AttackExecutionSystem(Releases));
        }

        public void AddProjectileMotion(SystemsGroup systems)
        {
            systems.AddSystem(new ProjectileCreationSystem(Releases));
            systems.AddSystem(new StraightTrajectorySystem());
            systems.AddSystem(new ShrapnelFragmentFlightSystem(_viewport));
            systems.AddSystem(new ElectricTrajectorySystem(_grid));
            systems.AddSystem(new ArcTrajectorySystem());
            systems.AddSystem(new SwordThrustSystem());
            systems.AddSystem(new GrenadeLauncherFlightSystem(_secondaryProjectiles));
            systems.AddSystem(new RocketLauncherFlightSystem());
            systems.AddSystem(new TacticalRocketFlightSystem());
            systems.AddSystem(new EmpWaveSystem(_database, _container));
            systems.AddSystem(new AreaExpansionSystem());
            systems.AddSystem(new RipperTrajectorySystem());
            systems.AddSystem(new ProjectileViewSystem());
        }

        public void AddProjectileHits(SystemsGroup systems)
        {
            systems.AddSystem(new ProjectileCollisionCheckSystem(_grid, _secondaryProjectiles, _viewport));
            systems.AddSystem(new ProjectileLifeTimeSystem());
        }

        public void AddHitEffects(SystemsGroup systems)
        {
            systems.AddSystem(new EffectSystem());
            systems.AddSystem(new RicochetSystem(_grid));
            systems.AddSystem(new AttackSequenceSystem());
        }
    }
}

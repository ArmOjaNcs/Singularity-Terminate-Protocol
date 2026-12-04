using System;

using Core.Services;
using DamageableConfigs;
using ECS.BattleSystems;
using ECS.CommonComponents;
using ECS.CommonSystems;
using ECS.DamageableItemSystems;
using ECS.DamageSystems;
using ECS.DebugSystems;
using ECS.EnemySystems;
using ECS.PlayerSystems;
using ECS.ProjectileSystems;
using ECS.WeaponSystems;
using EnemyConfigs;
using Gameplay.Enemy;
using Gameplay.Items;
using Gameplay.Navigation;
using Gameplay.Player;
using Gameplay.Spatial;
using PlayerConfigs;

using Scellecs.Morpeh;
using UnityEngine;
using Zenject;

namespace Core.Game
{
    public sealed class BattleStarter : IDisposable
    {
        private PlayerConfig _playerConfig;

        private EnemyConfigsDatabase _enemyConfigsDatabase;
        private WavesSpawnConfig _wavesSpawnConfig;
        private DamageableItemsDatabase _damageableItemsDatabase;

        private Vector3 _playerSpawnPoint;
        private NavigationGrid _navigationGrid;

        private World _world;
        private BattlePresentation _presentation;
        private SystemsGroup _gameplaySystems;
        private SpatialGrid _spatialGrid;
        private BattleTime _battleTime;
        private BattlePause _battlePause;

        private WeaponFactory _weaponFactory;
        private PlayerFactory _playerFactory;
        private EnemyFactory _enemyFactory;
        private WeaponCombatSystems _weaponCombatSystems;
        private LootFactory _lootFactory;
        private DamageableItemsFactory _damageableItemsFactory;

        private PlayerDeathSystem _playerDeathSystem;
        private EnemySpawnSystem _enemySpawnSystem;
        private DamageableItemsSpawnSystem _damageableSpawnSystem;
        private BattleStatistics _battleStatistics;
        private float _maxBattleTime;
        private UIService _uiService;

        public BattleStarter(
            World world,
            PlayerConfig playerConfig,
            EnemyConfigsDatabase enemyConfigsDatabase,
            WavesSpawnConfig wavesSpawnConfig,
            DamageableItemsDatabase damageableItemsDatabase,
            UIService uiService,
            PlayerFactory playerFactory,
            WeaponFactory weaponFactory,
            EnemyFactory enemyFactory,
            LootFactory lootFactory,
            DamageableItemsFactory damageableItemsFactory,
            Vector3 spawnPoint,
            NavigationGrid navigationGrid,
            SpatialGrid spatialGrid,
            BattlePresentation presentation,
            BattleStatistics battleStatistics,
            WeaponCombatSystems weaponCombatSystems,
            BattleTime battleTime,
            BattlePause battlePause,
            [Inject(Id = "MaxBattleTime")] float maxBattleTime)
        {
            _world = world;
            _playerConfig = playerConfig;
            _enemyConfigsDatabase = enemyConfigsDatabase;
            _wavesSpawnConfig = wavesSpawnConfig;
            _damageableItemsDatabase = damageableItemsDatabase;

            _playerSpawnPoint = spawnPoint;
            _navigationGrid = navigationGrid;
            _spatialGrid = spatialGrid;

            _uiService = uiService;

            _playerFactory = playerFactory;
            _weaponFactory = weaponFactory;
            _enemyFactory = enemyFactory;
            _lootFactory = lootFactory;
            _damageableItemsFactory = damageableItemsFactory;

            _presentation = presentation;
            _battleStatistics = battleStatistics;
            _battleTime = battleTime;
            _battlePause = battlePause;
            _weaponCombatSystems = weaponCombatSystems;

            _maxBattleTime = maxBattleTime;

            Initialize();
        }

        public void Dispose()
        {
            if (_gameplaySystems != null)
            {
                _battlePause.Resume();
                _world.RemoveSystemsGroup(_gameplaySystems);
                _gameplaySystems = null;
            }
        }

        private void Initialize()
        {
            CreateSystems();
            CreatePlayer();
        }

        private void CreateSystems()
        {
            _gameplaySystems = _world.CreateSystemsGroup();

            AddTargetingSystems();
            AddMovementSystems();
            AddAttackSystems();
            AddProjectileSystems();
            AddCombatSystems();
            AddViewSystems();
            AddLifecycleSystems();
            AddBattleSystems();
            AddDebugSystems();

            _world.AddSystemsGroup(0, _gameplaySystems);
        }

        private void AddMovementSystems()
        {
            _gameplaySystems.AddSystem(new PlayerInputSystem());
            _gameplaySystems.AddSystem(new PlayerMovementSystem(_navigationGrid));
            _gameplaySystems.AddSystem(new WeaponPositionSystem());
            _gameplaySystems.AddSystem(new EnemyPanicSystem(_navigationGrid));
            _gameplaySystems.AddSystem(new EnemyMovementSystem(_navigationGrid, _spatialGrid));
        }

        private void AddTargetingSystems()
        {
            _gameplaySystems.AddSystem(new SpatialGridSystem(_spatialGrid));
            _gameplaySystems.AddSystem(new TargetSelectionSystem(_spatialGrid));
        }

        private void AddAttackSystems()
        {
            _weaponCombatSystems.AddAttacks(_gameplaySystems);
            _gameplaySystems.AddSystem(new EnemyAttackAnimationSystem());
        }

        private void AddProjectileSystems()
        {
            _weaponCombatSystems.AddProjectileMotion(_gameplaySystems);
            _weaponCombatSystems.AddProjectileHits(_gameplaySystems);
        }

        private void AddCombatSystems()
        {
            _gameplaySystems.AddSystem(new BurnStatusSystem());
            _gameplaySystems.AddSystem(new DamageOverTimeStatusSystem());
            _gameplaySystems.AddSystem(new DamageSystem());
            _gameplaySystems.AddSystem(new ColorRuntimeSystem());
            _gameplaySystems.AddSystem(new TraumaStatusSystem());
            _weaponCombatSystems.AddHitEffects(_gameplaySystems);
            _gameplaySystems.AddSystem(new KnockbackSystem(_navigationGrid));
            _gameplaySystems.AddSystem(new TwistStatusSystem());
        }

        private void AddViewSystems()
        {
            _gameplaySystems.AddSystem(new ViewPositionSystem());
            _gameplaySystems.AddSystem(new ViewSortingSystem());
            _gameplaySystems.AddSystem(new ProjectileSortingSystem());

            _gameplaySystems.AddSystem(new MoveAnimationSystem());
            _gameplaySystems.AddSystem(new UnitTimeScaleSystem());
        }

        private void AddLifecycleSystems()
        {
            _playerDeathSystem = new PlayerDeathSystem();

            _enemySpawnSystem = new EnemySpawnSystem(
                _enemyFactory,
                _enemyConfigsDatabase,
                _wavesSpawnConfig,
                _navigationGrid);

            _damageableSpawnSystem = new DamageableItemsSpawnSystem(
                _damageableItemsFactory,
                _damageableItemsDatabase,
                _navigationGrid);

            _gameplaySystems.AddSystem(_enemySpawnSystem);
            _gameplaySystems.AddSystem(_damageableSpawnSystem);
            _gameplaySystems.AddSystem(new LootSpawnSystem(_lootFactory));

            _gameplaySystems.AddSystem(_playerDeathSystem);
            _gameplaySystems.AddSystem(new CleanupSystem());
            _gameplaySystems.AddSystem(new EnemyDeathSystem(_battleTime));
            _gameplaySystems.AddSystem(new DamageableDestroySystem());

            _gameplaySystems.AddSystem(new ItemScanSystem());
            _gameplaySystems.AddSystem(new ItemPickupSystem(_lootFactory));
            _gameplaySystems.AddSystem(new ChestPickupSystem(_uiService));

            _gameplaySystems.AddSystem(new PlayerExperienceSystem());
            _gameplaySystems.AddSystem(new PlayerUpgradeSystem(_weaponFactory));
            _gameplaySystems.AddSystem(new LevelUpSystem(_uiService));

            _gameplaySystems.AddSystem(new PlayerHealingSystem());
        }

        private void AddBattleSystems()
        {
            _gameplaySystems.AddSystem(new BattleTimerSystem(_maxBattleTime, _presentation.BindTimer));
            _gameplaySystems.AddSystem(new BattleStatisticsSystem(_battleStatistics));
        }

        private void AddDebugSystems()
        {
            _gameplaySystems.AddSystem(new DebugLevelUpSystem());
        }

        private void CreatePlayer()
        {
            GameObject player = _playerFactory.Create(_playerConfig, _playerSpawnPoint);

            if (player == null)
                throw new InvalidOperationException("The battle could not create the configured player.");

            _presentation.BindPlayer(player, _world);
        }
    }
}

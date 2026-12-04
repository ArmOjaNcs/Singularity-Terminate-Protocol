using System;
using Cinemachine;
using Core.Game;
using ECS.CommonComponents;
using ECS.CommonSystems;
using ECS.ProjectileSystems;
using ECS.WeaponSystems;
using EnemyConfigs;
using Gameplay.Enemy;
using Gameplay.Items;
using Gameplay.Navigation;
using Gameplay.Player;
using Gameplay.Spatial;
using PlayerConfigs;
using UnityEngine;
using Zenject;

namespace Core.Installers
{
    public class GameInstaller : MonoInstaller
    {
        [Header("Timer")]
        [SerializeField] private float _maxBattleTime = 30000f;

        [Header("Player")]
        [SerializeField] private PlayerConfig _playerConfig;
        [SerializeField] private Vector3 _playerSpawnPoint;

        [Header("Arena")]
        [SerializeField] private NavigationGrid _navigationGrid;
        [SerializeField] private WavesSpawnConfig _wavesSpawnConfig;

        [Header("Camera")]
        [SerializeField] private CinemachineVirtualCamera _camera;
        [SerializeField] private PolygonCollider2D _cameraBounds;

        [Header("Containers")]
        [SerializeField] private Transform _projectileContainer;
        [SerializeField] private Transform _enemyContainer;
        [SerializeField] private Transform _lootContainer;
        [SerializeField] private Transform _damageableContainer;

        public override void InstallBindings()
        {
            BindInstances();
            BindFactories();
            BindBattle();
        }

        private void BindFactories()
        {
            Container.Bind<WeaponFactory>().AsSingle();
            Container.Bind<PlayerFactory>().AsSingle();
            Container.Bind<EnemyFactory>().AsSingle();
            Container.Bind<LootFactory>().AsSingle();
            Container.Bind<DamageableItemsFactory>().AsSingle();
            Container.Bind<ProjectileFactory>().AsSingle();
        }

        private void BindBattle()
        {
            Container.Bind<float>().WithId("MaxBattleTime").FromInstance(_maxBattleTime);
            Container.Bind<SpatialGrid>().AsSingle();
            Container.Bind<ProjectileViewport>().AsSingle();
            Container.Bind<WeaponCombatSystems>().AsSingle();
            Container.Bind<BattleStatistics>().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<BattleTime>().AsSingle();
            Container.Bind<ViewPause>().AsSingle();
            Container.Bind<BattlePause>().AsSingle();
            Container.Bind<BattlePresentation>().AsSingle();
            Container.BindInterfacesAndSelfTo<BattleStarter>().AsSingle().NonLazy();
        }

        private void BindInstances()
        {
            BindPlayerInstances();
            BindArenaInstances();
            BindCameraInstances();
            BindContainerInstances();
        }

        private void BindPlayerInstances()
        {
            Container.BindInstance(_playerConfig).AsSingle();
            Container.BindInstance(_playerSpawnPoint).AsSingle();
        }

        private void BindArenaInstances()
        {
            Container.BindInstance(_navigationGrid).AsSingle();
            Container.BindInstance(_wavesSpawnConfig).AsSingle();
        }

        private void BindCameraInstances()
        {
            Container.BindInstance(_camera).AsSingle();
            Container.BindInstance(_cameraBounds).AsSingle();
        }

        private void BindContainerInstances()
        {
            Container.BindInstance(_projectileContainer)
                .WithId("ProjectileContainer");

            Container.BindInstance(_enemyContainer)
                .WithId("EnemyContainer");

            Container.BindInstance(_lootContainer)
                .WithId("LootContainer");

            Container.BindInstance(_damageableContainer)
                .WithId("DamageableContainer");
        }
    }
}

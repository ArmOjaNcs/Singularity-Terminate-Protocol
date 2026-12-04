using System;
using System.Collections.Generic;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using ECS.PlayerSystems;
using ECS.ViewComponents;
using ECS.WeaponSystems;
using Gameplay.Creatures;
using Gameplay.View;
using PlayerConfigs;
using Scellecs.Morpeh;
using UI;
using UniRx;
using UnityEngine;
using UpgradeConfigs;
using WeaponConfigs;

namespace Gameplay.Player
{
    public sealed class PlayerFactory
    {
        private const int InitialFirstLevelUpXP = 100;

        private readonly World _world;
        private readonly CreatureFactory _creatureFactory;

        private readonly Stash<PlayerTag> _playerTagStash;
        private readonly Stash<PlayerStatsComponent> _playerStatsStash;
        private readonly Stash<HealthComponent> _healthStash;
        private readonly Stash<PlayerInputComponent> _inputStash;
        private readonly Stash<PlayerExperienceComponent> _xpStash;
        private readonly Stash<LooterComponent> _looterStash;
        private readonly Stash<PlayerInventoryComponent> _inventoryStash;

        private readonly Stash<ViewComponent> _viewStash;
        private readonly Stash<AnimatedCreatureComponent> _animatedCreatureStash;
        private readonly Stash<PlayerViewComponent> _playerViewStash;

        private List<NewWeaponUpgradeConfig> _weaponUpgradeConfigs;
        private List<NewTurretUpgradeConfig> _turretUpgradeConfigs;

        public PlayerFactory(
            World world,
            WeaponFactory weaponFactory,
            List<NewWeaponUpgradeConfig> weaponUpgradeConfigs,
            List<NewTurretUpgradeConfig> turretUpgradeConfigs)
        {
            _world = world;
            _creatureFactory = new CreatureFactory(world, weaponFactory);
            _weaponUpgradeConfigs = weaponUpgradeConfigs;
            _turretUpgradeConfigs = turretUpgradeConfigs;

            _playerTagStash = world.GetStash<PlayerTag>();
            _playerStatsStash = world.GetStash<PlayerStatsComponent>();
            _healthStash = world.GetStash<HealthComponent>();
            _inputStash = world.GetStash<PlayerInputComponent>();
            _xpStash = world.GetStash<PlayerExperienceComponent>();
            _looterStash = world.GetStash<LooterComponent>();

            _viewStash = world.GetStash<ViewComponent>();
            _animatedCreatureStash = world.GetStash<AnimatedCreatureComponent>();
            _playerViewStash = world.GetStash<PlayerViewComponent>();
            _inventoryStash = world.GetStash<PlayerInventoryComponent>();
        }

        public GameObject Create(PlayerConfig config, Vector3 position)
        {
            if (config == null ||
                config.Prefab == null ||
                config.HitBox == null)
                return null;

            Entity entity = _world.CreateEntity();

            _creatureFactory.CreateCommonComponents(
                entity,
                config,
                position);

            CreatePlayerComponents(entity, config);

            GameObject playerObject = CreateView(entity, config, position);

            if (playerObject == null)
            {
                _world.RemoveEntity(entity);
                return null;
            }

            SetupHealthBar(playerObject, entity);

            _creatureFactory.CreateWeapons(entity, config);

            return playerObject;
        }

        private void SetupHealthBar(GameObject player, Entity entity)
        {
            HealthBar healthBar = player.GetComponentInChildren<HealthBar>();

            if (healthBar == null)
                throw new ArgumentNullException("Не найдена полоска здоровья для персонажа");

            healthBar.Setup(_healthStash.Get(entity));
        }

        private void CreatePlayerComponents(
            Entity entity,
            PlayerConfig config)
        {
            _playerTagStash.Set(entity, new PlayerTag());

            _playerStatsStash.Set(
                entity,
                new PlayerStatsComponent
                {
                    GatheringRadius = config.GatheringRadius,
                    EvasionChance = config.EvasionChance,
                });

            _inputStash.Set(entity, new PlayerInputComponent());

            _xpStash.Set(entity, new PlayerExperienceComponent
            {
                CurrentXP = new ReactiveProperty<int>(0),
                NextLevelXP = new ReactiveProperty<int>(
                    InitialFirstLevelUpXP),
                CurrentLevel = new ReactiveProperty<int>(1),
            });

            _looterStash.Set(entity, new LooterComponent
            {
                PickupRadius = config.GatheringRadius,
            });

            InitializeInventory(config, entity);
        }

        private void InitializeInventory(PlayerConfig config, Entity entity)
        {
            WeaponConfig[] weapons = config.WeaponConfig;
            Dictionary<string, int> initialWeapons = new Dictionary<string, int>();

            foreach (var weapon in weapons)
            {
                if (weapon == null)
                {
                    Debug.LogError("Player config contains an empty weapon reference.");
                    continue;
                }

                var initialWeapon = _weaponUpgradeConfigs.Find((item) => item.Type == weapon.Type);

                if (initialWeapon == null)
                {
                    Debug.LogError(
                        $"No base weapon upgrade config found for player weapon type {weapon.Type}. " +
                        "The player will still spawn, but this weapon will not be registered in the upgrade inventory.");
                    continue;
                }

                initialWeapons[initialWeapon.UpgradeId] = 1;
            }

            _inventoryStash.Set(entity, new PlayerInventoryComponent
            {
                ActiveWeapons = new ReactiveDictionary<string, int>(initialWeapons),
                ActiveTurrets = new ReactiveDictionary<string, int>(),
                ActiveSkills = new ReactiveDictionary<string, int>(),
                MaxTurrets = new ReactiveProperty<int>(config.MaxTurrets),
                MaxWeapons = new ReactiveProperty<int>(config.MaxWeapons),
                MaxSkills = new ReactiveProperty<int>(config.MaxSkills),
            });
        }

        private GameObject CreateView(Entity entity, PlayerConfig config, Vector3 position)
        {
            GameObject playerObject = UnityEngine.Object.Instantiate(config.Prefab);
            playerObject.transform.position = position;

            AnimatedCreature view =
                playerObject.GetComponent<AnimatedCreature>();

            if (view == null)
            {
                UnityEngine.Object.Destroy(playerObject);
                return null;
            }

            view.SetEntity(entity);

            _viewStash.Set(entity, new ViewComponent
            {
                View = view,
            });

            _animatedCreatureStash.Set(
                entity,
                new AnimatedCreatureComponent
                {
                    View = view,
                });

            _playerViewStash.Set(
                entity,
                new PlayerViewComponent
                {
                    View = view,
                });

            return playerObject;
        }
    }
}

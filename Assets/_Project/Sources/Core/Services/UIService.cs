using System;
using System.Collections.Generic;
using ECS.PlayerComponents;
using LootConfigs;
using UI;
using UnityEngine;
using Zenject;

namespace Core.Services
{
    public class UIService
    {
        private readonly Dictionary<Component, GameObject> _cachedWindows = new ();
        private readonly ChestScreen _chestScreenPrefab;
        private readonly Transform _chestScreenContainer;
        private DiContainer _container;
        private LevelUpScreen _levelUpScreenPrefab;
        private Transform _levelUpContainer;
        private LevelUpScreen _levelUpScreen;
        private ChestScreen _chestScreen;

        public UIService(
            LevelUpScreen levelUpScreenPrefab,
            Transform levelUpContainer,
            ChestScreen chestScreenPrefab,
            Transform chestScreenContainer,
            DiContainer container)
        {
            _levelUpScreenPrefab = levelUpScreenPrefab;
            _levelUpContainer = levelUpContainer;

            _chestScreenContainer = chestScreenContainer;
            _chestScreenPrefab = chestScreenPrefab;

            _container = container;
        }

        public bool IsLevelUpScreenOpen { get; private set; }
        public event Action LevelUpScreenClosed;

        public bool IsChestScreenOpen { get; private set; }

        public void ShowLevelUpScreen(PlayerInventoryComponent inventoryComponent, bool isLuckyStrike)
        {
            if (_levelUpScreen == null)
            {
                _levelUpScreen = _container.InstantiatePrefabForComponent<LevelUpScreen>(
                    _levelUpScreenPrefab, _levelUpContainer);
            }

            _levelUpScreen.Setup(inventoryComponent, isLuckyStrike);

            IsLevelUpScreenOpen = true;
        }

        public void HideLevelUpScreen()
        {
            if (!IsLevelUpScreenOpen)
                return;

            if (_levelUpScreen != null)
                _levelUpScreen.Close();

            IsLevelUpScreenOpen = false;
            LevelUpScreenClosed?.Invoke();
        }

        public void ShowChestScreen(float luck, LootChestDropItem config)
        {
            if (_chestScreen == null)
            {
                GameObject chestScreen = GetOrCreateWindow(_chestScreenPrefab, _chestScreenContainer);

                _chestScreen = chestScreen.GetComponent<ChestScreen>();
            }

            _chestScreen.Setup(luck, config);

            IsLevelUpScreenOpen = true;
        }

        public void HideChestScreen()
        {
            IsChestScreenOpen = false;
            _chestScreen.Close();
        }

        private GameObject GetOrCreateWindow(UIScreen prefab, Transform container)
        {
            if (_cachedWindows.TryGetValue(prefab, out GameObject activeWindow))
                return activeWindow;

            GameObject spawnedInstance = _container.InstantiatePrefab(prefab, container);

            _cachedWindows[prefab] = spawnedInstance;

            return spawnedInstance;
        }
    }
}

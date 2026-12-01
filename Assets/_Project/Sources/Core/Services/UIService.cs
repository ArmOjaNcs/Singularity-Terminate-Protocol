using System;
using ECS.PlayerComponents;
using UI;
using UnityEngine;
using Zenject;

namespace Core.Services
{
    public class UIService
    {
        private readonly DiContainer _container;
        private readonly LevelUpScreen _levelUpScreenPrefab;
        private readonly Transform _levelUpContainer;
        private LevelUpScreen _levelUpScreen;

        public UIService(
            Transform levelUpContainer,
            LevelUpScreen levelUpScreenPrefab,
            DiContainer container)
        {
            _levelUpScreenPrefab = levelUpScreenPrefab;
            _levelUpContainer = levelUpContainer;
            _container = container;
        }

        public bool IsLevelUpScreenOpen { get; private set; }
        public event Action LevelUpScreenClosed;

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
    }
}

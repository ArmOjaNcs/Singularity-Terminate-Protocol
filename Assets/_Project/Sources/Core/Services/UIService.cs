using System;
using Core.Game;
using ECS.PlayerComponents;
using LootConfigs;
using UI;
using UnityEngine;
using Zenject;

namespace Core.Services
{
    public class UIService
    {
        private readonly LevelUpScreen _levelUpScreenPrefab;
        private readonly Transform _levelUpContainer;
        private readonly ChestScreen _chestScreenPrefab;
        private readonly Transform _chestScreenContainer;
        private readonly DiContainer _container;
        private readonly BattlePause _battlePause;

        private LevelUpScreen _levelUpScreen;
        private ChestScreen _chestScreen;
        private UIScreen _activeBattleScreen;

        public UIService(
            LevelUpScreen levelUpScreenPrefab,
            Transform levelUpContainer,
            ChestScreen chestScreenPrefab,
            Transform chestScreenContainer,
            DiContainer container,
            BattlePause battlePause)
        {
            _levelUpScreenPrefab = levelUpScreenPrefab;
            _levelUpContainer = levelUpContainer;
            _chestScreenPrefab = chestScreenPrefab;
            _chestScreenContainer = chestScreenContainer;
            _container = container;
            _battlePause = battlePause;
        }

        public bool IsBattleScreenOpen => !ReferenceEquals(_activeBattleScreen, null);

        public bool TryShowLevelUpScreen(PlayerInventoryComponent inventoryComponent, bool isLuckyStrike)
        {
            return TryShowBattleScreen(ref _levelUpScreen, _levelUpScreenPrefab, _levelUpContainer, screen => screen.Setup(inventoryComponent, isLuckyStrike));
        }

        public void HideLevelUpScreen()
        {
            HideBattleScreen(_levelUpScreen);
        }

        public bool TryShowChestScreen(PlayerInventoryComponent inventoryComponent, float luck, LootChestDropItem config)
        {
            return TryShowBattleScreen(ref _chestScreen, _chestScreenPrefab, _chestScreenContainer, screen => screen.Setup(inventoryComponent, luck, config));
        }

        public void HideChestScreen()
        {
            HideBattleScreen(_chestScreen);
        }

        private bool TryShowBattleScreen<T>(ref T screen, T prefab, Transform container, Action<T> setup)
            where T : UIScreen
        {
            if (IsBattleScreenOpen || !_battlePause.TryPause())
                return false;

            try
            {
                if (screen == null)
                    screen = _container.InstantiatePrefabForComponent<T>(prefab, container);

                setup(screen);
                _activeBattleScreen = screen;
                return true;
            }
            catch
            {
                if (screen != null)
                    screen.gameObject.SetActive(false);

                _battlePause.Resume();
                throw;
            }
        }

        private void HideBattleScreen(UIScreen screen)
        {
            if (!IsBattleScreenOpen || !ReferenceEquals(_activeBattleScreen, screen))
                return;

            try
            {
                if (screen != null)
                    screen.Close();
            }
            finally
            {
                _activeBattleScreen = null;
                _battlePause.Resume();
            }
        }
    }
}

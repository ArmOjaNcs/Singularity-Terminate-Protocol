using Core.Services;
using UI;
using UnityEngine;
using Zenject;

namespace Core.Installers
{
    public class UIInstaller : MonoInstaller
    {
        [Header("Objects")]
        [SerializeField] private LevelBar _levelBar;
        [SerializeField] private EquipPanel _equipPanel;
        [SerializeField] private TimerPanel _timerPanel;
        [SerializeField] private AddChestDebugButton _addChestDebugButton;

        [Header("Prefabs")]
        [SerializeField] private LevelUpScreen _levelUpScreenPrefab;
        [SerializeField] private ChestScreen _chestPickupScreenPrefab;

        [Header("Containers")]
        [SerializeField] private Transform _levelUpContainer;
        [SerializeField] private Transform _chestPickupContainer;

        public override void InstallBindings()
        {
            BindInstances();

            Container.Bind<UIService>().AsSingle().WithArguments(_levelUpScreenPrefab, _levelUpContainer, _chestPickupScreenPrefab, _chestPickupContainer);
        }

        private void BindInstances()
        {
            Container.BindInstance(_levelBar).AsSingle();
            Container.BindInstance(_equipPanel).AsSingle();
            Container.BindInstance(_timerPanel).AsSingle();

            if (_addChestDebugButton != null)
                Container.BindInstance(_addChestDebugButton).AsSingle();
        }
    }
}

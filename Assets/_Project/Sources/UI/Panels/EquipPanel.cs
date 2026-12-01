using ECS.PlayerComponents;
using UniRx;
using UnityEngine;
using UpgradeConfigs;
using Zenject;
using Core.Services.Upgrade;

namespace UI
{
    public class EquipPanel : MonoBehaviour
    {
        [Inject] private UpgradeStorage _storage;

        [SerializeField] private EquipItemsPanel _weaponsPanel;
        [SerializeField] private EquipItemsPanel _itemsPanel;
        [SerializeField] private EquipItemsPanel _turretsPanel;

        private readonly CompositeDisposable _subscriptions = new CompositeDisposable();

        public void Setup(PlayerInventoryComponent inventory)
        {
            _subscriptions.Clear();
            InitializePanel(inventory);
            SubscribeOnInventoryChanges(inventory);
        }

        private void OnDestroy()
        {
            _subscriptions.Dispose();
        }

        public void UpdateItem(ExtendedUpgradeConfig upgrade)
        {
            switch (upgrade.UpgradeType)
            {
                case UpgradeType.Item:
                    _itemsPanel.UpdateItem(upgrade);
                    break;

                case UpgradeType.NewWeapon:
                    _weaponsPanel.UpdateItem(upgrade);
                    break;

                case UpgradeType.NewTurret:
                    _turretsPanel.UpdateItem(upgrade);
                    break;

                default:
                    Debug.LogWarning("Неизвестный тип апгрейда!", this);
                    break;
            }
        }

        private void InitializePanel(PlayerInventoryComponent inventory)
        {
            _weaponsPanel.UpdateCount(inventory.MaxWeapons.Value);
            _turretsPanel.UpdateCount(inventory.MaxTurrets.Value);
            _itemsPanel.UpdateCount(inventory.MaxSkills.Value);

            _weaponsPanel.ResetIcons();
            _turretsPanel.ResetIcons();
            _itemsPanel.ResetIcons();

            foreach (string upgradeId in inventory.ActiveWeapons.Keys)
                ShowInventoryItem(upgradeId);

            foreach (string upgradeId in inventory.ActiveTurrets.Keys)
                ShowInventoryItem(upgradeId);

            foreach (string upgradeId in inventory.ActiveSkills.Keys)
                ShowInventoryItem(upgradeId);
        }

        private void ShowInventoryItem(string upgradeId)
        {
            ExtendedUpgradeConfig config = _storage.GetConfig(upgradeId);
            if (config != null)
                UpdateItem(config);
        }

        private void OnSkillAdded(DictionaryAddEvent<string, int> upgrade)
        {
            if (upgrade.Value == 1)
                ShowInventoryItem(upgrade.Key);
        }

        private void OnEquipmentAdded(DictionaryAddEvent<string, int> upgrade)
        {
            ShowInventoryItem(upgrade.Key);
        }

        private void SubscribeOnInventoryChanges(PlayerInventoryComponent inventory)
        {
            inventory.MaxWeapons
                .Subscribe(amount => _weaponsPanel.UpdateCount(amount))
                .AddTo(_subscriptions);

            inventory.MaxTurrets
                .Subscribe(amount => _turretsPanel.UpdateCount(amount))
                .AddTo(_subscriptions);

            inventory.MaxSkills
                .Subscribe(amount => _itemsPanel.UpdateCount(amount))
                .AddTo(_subscriptions);

            inventory.ActiveSkills.ObserveAdd()
                .Subscribe(OnSkillAdded)
                .AddTo(_subscriptions);

            inventory.ActiveWeapons.ObserveAdd()
                .Subscribe(OnEquipmentAdded)
                .AddTo(_subscriptions);

            inventory.ActiveTurrets.ObserveAdd()
                .Subscribe(OnEquipmentAdded)
                .AddTo(_subscriptions);
        }
    }
}

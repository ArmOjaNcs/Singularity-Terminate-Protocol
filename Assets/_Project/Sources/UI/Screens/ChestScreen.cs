using System;
using System.Collections.Generic;
using Core.Services.Upgrade;
using ECS.PlayerComponents;
using LootConfigs;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace UI
{
    public class ChestScreen : UIScreen, IPointerClickHandler
    {
        [Inject] private UpgradeGenerator _generator;

        [SerializeField] private ChestOpeningAnimator _animator;

        private LootChestDropItem _config;
        private PlayerInventoryComponent _inventory;
        private GameObject _gameObject;
        private int _rewardCount = 1;
        private int _rewardCreditsAmount = 0;
        private Color _chestColor;

        public void Setup(PlayerInventoryComponent inventory, float luck, LootChestDropItem config)
        {
            _config = config;
            _inventory = inventory;
            _gameObject = gameObject;

            _gameObject.SetActive(true);
            GenerateRewards(luck);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _animator.StopAnimation();
        }

        public override void Close()
        {
            _gameObject.SetActive(false);
        }

        private void GenerateRewards(float luck)
        {
            float effectiveLuck = Mathf.Max(0f, luck);
            ChestTypeConfig selectedChest = SelectChestConfig(_config.RarityConfigs, effectiveLuck);

            if (selectedChest == null)
                throw new ArgumentNullException("Не найден конфиг сундука");

            _rewardCount = selectedChest.UpgradesCount;
            _rewardCreditsAmount = UnityEngine.Random.Range(selectedChest.MinCredits, selectedChest.MaxCredits + 1);
            _chestColor = selectedChest.Color;

            var upgradeStates = _generator.GetChestUpgrades(_inventory, _rewardCount);

            _animator.PlaySequence(_config.Frames, _rewardCreditsAmount, upgradeStates, _chestColor);
        }

        private ChestTypeConfig SelectChestConfig(List<ChestTypeConfig> rarityConfigs, float luck)
        {
            if (rarityConfigs == null || rarityConfigs.Count == 0)
                return null;

            float totalWeight = 0f;

            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                totalWeight += CalculateWeight(rarityConfigs[i], luck);
            }

            if (totalWeight <= 0f)
                return rarityConfigs[0];

            float randomValue = UnityEngine.Random.Range(0f, totalWeight);
            float currentSum = 0f;

            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                float weight = CalculateWeight(rarityConfigs[i], luck);
                if (weight <= 0f)
                    continue;

                currentSum += weight;

                if (randomValue < currentSum)
                    return rarityConfigs[i];
            }

            return rarityConfigs.Find(chest => chest.Type == ChestTypes.Legendary) ?? null;
        }

        private float CalculateWeight(ChestTypeConfig config, float luck)
        {
            float weight = config.DropChance * (1f + (luck * config.LuckImpact));
            return Mathf.Max(0f, weight);
        }
    }
}
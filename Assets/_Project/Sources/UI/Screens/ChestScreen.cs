using System.Collections.Generic;
using LootConfigs;
using UnityEngine;

namespace UI
{
    public class ChestScreen : UIScreen
    {
        [SerializeField] private ChestOpeningAnimator _animator;

        private LootChestDropItem _config;
        private GameObject _gameObject;
        private int _rewardCount = 1;
        private int _rewardCreditsAmount = 0;

        public void Setup(float luck, LootChestDropItem config)
        {
            _config = config;
            _gameObject = gameObject;

            _gameObject.SetActive(true);
            GenerateRewards(luck);
            _animator.PlaySequence(config.Frames, _rewardCreditsAmount, _rewardCount);
        }

        public override void Close()
        {
            _gameObject.SetActive(false);
        }

        private void GenerateRewards(float luck)
        {
            float luckBonus = Mathf.Max(0f, luck - 1f);
            float totalWeight = 0f;
            List<ChestTypeConfig> rarityConfigs = _config.RarityConfigs;

            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                float effectiveWeight = rarityConfigs[i].DropChance * (1f + (luckBonus * rarityConfigs[i].LuckImpact));
                totalWeight += effectiveWeight;
            }

            float randomValue = UnityEngine.Random.Range(0f, totalWeight);
            float currentSum = 0f;

            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                ChestTypeConfig chestConfig = rarityConfigs[i];
                float effectiveWeight = rarityConfigs[i].DropChance * (1f + (luckBonus * rarityConfigs[i].LuckImpact));
                currentSum += effectiveWeight;

                if (randomValue <= currentSum)
                {
                    _rewardCount = chestConfig.UpgradesCount;
                    _rewardCreditsAmount = UnityEngine.Random.Range(chestConfig.MinCredits, chestConfig.MaxCredits + 1);
                    return;
                }
            }

            ChestTypeConfig legendaryChestConfig = rarityConfigs[rarityConfigs.Count - 1];

            _rewardCount = legendaryChestConfig.UpgradesCount;
            _rewardCreditsAmount = UnityEngine.Random.Range(legendaryChestConfig.MinCredits, legendaryChestConfig.MaxCredits + 1);
        }
    }
}
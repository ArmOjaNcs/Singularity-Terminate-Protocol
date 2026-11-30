using System.Collections.Generic;
using UnityEngine;

namespace LootConfigs
{
    [CreateAssetMenu(fileName = "LootChestDropItem", menuName = "Game/Loot/Loot Chest Drop Item")]
    public class LootChestDropItem : LootDropItem
    {
        [Header("Настройки редкостей сундука")]
        [SerializeField] private List<ChestTypeConfig> _rarityConfigs;

        [Header("Кадры анимации")]
        [SerializeField] private Sprite[] _frames;

        public List<ChestTypeConfig> RarityConfigs => _rarityConfigs;

        public Sprite[] Frames => _frames;
    }
}
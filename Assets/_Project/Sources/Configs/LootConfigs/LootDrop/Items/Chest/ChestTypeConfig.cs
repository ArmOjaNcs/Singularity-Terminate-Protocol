using System;
using UnityEngine;

namespace LootConfigs
{
    [Serializable]
    public class ChestTypeConfig
    {
        public ChestTypes Type;
        public Color Color;

        [Tooltip("Шанс выпадения (например: Редкий = 70, Эпический = 25, Легендарный = 5)")]
        [Min(1)] public int DropChance;

        [Tooltip("Насколько сильно стат Удачи влияет на этот тип сундука")]
        [Min(0f)] public float LuckImpact;

        [Header("Награды")]
        [Min(1)] public int MinCredits;
        [Min(1)] public int MaxCredits;
        [Min(1)] public int UpgradesCount;
    }
}
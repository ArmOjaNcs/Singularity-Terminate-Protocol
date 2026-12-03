using Gameplay.View;
using UnityEngine;

namespace LootConfigs
{
    public abstract class LootDropItem : ScriptableObject
    {
        public string Id;

        public ItemTypes Type;

        public EntityView Prefab;
        public int PoolCapacity;
    }
}
using Gameplay.View;
using UnityEngine;

namespace LootConfigs
{
    [CreateAssetMenu(fileName = "LootDropItem", menuName = "Game/Loot/Loot Drop Item")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class LootDropItem : ScriptableObject
    {
        public string Id;

        public ItemTypes Type;

        public EntityView Prefab;
        public int PoolCapacity;
    }
}

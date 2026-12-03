using UnityEngine;

namespace LootConfigs
{
    [CreateAssetMenu(fileName = "LootAddValueItem", menuName = "Game/Loot/Loot Add Value Item")]
    public class LootAddValueItem : LootDropItem
    {
        public int Amount;
    }
}
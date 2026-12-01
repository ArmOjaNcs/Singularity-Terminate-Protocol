using System.Collections.Generic;
using LootConfigs;
using UnityEngine;

namespace LootConfigs
{
    [CreateAssetMenu(fileName = "LootDatabase", menuName = "Game/Loot/Loot Database")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class LootDatabase : ScriptableObject
    {
        public List<LootDropItem> LootItems;
    }
}

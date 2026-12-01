using System.Collections.Generic;
using ECS.CommonComponents;

namespace LootConfigs
{
    [System.Serializable]
    public struct LootTableEntry
    {
        public CreatureType EnemyType;
        public List<PossibleDropsEntry> Drops;
    }
}
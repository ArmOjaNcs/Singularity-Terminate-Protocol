using ECS.CommonComponents;

namespace EnemyConfigs
{
    [System.Serializable]
    public class EnemySpawnConfig
    {
        public CreatureType EnemyType;
        public int Count;
        public float SpawnTime;
    }
}
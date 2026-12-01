using System.Collections.Generic;
using EnemyConfigs;

namespace ECS.EnemySystems
{
    internal sealed class WaveRuntime
    {
        public readonly EnemyWaveSpawnConfig Config;
        public readonly List<EnemySpawnRuntime> Enemies = new List<EnemySpawnRuntime>();

        public WaveRuntime(EnemyWaveSpawnConfig config)
        {
            Config = config;
        }
    }
}

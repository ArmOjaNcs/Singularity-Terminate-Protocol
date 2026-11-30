using Configs;
using ECS.EnemyComponents;
using UnityEngine;

namespace EnemyConfigs
{
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Game/Enemy/Enemy Config")]
    public class EnemyConfig : CreatureConfig
    {
        public int PoolCapacity;
        public MovePolicyType MovePolicy;
        public AttackPolicyType AttackPolicy;
        [Min(0f)] public float PreferredAttackDistance;
        [Header("Death Time Scale")]
        [Min(0.01f)] public float DeathTimeScale = 1f;
        [Min(0f)] public float DeathTimeScaleDuration;
    }
}

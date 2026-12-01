using UnityEngine;
using WeaponConfigs;
using ECS.CommonComponents;

namespace Configs
{
    public class CreatureConfig : ColliderEntityConfig
    {
        public CreatureType CreatureType;
        public string Id;
        public string Name;
        public GameObject Prefab;
        public BaseStats Stats;
        public WeaponConfig[] WeaponConfig;
    }
}
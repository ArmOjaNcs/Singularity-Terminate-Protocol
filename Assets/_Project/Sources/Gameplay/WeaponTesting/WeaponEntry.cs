using System.Collections.Generic;
using ECS.AttackComponents;
using EffectComponents;
using Scellecs.Morpeh;
using WeaponConfigs;

namespace Gameplay.WeaponTesting
{
    internal sealed class WeaponEntry
    {
        public WeaponConfig Config;
        public Entity Entity;
        public AttackComponent InitialAttack;
        public SwordAttackComponent InitialSwordAttack;
        public int InitialHitsPerEmpWave;
        public List<IEffectRuntime> InitialEffects;
        public AttackTargetType[] EnabledTargetTypes;
        public bool Enabled;
    }
}

using Scellecs.Morpeh;

namespace ECS.EnemyComponents
{
    internal struct EnemyDeathTimeScaleComponent : IComponent
    {
        public float Multiplier;
        public float RealSeconds;
    }
}

using ECS.CommonComponents;
using EffectComponents;

namespace ECS.EffectComponents
{
    public sealed class FrostEffectRuntime : IEffectRuntime
    {
        public EffectType Type => EffectType.Frost;

        public int MaxStacks;
        public float SlowPercentPerStack;
        public float Duration;
    }
}

using ECS.CommonComponents;

namespace EffectComponents
{
    public class TraumaEffectRuntime : IEffectRuntime
    {
        public EffectType Type => EffectType.Trauma;

        public float Duration;
        public float MovementSlowPercent;
        public float AttackDamageReductionPercent;
    }
}

using UnityEngine;

namespace EffectConfigs
{
    [CreateAssetMenu(fileName = "FrostEffect", menuName = "Game/Effects/Frost Config")]
    public sealed class FrostEffectConfig : EffectConfig
    {
        [Min(1)] public int MaxStacks = 5;
        [Range(0f, 100f)] public float SlowPercentPerStack = 15f;
        [Min(0f)] public float Duration = 3f;
    }
}

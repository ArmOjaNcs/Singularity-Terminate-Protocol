using Scellecs.Morpeh;
using UniRx;

namespace ECS.BattleComponents
{
    [System.Serializable]
    public struct BattleTimerComponent : IComponent
    {
        public FloatReactiveProperty CurrentTime;

        public float MaxTime;
    }
}

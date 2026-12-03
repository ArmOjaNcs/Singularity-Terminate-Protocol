using Scellecs.Morpeh;
using UniRx;

namespace ECS.CommonComponents
{
    [System.Serializable]
    public struct HealthComponent : IComponent
    {
        public ReactiveProperty<float> Current;
        public ReactiveProperty<float> Max;
    }
}
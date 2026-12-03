using ECS.CommonComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.PlayerSystems
{
    public sealed class PlayerHealingSystem : ISystem
    {
        private Filter _filter;
        private Stash<HealthComponent> _healthStash;
        private Stash<AddHealthEvent> _addHealthStash;

        public World World { get; set; }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<AddHealthEvent>()
                .Build();

            _healthStash = World.GetStash<HealthComponent>();
            _addHealthStash = World.GetStash<AddHealthEvent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var entity in _filter)
            {
                ref var addHealthEvent = ref _addHealthStash.Get(entity);

                int addHealthAmount = addHealthEvent.Amount;
                Entity looter = addHealthEvent.LooterEntity;

                if (World.IsDisposed(looter))
                    continue;

                if (_healthStash.Has(looter))
                {
                    ref HealthComponent health = ref _healthStash.Get(looter);

                    float newHealthValue = Mathf.Min(health.Max.Value, health.Current.Value + addHealthAmount);

                    health.Current.Value = newHealthValue;

                    _addHealthStash.Remove(entity);
                }
            }
        }

        public void Dispose()
        {
        }
    }
}

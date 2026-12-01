using System;
using Scellecs.Morpeh;
using UniRx;
using UnityEngine;
using ECS.BattleComponents;

namespace ECS.BattleSystems
{
    public sealed class BattleTimerSystem : ISystem
    {
        private Filter _filter;
        private Stash<BattleTimerComponent> _battleTimerStash;
        private readonly float _maxTime;
        private readonly Action<IObservable<float>> _bindCurrentTime;

        public BattleTimerSystem(float maxTime, Action<IObservable<float>> bindCurrentTime)
        {
            _maxTime = maxTime;
            _bindCurrentTime = bindCurrentTime;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _filter = World.Filter.With<BattleTimerComponent>().Build();
            _battleTimerStash = World.GetStash<BattleTimerComponent>();

            if (_filter.IsEmpty())
            {
                var currentTime = new FloatReactiveProperty(0f);
                _battleTimerStash.Set(World.CreateEntity(), new BattleTimerComponent
                {
                    CurrentTime = currentTime,
                    MaxTime = _maxTime,
                });

                _bindCurrentTime(currentTime);
                return;
            }

            foreach (Entity entity in _filter)
            {
                _bindCurrentTime(_battleTimerStash.Get(entity).CurrentTime);
                break;
            }
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var entity in _filter)
            {
                ref var timer = ref _battleTimerStash.Get(entity);

                if (timer.CurrentTime.Value >= timer.MaxTime)
                    continue;

                timer.CurrentTime.Value = Mathf.Min(timer.CurrentTime.Value + deltaTime, timer.MaxTime);
            }
        }

        public void Dispose()
        {
        }
    }
}

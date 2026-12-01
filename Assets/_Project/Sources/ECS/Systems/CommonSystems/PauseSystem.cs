using ECS.CommonComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.CommonSystems
{
    public sealed class PauseSystem : ISystem
    {
        private Filter _filter;
        private Stash<PauseEvent> _pauseStash;

        public World World { get; set; }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<PauseEvent>()
                .Build();

            _pauseStash = World.GetStash<PauseEvent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (Entity entity in _filter)
            {
                ref var pause = ref _pauseStash.Get(entity);

                if (pause.IsActive)
                    Time.timeScale = 0f;
                else
                    Time.timeScale = 1f;

                World.RemoveEntity(entity);
            }
        }

        public void Dispose()
        {
        }
    }
}
using ECS.DebugComponents;
using ECS.PlayerComponents;
using ECS.PlayerSystems;
using Scellecs.Morpeh;

namespace ECS.DebugSystems
{
    public sealed class DebugLevelUpSystem : ISystem
    {
        private Filter _filter;
        private Stash<DebugLevelUpRequest> _requestStash;
        private Stash<PlayerExperienceComponent> _levelStash;
        private Stash<AddExperienceEvent> _addXpStash;

        public World World { get; set; }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<PlayerTag>()
                .With<PlayerExperienceComponent>()
                .With<DebugLevelUpRequest>()
                .Build();

            _requestStash = World.GetStash<DebugLevelUpRequest>();
            _levelStash = World.GetStash<PlayerExperienceComponent>();
            _addXpStash = World.GetStash<AddExperienceEvent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var entity in _filter)
            {
                ref var request = ref _requestStash.Get(entity);
                ref var level = ref _levelStash.Get(entity);

                int expToNextLevel = level.NextLevelXP.Value - level.CurrentXP.Value;
                Entity addExperienceEntity = World.CreateEntity();

                _addXpStash.Set(addExperienceEntity, new AddExperienceEvent
                {
                    Amount = expToNextLevel,
                    LooterEntity = entity,
                });

                _requestStash.Remove(entity);
            }
        }

        public void Dispose()
        {
        }
    }
}
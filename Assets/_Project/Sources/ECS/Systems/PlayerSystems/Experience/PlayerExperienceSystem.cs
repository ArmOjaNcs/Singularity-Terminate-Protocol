using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.PlayerSystems
{
    public sealed class PlayerExperienceSystem : ISystem
    {
        private const float LevelExperienceGrowth = 1.2f;

        private Filter _filter;
        private Stash<PlayerExperienceComponent> _experienceStash;
        private Stash<AddExperienceEvent> _addExperienceStash;
        private Stash<LevelUpEvent> _levelUpStash;

        public World World { get; set; }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<AddExperienceEvent>()
                .Build();

            _experienceStash = World.GetStash<PlayerExperienceComponent>();
            _addExperienceStash = World.GetStash<AddExperienceEvent>();
            _levelUpStash = World.GetStash<LevelUpEvent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var entity in _filter)
            {
                ref var addExperienceEvent = ref _addExperienceStash.Get(entity);

                int addXp = addExperienceEvent.Amount;
                Entity looter = addExperienceEvent.LooterEntity;

                if (World.IsDisposed(looter))
                    continue;

                if (_experienceStash.Has(looter))
                {
                    ref PlayerExperienceComponent experience = ref _experienceStash.Get(looter);

                    experience.CurrentXP.Value += addXp;

                    while (experience.NextLevelXP.Value > 0 &&
                           experience.CurrentXP.Value >= experience.NextLevelXP.Value)
                    {
                        experience.CurrentXP.Value -= experience.NextLevelXP.Value;
                        experience.NextLevelXP.Value = Mathf.RoundToInt(
                            experience.NextLevelXP.Value * LevelExperienceGrowth);
                        experience.CurrentLevel.Value++;

                        _levelUpStash.Set(World.CreateEntity(), new LevelUpEvent
                        {
                            NewLevel = experience.CurrentLevel.Value,
                            Owner = looter,
                        });
                    }

                    _addExperienceStash.Remove(entity);
                }
            }
        }

        public void Dispose()
        {
        }
    }
}

using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public sealed class LevelUpSystem : ISystem
    {
        private readonly UIService _uiService;

        private Filter _filter;
        private Stash<LevelUpEvent> _levelUpStash;
        private Stash<PlayerInventoryComponent> _inventoryStash;
        private Stash<StatsComponent> _statsStash;

        public LevelUpSystem(UIService uiService)
        {
            _uiService = uiService;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _levelUpStash = World.GetStash<LevelUpEvent>();
            _inventoryStash = World.GetStash<PlayerInventoryComponent>();
            _statsStash = World.GetStash<StatsComponent>();

            _filter = World.Filter
                .With<LevelUpEvent>()
                .Build();
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsBattleScreenOpen)
                return;

            foreach (var entity in _filter)
            {
                ref var levelUp = ref _levelUpStash.Get(entity);
                ref var inventory = ref _inventoryStash.Get(levelUp.Owner);
                ref var stats = ref _statsStash.Get(levelUp.Owner);

                bool isLuckyStrike = UnityEngine.Random.value <= stats.Luck / 100f;
                if (_uiService.TryShowLevelUpScreen(inventory, isLuckyStrike))
                    World.RemoveEntity(entity);

                break;
            }
        }

        public void Dispose()
        {
        }
    }
}

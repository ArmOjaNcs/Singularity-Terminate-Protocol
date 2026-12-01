using Configs;
using Core.Game;
using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public sealed class LevelUpSystem : ISystem
    {
        private readonly UIService _uiService;
        private readonly BattleTime _battleTime;

        private Filter _filter;
        private Stash<LevelUpEvent> _levelUpStash;
        private Stash<PlayerInventoryComponent> _inventoryStash;
        private Stash<StatsComponent> _stats;
        private bool _isPausedByMe;

        public LevelUpSystem(UIService uiService, BattleTime battleTime)
        {
            _uiService = uiService;
            _battleTime = battleTime;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _levelUpStash = World.GetStash<LevelUpEvent>();
            _inventoryStash = World.GetStash<PlayerInventoryComponent>();
            _stats = World.GetStash<StatsComponent>();

            _filter = World.Filter
                .With<LevelUpEvent>()
                .Build();
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsLevelUpScreenOpen)
                return;

            if (_filter.IsEmpty())
            {
                if (_isPausedByMe)
                {
                    _battleTime.SetPaused(false);
                    _isPausedByMe = false;
                }

                return;
            }

            foreach (var entity in _filter)
            {
                ref var levelUp = ref _levelUpStash.Get(entity);
                ref var inventory = ref _inventoryStash.Get(levelUp.Owner);
                ref var stats = ref _stats.Get(levelUp.Owner);

                _battleTime.SetPaused(true);
                _isPausedByMe = true;

                bool isLuckyStrike = UnityEngine.Random.value <= stats.Luck / 100f;

                _uiService.ShowLevelUpScreen(inventory, isLuckyStrike);
                World.RemoveEntity(entity);

                break;
            }
        }

        public void Dispose()
        {
        }
    }
}

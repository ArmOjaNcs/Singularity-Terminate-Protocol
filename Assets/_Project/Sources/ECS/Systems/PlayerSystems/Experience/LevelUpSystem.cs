using Core.Game;
using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public sealed class LevelUpSystem : ISystem
    {
        private Filter _filter;
        private Stash<LevelUpEvent> _levelUpStash;
        private Stash<PlayerInventoryComponent> _inventoryStash;
        private Stash<StatsComponent> _stats;
        private readonly UIService _uiService;
        private readonly BattlePause _battlePause;
        private bool _pausedForLevelUp;

        public LevelUpSystem(UIService uiService, BattlePause battlePause)
        {
            _uiService = uiService;
            _battlePause = battlePause;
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

            _uiService.LevelUpScreenClosed += OnLevelUpScreenClosed;
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsLevelUpScreenOpen)
                return;

            foreach (var entity in _filter)
            {
                ref var levelUp = ref _levelUpStash.Get(entity);
                ref var inventory = ref _inventoryStash.Get(levelUp.Owner);
                ref var stats = ref _stats.Get(levelUp.Owner);

                bool isLuckyStrike = UnityEngine.Random.value <= stats.Luck / 100f;

                _uiService.ShowLevelUpScreen(inventory, isLuckyStrike);
                World.RemoveEntity(entity);
                _pausedForLevelUp = _battlePause.TryPause();

                break;
            }
        }

        public void Dispose()
        {
            _uiService.LevelUpScreenClosed -= OnLevelUpScreenClosed;
        }

        private void OnLevelUpScreenClosed()
        {
            if (!_pausedForLevelUp)
                return;

            _pausedForLevelUp = false;
            _battlePause.Resume();
        }
    }
}

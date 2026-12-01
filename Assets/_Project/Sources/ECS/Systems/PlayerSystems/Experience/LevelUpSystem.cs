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
        private Stash<StatsComponent> _statsStash;
        private Stash<PauseEvent> _pauseStash;
        private bool _isPausedByMe;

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
            _statsStash = World.GetStash<StatsComponent>();
            _pauseStash = World.GetStash<PauseEvent>();

            _filter = World.Filter
                .With<LevelUpEvent>()
                .Build();

            _uiService.LevelUpScreenClosed += OnLevelUpScreenClosed;
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsLevelUpScreenOpen)
                return;

            if (_filter.IsEmpty())
            {
                if (_isPausedByMe)
                    SetPause(false);

                return;
            }

            foreach (var entity in _filter)
            {
                ref var levelUp = ref _levelUpStash.Get(entity);
                ref var inventory = ref _inventoryStash.Get(levelUp.Owner);
                ref var stats = ref _statsStash.Get(levelUp.Owner);

                SetPause(true);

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

        private void SetPause(bool value)
        {
            Entity pauseEntity = World.CreateEntity();

            _pauseStash.Set(pauseEntity, new PauseEvent
            {
                IsActive = value,
            });

            _battleTime.SetPaused(value);
            _isPausedByMe = value;
        }
    }
}

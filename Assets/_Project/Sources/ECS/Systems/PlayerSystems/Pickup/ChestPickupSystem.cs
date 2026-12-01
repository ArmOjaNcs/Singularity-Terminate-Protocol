using Core.Game;
using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public sealed class ChestPickupSystem : ISystem
    {
        private readonly UIService _uiService;
        private readonly BattlePause _battlePause;

        private Filter _filter;
        private Stash<ChestPickupEvent> _chestPickupStash;
        private Stash<StatsComponent> _statsStash;
        private Stash<PauseEvent> _pauseStash;
        private bool _isPausedByMe;

        public ChestPickupSystem(UIService uiService, BattlePause battlePause)
        {
            _uiService = uiService;
            _battlePause = battlePause;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _chestPickupStash = World.GetStash<ChestPickupEvent>();
            _statsStash = World.GetStash<StatsComponent>();
            _pauseStash = World.GetStash<PauseEvent>();

            _filter = World.Filter
                .With<ChestPickupEvent>()
                .Build();
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsChestScreenOpen)
                return;

            if (_filter.IsEmpty())
            {
                if (_isPausedByMe)
                    SetPause(false);

                return;
            }

            foreach (var entity in _filter)
            {
                ref var chestPickup = ref _chestPickupStash.Get(entity);
                ref var stats = ref _statsStash.Get(chestPickup.Owner);

                SetPause(true);

                _uiService.ShowChestScreen(stats.Luck, chestPickup.Config);
                World.RemoveEntity(entity);

                break;
            }
        }

        public void Dispose()
        {
        }

        private void SetPause(bool value)
        {
            Entity pauseEntity = World.CreateEntity();

            _pauseStash.Set(pauseEntity, new PauseEvent
            {
                IsActive = value,
            });

            if (value)
                _battlePause.TryPause();
            else
                _battlePause.Resume();

            _isPausedByMe = value;
        }
    }
}
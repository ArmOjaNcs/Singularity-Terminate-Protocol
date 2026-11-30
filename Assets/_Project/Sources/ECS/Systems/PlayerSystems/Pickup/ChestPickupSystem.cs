using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.PlayerSystems
{
    public sealed class ChestPickupSystem : ISystem
    {
        private Filter _filter;
        private Stash<ChestPickupEvent> _chestPickupStash;
        private Stash<StatsComponent> _stats;
        private UIService _uiService;
        private bool _isPausedByMe;

        public ChestPickupSystem(UIService uiService)
        {
            _uiService = uiService;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _chestPickupStash = World.GetStash<ChestPickupEvent>();
            _stats = World.GetStash<StatsComponent>();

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
                {
                    // use Pause System
                    Time.timeScale = 1f;
                    _isPausedByMe = false;
                }

                return;
            }

            foreach (var entity in _filter)
            {
                ref var chestPickup = ref _chestPickupStash.Get(entity);
                ref var stats = ref _stats.Get(chestPickup.Owner);

                // Pause
                Time.timeScale = 0f;
                _isPausedByMe = true;

                _uiService.ShowChestScreen(stats.Luck, chestPickup.Config);
                World.RemoveEntity(entity);

                break;
            }
        }

        public void Dispose()
        {
        }
    }
}
using Core.Services;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public sealed class ChestPickupSystem : ISystem
    {
        private readonly UIService _uiService;

        private Filter _filter;
        private Stash<ChestPickupEvent> _chestPickupStash;
        private Stash<StatsComponent> _statsStash;
        private Stash<PlayerInventoryComponent> _inventoryStash;

        public ChestPickupSystem(UIService uiService)
        {
            _uiService = uiService;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _chestPickupStash = World.GetStash<ChestPickupEvent>();
            _statsStash = World.GetStash<StatsComponent>();
            _inventoryStash = World.GetStash<PlayerInventoryComponent>();

            _filter = World.Filter
                .With<ChestPickupEvent>()
                .Build();
        }

        public void OnUpdate(float deltaTime)
        {
            if (_uiService.IsBattleScreenOpen)
                return;

            foreach (var entity in _filter)
            {
                ref var chestPickup = ref _chestPickupStash.Get(entity);
                ref var stats = ref _statsStash.Get(chestPickup.Owner);
                ref var inventory = ref _inventoryStash.Get(chestPickup.Owner);

                if (_uiService.TryShowChestScreen(inventory, stats.Luck, chestPickup.Config))
                    World.RemoveEntity(entity);

                break;
            }
        }

        public void Dispose()
        {
        }
    }
}

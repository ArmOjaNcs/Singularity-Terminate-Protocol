using LootConfigs;
using Scellecs.Morpeh;

namespace ECS.PlayerComponents
{
    public struct ItemPickupComponent : IComponent
    {
        public LootDropItem Config;
        public bool IsPickedUp;
    }
}
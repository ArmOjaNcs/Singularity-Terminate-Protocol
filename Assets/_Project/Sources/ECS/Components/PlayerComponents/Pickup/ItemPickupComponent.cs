using Scellecs.Morpeh;
using LootConfigs;

namespace ECS.PlayerComponents
{
    public struct ItemPickupComponent : IComponent
    {
        public string Id;
        public ItemTypes Type;
        public bool IsPickedUp;
    }
}

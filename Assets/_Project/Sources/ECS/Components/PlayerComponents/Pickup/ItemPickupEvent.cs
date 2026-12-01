using Scellecs.Morpeh;

namespace ECS.PlayerComponents
{
    public struct ItemPickupEvent : IComponent
    {
        public Entity LooterEntity;
        public ItemTypes ItemType;
    }
}
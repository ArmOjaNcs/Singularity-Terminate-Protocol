using Scellecs.Morpeh;

public struct ItemPickupEvent : IComponent
{
    public Entity LooterEntity;
    public ItemTypes ItemType;
}
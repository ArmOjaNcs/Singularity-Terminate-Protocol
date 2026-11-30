using LootConfigs;
using Scellecs.Morpeh;

public struct ItemPickupComponent : IComponent
{
    public LootDropItem Config;
    public bool IsPickedUp;
}
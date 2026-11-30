using LootConfigs;
using Scellecs.Morpeh;

namespace ECS.PlayerComponents
{
    [System.Serializable]
    public struct ChestPickupEvent : IComponent
    {
        public Entity Owner;
        public LootChestDropItem Config;
    }
}
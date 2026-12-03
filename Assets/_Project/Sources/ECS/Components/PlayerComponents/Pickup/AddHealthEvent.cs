using Scellecs.Morpeh;

namespace ECS.PlayerSystems
{
    public struct AddHealthEvent : IComponent
    {
        public int Amount;
        public Entity LooterEntity;
    }
}
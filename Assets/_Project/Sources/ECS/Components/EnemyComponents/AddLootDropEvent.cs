using Scellecs.Morpeh;
using UnityEngine;
using ECS.CommonComponents;

namespace ECS.EnemyComponents
{
    public struct AddLootDropEvent : IComponent
    {
        public Vector3 Position;
        public CreatureType CreatureType;
    }
}
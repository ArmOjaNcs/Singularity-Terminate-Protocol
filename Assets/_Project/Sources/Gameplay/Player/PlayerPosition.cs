using ECS.CommonComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace Gameplay.Player
{
    internal static class PlayerPosition
    {
        public static bool TryGetFirst(Filter players, Stash<PositionComponent> positions, out Vector3 position)
        {
            foreach (Entity player in players)
            {
                position = positions.Get(player).Position;
                return true;
            }

            position = Vector3.zero;
            return false;
        }
    }
}

using UnityEngine;
using Zenject;

namespace UI
{
    internal static class UpgradeItemFactory
    {
        public static UpgradeItem Create(DiContainer container, UpgradeItem prefab, Transform parent, UpgradeState state)
        {
            UpgradeItem card = container.InstantiatePrefabForComponent<UpgradeItem>(prefab, parent);
            card.Setup(state);
            return card;
        }
    }
}

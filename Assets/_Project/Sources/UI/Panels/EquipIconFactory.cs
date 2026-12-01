using UnityEngine;

namespace UI
{
    internal static class EquipIconFactory
    {
        public static EquipIcon Create(EquipIcon prefab, Transform parent)
        {
            EquipIcon icon = Object.Instantiate(prefab, parent);
            icon.Setup();
            return icon;
        }
    }
}

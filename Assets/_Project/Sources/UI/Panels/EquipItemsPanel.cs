using System.Collections.Generic;
using UnityEngine;
using UpgradeConfigs;

namespace UI
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class EquipItemsPanel : MonoBehaviour
    {
        [SerializeField] private EquipIcon _iconPrefab;

        private readonly List<EquipIcon> _items = new List<EquipIcon>();

        public void UpdateCount(int amount)
        {
            if (_items.Count == 0)
            {
                for (int i = 0; i < amount; i++)
                {
                    _items.Add(EquipIconFactory.Create(_iconPrefab, transform));
                }
            }
        }

        public void UpdateItem(ExtendedUpgradeConfig config)
        {
            foreach (EquipIcon icon in _items)
            {
                if (icon.IsEmpty)
                {
                    icon.FillIcon(config.Icon);
                    break;
                }
            }
        }

        public void ResetIcons()
        {
            foreach (EquipIcon icon in _items)
                icon.Setup();
        }
    }
}

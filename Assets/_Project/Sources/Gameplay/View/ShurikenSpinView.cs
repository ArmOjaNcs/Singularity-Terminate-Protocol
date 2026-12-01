using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.View
{
    public sealed class ShurikenSpinView : ProjectileView
    {
        [SerializeField] private SortingGroup _sortingGroup;

        public override void SetVisualEnabled(bool value)
        {
            if (Animator.gameObject.activeSelf != value)
                Animator.gameObject.SetActive(value);
        }

        public override void SetSortingOrder(int sortingOrder)
        {
            _sortingGroup.sortingOrder = sortingOrder;
        }
    }
}

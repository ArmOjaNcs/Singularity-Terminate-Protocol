using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.View
{
    public sealed class FrostProjectileView : ProjectileView
    {
        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private SpriteRenderer _mist;
        [SerializeField] private SpriteRenderer _trail;

        public override void SetVisualEnabled(bool value)
        {
            base.SetVisualEnabled(value);
            _mist.enabled = value;
            _trail.enabled = value;
        }

        public override void SetSortingOrder(int sortingOrder)
        {
            _sortingGroup.sortingOrder = sortingOrder;
        }
    }
}

using UnityEngine;

namespace Gameplay.View
{
    public sealed class SwordThrustView : ProjectileView
    {
        private static readonly int ThrustProgress = Animator.StringToHash("ThrustProgress");

        [SerializeField] private SpriteRenderer _idleLight;
        [SerializeField] private SpriteRenderer _airCut;
        [SerializeField] private Animator _airCutAnimator;

        private void OnEnable()
        {
            _airCut.enabled = false;
        }

        public void SetThrustProgress(float progress)
        {
            _airCut.enabled = Renderer.enabled && progress > 0f && progress < 1f;
            _airCutAnimator.SetFloat(ThrustProgress, progress);
        }

        public override void SetVisualEnabled(bool value)
        {
            base.SetVisualEnabled(value);
            _idleLight.enabled = value;
            if (!value)
                SetThrustProgress(0f);
        }

        private protected override void OnDisable()
        {
            base.OnDisable();
            _airCut.enabled = false;
        }

        public override void SetSortingOrder(int sortingOrder)
        {
            base.SetSortingOrder(sortingOrder);
            _idleLight.sortingOrder = sortingOrder + 1;
            _airCut.sortingOrder = sortingOrder - 1;
        }
    }
}

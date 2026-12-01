using UnityEngine;

namespace Gameplay.View
{
    public sealed class AxeSwingView : ProjectileView
    {
        private static readonly int SwingProgress = Animator.StringToHash("SwingProgress");
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");

        [SerializeField] private Animator _swingAnimator;
        [SerializeField] private SpriteRenderer _slash;
        [SerializeField] private SpriteRenderer _diodeGlow;
        [SerializeField] private SpriteRenderer _bladeGlint;

        public void SetSwingProgress(float progress)
        {
            _swingAnimator.SetFloat(SwingProgress, progress);
        }

        public override void SetVisualEnabled(bool value)
        {
            // A queued swing can spend part of its lifetime hidden in the pool.
            if (value && !Renderer.enabled)
                Animator.Play(IdleState, 0, 0f);

            base.SetVisualEnabled(value);
            _slash.enabled = value;
            _diodeGlow.enabled = value;
            _bladeGlint.enabled = value;
        }

        public override void SetSortingOrder(int sortingOrder)
        {
            base.SetSortingOrder(sortingOrder);
            _slash.sortingOrder = sortingOrder;
            _diodeGlow.sortingOrder = sortingOrder + 1;
            _bladeGlint.sortingOrder = sortingOrder + 2;
        }
    }
}

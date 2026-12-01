using UnityEngine;

namespace Gameplay.View
{
    public sealed class EmpWaveView : ProjectileView, IAreaExpansionView
    {
        private static readonly int ExpansionProgress = Animator.StringToHash("ExpansionProgress");

        private float _radius;

        public void Begin(float radius)
        {
            _radius = radius;
            SetExpansionProgress(0f);
        }

        public void SetExpansionProgress(float progress)
        {
            float expansion = Mathf.Clamp01(progress);
            if (Animator != null)
                Animator.SetFloat(ExpansionProgress, expansion);

            float spriteRadius = Renderer.sprite.bounds.extents.x;
            Renderer.transform.localScale = Vector3.one * (_radius * expansion / spriteRadius);
        }
    }
}

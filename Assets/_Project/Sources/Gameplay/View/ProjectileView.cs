using System;
using UnityEngine;

namespace Gameplay.View
{
    public class ProjectileView : AnimatedView
    {
        [SerializeField] private AnimatedView[] _childViews = Array.Empty<AnimatedView>();

        protected override void ApplyAnimatorSpeed()
        {
            base.ApplyAnimatorSpeed();

            foreach (AnimatedView child in _childViews)
            {
                if (child != null && child.transform != transform && child.transform.IsChildOf(transform))
                    child.SetParentPlayback(PlaybackScale, IsPaused);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Gameplay.View;

namespace ECS.CommonSystems
{
    internal sealed class DeathAnimationSubscriptions : IDisposable
    {
        private readonly HashSet<AnimatedCreature> _pendingViews = new HashSet<AnimatedCreature>();
        private readonly Action<AnimatedCreature> _onFinished;

        public DeathAnimationSubscriptions(Action<AnimatedCreature> onFinished)
        {
            _onFinished = onFinished;
        }

        public void Begin(AnimatedCreature view)
        {
            if (_pendingViews.Add(view))
                view.OnDeathPerformed += OnDeathPerformed;

            view.SetDeath();
        }

        public void Dispose()
        {
            foreach (AnimatedCreature view in _pendingViews)
            {
                if (view != null)
                    view.OnDeathPerformed -= OnDeathPerformed;
            }

            _pendingViews.Clear();
        }

        private void OnDeathPerformed(AnimatedCreature view)
        {
            view.OnDeathPerformed -= OnDeathPerformed;
            _pendingViews.Remove(view);
            _onFinished(view);
        }
    }
}

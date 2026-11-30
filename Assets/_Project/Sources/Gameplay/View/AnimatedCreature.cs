using System;
using UnityEngine;

namespace Gameplay.View
{
    public class AnimatedCreature : AnimatedView
    {
        private bool _isDying;
        private bool _isMoving;
        private float _movementTimeScale = 1f;
        private float _actionTimeScale = 1f;

        protected virtual bool UsesActionTime => _isDying;

        public event Action<AnimatedCreature> OnDeathPerformed;

        public event Action<AnimatedCreature> OnWinPerformed;

        public override void ResetAnimator()
        {
            CancelViewRoutines();
            Animator.Rebind();
            ApplyAnimatorSpeed();
            Animator.Update(0f);
            ResetFacing();
        }

        public void SetMoving(bool value)
        {
            if (_isDying)
                return;

            _isMoving = value;
            RefreshTimeScale();
            Animator.SetBool("IsMoving", value);
        }

        public void SetDeath()
        {
            if (_isDying)
                return;

            _isDying = true;
            RefreshTimeScale();
            Animator.SetTrigger("Death");
            OnComplete = InvokeDeathEvent;
            StartViewRoutine("Death", 1);
        }

        public void SetWin()
        {
            if (_isDying)
                return;

            RefreshTimeScale();
            Animator.SetTrigger("Win");
            OnComplete = InvokeVictoryEvent;
            StartViewRoutine("Victory", 1);
        }

        public void ResetState()
        {
            _isDying = false;
            _isMoving = false;
            SetTimeScales(1f, 1f);
        }

        internal void SetTimeScales(float movement, float action)
        {
            _movementTimeScale = movement;
            _actionTimeScale = action;
            RefreshTimeScale();
        }

        protected void RefreshTimeScale()
        {
            SetTimeScale(_isMoving && !UsesActionTime ? _movementTimeScale : _actionTimeScale);
        }

        private void InvokeDeathEvent() => OnDeathPerformed?.Invoke(this);

        private void InvokeVictoryEvent() => OnWinPerformed?.Invoke(this);
    }
}

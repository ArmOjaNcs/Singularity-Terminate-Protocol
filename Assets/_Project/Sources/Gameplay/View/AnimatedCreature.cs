using System;
using UnityEngine;

namespace Gameplay.View
{
    public class AnimatedCreature : AnimatedView
    {
        private const string DeathState = "Death";

        private bool _isDying;
        private bool _isMoving;
        private float _movementTimeScale = 1f;
        private float _actionTimeScale = 1f;

        protected virtual bool UsesActionTime => _isDying;

        public event Action<AnimatedCreature> OnDeathPerformed;

        public override void ResetAnimator()
        {
            CancelViewRoutines();
            if (Animator != null)
            {
                Animator.Rebind();
                ApplyAnimatorSpeed();
                if (Animator.isActiveAndEnabled)
                    Animator.Update(0f);
            }

            ResetFacing();
        }

        public void SetMoving(bool value)
        {
            if (_isDying)
                return;

            _isMoving = value;
            RefreshTimeScale();
            if (Animator != null)
                Animator.SetBool("IsMoving", value);
        }

        public void SetDeath()
        {
            if (_isDying)
                return;

            _isDying = true;
            RefreshTimeScale();
            if (Animator != null && Animator.runtimeAnimatorController != null)
                Animator.SetTrigger(DeathState);
            StartViewRoutine(DeathState, 1f, InvokeDeathEvent, InvokeDeathEvent);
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
    }
}

using Gameplay.View;
using System;

namespace Gameplay.Enemy
{
    public class EnemyView : AnimatedCreature
    {
        private const string AttackState = "Attack";
        private const float AttackReleaseProgress = 0.5f;

        private bool _isAttack;

        protected override bool UsesActionTime => _isAttack || base.UsesActionTime;

        public event Action<EnemyView> OnAttackPerformed;
        public event Action<EnemyView> OnAttackFinished;

        private void OnEnable()
        {
            _isAttack = false;
            RefreshTimeScale();
        }

        public void SetAttack()
        {
            if (_isAttack)
                return;

            _isAttack = true;
            RefreshTimeScale();
            if (Animator != null && Animator.runtimeAnimatorController != null)
                Animator.SetTrigger(AttackState);
            StartViewRoutine(AttackState, AttackReleaseProgress, PerformAttack, FinishAttackWithoutAnimation);
        }

        public void CancelAttack()
        {
            if (!_isAttack)
                return;

            _isAttack = false;
            RefreshTimeScale();
            CancelViewRoutines();
            ResetAnimator();
        }

        protected void PerformAttack()
        {
            OnAttackPerformed?.Invoke(this);
            StartPauseableRoutineFromCurrentClip();
        }

        private void FinishAttackWithoutAnimation()
        {
            OnAttackPerformed?.Invoke(this);
            OnRoutineEnd();
        }

        protected override void OnRoutineEnd()
        {
            _isAttack = false;
            RefreshTimeScale();
            OnAttackFinished?.Invoke(this);
        }
    }
}

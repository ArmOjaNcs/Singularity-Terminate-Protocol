using Gameplay.View;
using System;

namespace Gameplay.Enemy
{
    public class EnemyView : AnimatedCreature
    {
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
            Animator.SetTrigger("Attack");
            OnComplete = PerformAttack;
            StartViewRoutine("Attack", 0.5f);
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

        protected override void OnRoutineEnd()
        {
            _isAttack = false;
            RefreshTimeScale();
            OnAttackFinished?.Invoke(this);
        }
    }
}

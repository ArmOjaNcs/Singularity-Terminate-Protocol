using Scellecs.Morpeh;

namespace ECS.AttackComponents
{
    public struct AttackStatusComponent : IComponent
    {
        private enum AttackPhase
        {
            Idle,
            Windup,
            Released,
            SuspendedAfterRelease,
        }

        private AttackPhase _phase;

        public bool IsAttacking => _phase == AttackPhase.Windup || _phase == AttackPhase.Released;
        public bool AttackPerformed => _phase == AttackPhase.Released || _phase == AttackPhase.SuspendedAfterRelease;
        public bool AnimationFinished { get; private set; }
        public bool CreationFinished { get; private set; }
        public bool IsReadyToFinish => AnimationFinished && CreationFinished;

        public static AttackStatusComponent CreateIdle()
        {
            return new AttackStatusComponent { AnimationFinished = true, CreationFinished = true };
        }

        public void BeginAttack()
        {
            _phase = AttackPhase.Windup;
            AnimationFinished = false;
            CreationFinished = false;
        }

        public void MarkReleased()
        {
            _phase = AttackPhase.Released;
        }

        public void CompleteAnimation()
        {
            AnimationFinished = true;
        }

        public void StartCreation()
        {
            CreationFinished = false;
        }

        public void ResumeCreation()
        {
            if (!IsAttacking)
                _phase = AttackPerformed ? AttackPhase.Released : AttackPhase.Windup;

            StartCreation();
        }

        public void CompleteCreation()
        {
            CreationFinished = true;
        }

        public void FinishIfReady()
        {
            if (IsReadyToFinish)
                _phase = AttackPhase.Idle;
        }

        public void Cancel()
        {
            this = CreateIdle();
        }

        public void Suspend()
        {
            _phase = AttackPerformed ? AttackPhase.SuspendedAfterRelease : AttackPhase.Idle;
            CompleteAnimation();
            CompleteCreation();
        }
    }
}

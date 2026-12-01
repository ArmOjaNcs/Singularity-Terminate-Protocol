using System;
using System.Collections;
using UnityEngine;

namespace Gameplay.View
{
    public class AnimatedView : EntityView
    {
        private const float StateEntryTimeout = 5f;

        [SerializeField] protected Animator Animator;

        protected Coroutine ViewRoutine;
        protected Coroutine PauseableRoutine;
        private float _timeScale = 1f;
        private float _parentTimeScale = 1f;
        private bool _isPaused;
        private bool _isParentPaused;

        protected bool IsPaused => _isPaused || _isParentPaused;
        protected float PlaybackScale => _timeScale * _parentTimeScale;

        private protected virtual void OnDisable()
        {
            StopAllCoroutines();
            ViewRoutine = null;
            PauseableRoutine = null;
        }

        public void Play()
        {
            if (!_isPaused)
                return;

            _isPaused = false;
            ApplyAnimatorSpeed();
        }

        public void Pause()
        {
            if (_isPaused)
                return;

            _isPaused = true;
            ApplyAnimatorSpeed();
        }

        public virtual void ResetAnimator() { }

        internal void SetTimeScale(float multiplier)
        {
            if (_timeScale == multiplier)
                return;

            _timeScale = multiplier;
            ApplyAnimatorSpeed();
        }

        internal void SetParentPlayback(float multiplier, bool paused)
        {
            if (_parentTimeScale == multiplier && _isParentPaused == paused)
                return;

            _parentTimeScale = multiplier;
            _isParentPaused = paused;
            ApplyAnimatorSpeed();
        }

        protected virtual void ApplyAnimatorSpeed()
        {
            if (Animator != null)
                Animator.speed = IsPaused ? 0f : PlaybackScale;
        }

        protected void StartViewRoutine(string stateName, float clipTime, Action completed, Action unavailable)
        {
            ViewRoutine = StartCoroutineSafe(
                WaitForClip(stateName, clipTime, completed, unavailable), ref ViewRoutine);
        }

        protected void StartPauseableRoutine(float duration)
        {
            PauseableRoutine = StartCoroutineSafe(UpdateRoutine(duration), ref PauseableRoutine);
        }

        protected void StartPauseableRoutineFromCurrentClip()
        {
            const int layerIndex = 0;

            AnimatorStateInfo stateInfo =
                Animator.GetCurrentAnimatorStateInfo(layerIndex);

            if (stateInfo.length <= 0f)
                return;

            float normalizedTime =
                stateInfo.normalizedTime % 1f;

            float remainingTime =
                stateInfo.length * (1f - normalizedTime);

            StartPauseableRoutine(remainingTime);
        }

        protected void CancelViewRoutines()
        {
            if (ViewRoutine != null)
            {
                StopCoroutine(ViewRoutine);
                ViewRoutine = null;
            }

            if (PauseableRoutine != null)
            {
                StopCoroutine(PauseableRoutine);
                PauseableRoutine = null;
            }

        }

        protected virtual void OnRoutineStart() { }

        protected virtual void OnRoutineIteration(float elapsedTime, float cycleDuration) { }

        protected virtual void OnRoutineEnd() { }

        private Coroutine StartCoroutineSafe(IEnumerator routine, ref Coroutine coroutine)
        {
            if (!isActiveAndEnabled)
                return null;

            if (coroutine != null)
                StopCoroutine(coroutine);

            coroutine = StartCoroutine(routine);

            return coroutine;
        }

        private IEnumerator WaitForClip(string stateName, float clipTime, Action completed, Action unavailable)
        {
            const int layerIndex = 0;
            clipTime = Mathf.Clamp01(clipTime);

            float elapsedTime = 0f;
            while (IsPaused ||
                   (CanReadAnimatorState() && !Animator.GetCurrentAnimatorStateInfo(layerIndex).IsName(stateName)))
            {
                if (!IsPaused)
                {
                    if (elapsedTime >= StateEntryTimeout)
                    {
                        unavailable();
                        yield break;
                    }

                    elapsedTime += Time.deltaTime * PlaybackScale;
                }

                yield return null;
            }

            while (IsPaused ||
                   (CanReadAnimatorState() &&
                    Animator.GetCurrentAnimatorStateInfo(layerIndex).IsName(stateName) &&
                    Animator.GetCurrentAnimatorStateInfo(layerIndex).normalizedTime < clipTime))
            {
                yield return null;
            }

            if (CanReadAnimatorState())
                completed();
            else
                unavailable();
        }

        private bool CanReadAnimatorState()
        {
            return Animator != null && Animator.isActiveAndEnabled && Animator.runtimeAnimatorController != null;
        }

        private IEnumerator UpdateRoutine(float duration)
        {
            while (IsPaused)
                yield return null;

            OnRoutineStart();
            float elapsedTime = 0;

            while (elapsedTime < duration)
            {
                if (IsPaused)
                {
                    yield return null;
                    continue;
                }

                elapsedTime += Time.deltaTime * PlaybackScale;
                OnRoutineIteration(elapsedTime, duration);
                yield return null;
            }

            while (IsPaused)
                yield return null;

            OnRoutineEnd();
        }
    }
}

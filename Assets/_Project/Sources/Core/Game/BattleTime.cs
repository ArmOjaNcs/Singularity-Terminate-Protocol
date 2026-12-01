using System;
using UnityEngine;
using Zenject;

namespace Core.Game
{
    public sealed class BattleTime : ITickable, IDisposable
    {
        private readonly float _initialScale = Time.timeScale;
        private readonly float _initialFixedDeltaTime = Time.fixedDeltaTime;
        private float _temporaryScale;
        private float _remainingSeconds;
        private bool _countdownPaused;
        private bool _disposed;

        public float Scale { get; private set; } = 1f;

        public float EffectiveScale => _remainingSeconds > 0f ? _temporaryScale : Scale;

        public bool IsPaused { get; private set; }

        public void SetScale(float multiplier)
        {
            ValidateScale(multiplier);
            Scale = multiplier;
            Apply();
        }

        public void SetTemporaryScale(float multiplier, float realSeconds)
        {
            ValidateScale(multiplier);
            if (!(realSeconds > 0f) || float.IsInfinity(realSeconds))
                throw new ArgumentOutOfRangeException(nameof(realSeconds));

            _temporaryScale = multiplier;
            _remainingSeconds = realSeconds;
            Apply();
        }

        internal void SetCountdownPaused(bool paused)
        {
            _countdownPaused = paused;
        }

        public void Tick()
        {
            AdvanceTemporaryScale(Time.unscaledDeltaTime);
        }

        internal void AdvanceTemporaryScale(float realDeltaTime)
        {
            if (_countdownPaused || _remainingSeconds <= 0f)
                return;

            _remainingSeconds -= realDeltaTime;

            if (_remainingSeconds <= 0f)
                Apply();
        }

        private void ValidateScale(float multiplier)
        {
            float interval = _initialFixedDeltaTime * multiplier;
            if (!(interval > 0f) || float.IsInfinity(interval))
                throw new ArgumentOutOfRangeException(nameof(multiplier));
        }

        private void Apply()
        {
            if (_disposed)
                return;

            Time.fixedDeltaTime = _initialFixedDeltaTime * EffectiveScale;
            Time.timeScale = EffectiveScale;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Time.fixedDeltaTime = _initialFixedDeltaTime;
            Time.timeScale = _initialScale;
        }
    }
}

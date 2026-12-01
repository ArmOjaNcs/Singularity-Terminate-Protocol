using System;
using TMPro;
using UniRx;
using UnityEngine;

namespace UI
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class TimerPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _timerText;

        private IDisposable _subscription;

        public void Bind(IObservable<float> currentTime)
        {
            _subscription?.Dispose();
            _subscription = currentTime
                .Select(FormatTime)
                .DistinctUntilChanged()
                .Subscribe(text => _timerText.text = text);
        }

        private void OnDestroy()
        {
            _subscription?.Dispose();
        }

        private static string FormatTime(float totalSeconds)
        {
            const float secondsPerMinute = 60f;
            int minutes = Mathf.FloorToInt(totalSeconds / secondsPerMinute);
            int seconds = Mathf.FloorToInt(totalSeconds % secondsPerMinute);

            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}

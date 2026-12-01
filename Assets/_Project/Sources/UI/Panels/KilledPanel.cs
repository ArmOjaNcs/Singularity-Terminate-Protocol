using System;
using ECS.CommonComponents;
using TMPro;
using UniRx;
using UnityEngine;
using Zenject;

namespace UI
{
    public class KilledPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _killedText;

        private BattleStatistics _statistics;
        private IDisposable _subscription;

        [Inject]
        private void Construct(BattleStatistics statistics)
        {
            _statistics = statistics;
            if (isActiveAndEnabled)
                SubscribeToKills();
        }

        private void OnEnable()
        {
            SubscribeToKills();
        }

        private void OnDisable()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        private void SubscribeToKills()
        {
            if (_statistics != null && _killedText != null && _subscription == null)
                _subscription = _statistics.TotalKilled.Subscribe(kills => _killedText.text = kills.ToString());
        }
    }
}

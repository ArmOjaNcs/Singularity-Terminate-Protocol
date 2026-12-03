using System;
using ECS.CommonComponents;
using TMPro;
using UniRx;
using UnityEngine;
using Zenject;

namespace UI
{
    public class MoneyPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _moneyText;

        private BattleStatistics _statistics;
        private IDisposable _subscription;

        [Inject]
        public void Construct(BattleStatistics statistics)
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
            if (_statistics != null && _moneyText != null && _subscription == null)
                _subscription = _statistics.TotalCredits.Subscribe(credits => _moneyText.text = credits.ToString());
        }
    }
}

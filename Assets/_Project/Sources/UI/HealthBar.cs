using ECS.CommonComponents;
using ECS.PlayerComponents;
using Gameplay.Items;
using Scellecs.Morpeh;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    public class HealthBar : MonoBehaviour
    {
        private readonly CompositeDisposable _disposables = new CompositeDisposable();

        [SerializeField] private Slider _slider;

        private void OnDestroy()
        {
            _disposables.Dispose();
        }

        public void Setup(HealthComponent health)
        {
            Observable.CombineLatest(
                    health.Current,
                    health.Max,
                    (currentHp, maxHp) => maxHp > 0f ? Mathf.Clamp01((float)currentHp / maxHp) : 0f)
                .Subscribe(normalizedHp => _slider.value = normalizedHp)
                .AddTo(_disposables);
        }
    }
}
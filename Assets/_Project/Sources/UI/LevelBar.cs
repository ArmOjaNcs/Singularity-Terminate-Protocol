using ECS.PlayerSystems;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class LevelBar : MonoBehaviour
    {
        private readonly CompositeDisposable _disposables = new CompositeDisposable();

        [SerializeField] private Slider _slider;
        [SerializeField] private TextMeshProUGUI _levelText;

        private void OnDestroy()
        {
            _disposables.Dispose();
        }

        public void Setup(PlayerExperienceComponent xpComponent)
        {
            _disposables.Clear();

            xpComponent.CurrentXP
                .Subscribe(currentXp =>
                {
                    float normalizedXp = xpComponent.NextLevelXP.Value > 0f
                        ? Mathf.Clamp01((float)currentXp / xpComponent.NextLevelXP.Value)
                        : 0f;

                    _slider.value = normalizedXp;
                })
                .AddTo(_disposables);

            xpComponent.CurrentLevel
                .Subscribe(newLevel =>
                {
                    _levelText.text = newLevel.ToString();
                })
                .AddTo(_disposables);
        }
    }
}

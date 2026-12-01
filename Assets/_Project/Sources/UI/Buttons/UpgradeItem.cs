using Core.Services;
using DG.Tweening;
using ECS.PlayerComponents;
using ECS.WeaponComponents;
using Scellecs.Morpeh;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UpgradeConfigs;
using Zenject;

namespace UI
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom("")]
    public class UpgradeItem : MonoBehaviour
    {
        [Header("Colors")]
        [SerializeField] private Color _newLevelTextColor;
        [SerializeField] private Color _defaultLevelTextColor = Color.white;

        [Header("UIElements")]
        [SerializeField] private RectTransform _rectTransform;
        [SerializeField] private Image _image;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Button _button;

        [Header("Настройки анимации")]
        [SerializeField] private float _scaleDuration = 0.4f;
        [SerializeField] private float _scaleFactor = 0.9f;
        [SerializeField] private Ease _scaleEase = Ease.OutBack;

        private Tween _activeTween;

        private UpgradeConfig _config;
        private World _world;
        private UIService _uiService;

        private string _baseWeaponId;
        private WeaponType _baseWeaponType;

        private void OnEnable()
        {
            if (_button != null)
                _button.onClick.AddListener(OnCardClicked);
        }

        private void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnCardClicked);
        }

        [Inject]
        public void Construct(World world, UIService uiService)
        {
            _world = world;
            _uiService = uiService;
        }

        public void Setup(UpgradeState item)
        {
            bool isNew = item.CurrentLevel == 0;
            int newLevel = item.CurrentLevel + 1;

            _config = item.Config;
            _baseWeaponId = item.BaseWeaponId;
            _baseWeaponType = item.BaseWeaponType;

            _image.sprite = item.Icon;
            _name.text = item.Title;
            _description.text = item.Description;

            _levelText.color = isNew ? _newLevelTextColor : _defaultLevelTextColor;
            _levelText.text = isNew ? "Новое!" : $"Уровень {newLevel}";
        }

        public void Animate(float showDelay)
        {
            _rectTransform.localScale = Vector3.one * _scaleFactor;

            _activeTween?.Kill();

            _activeTween = _rectTransform.DOScale(Vector3.one, _scaleDuration)
                .SetEase(_scaleEase)
                .SetDelay(showDelay)
                .SetUpdate(true);
        }

        private void OnCardClicked()
        {
            if (_config == null)
                return;

            Entity eventEntity = _world.CreateEntity();
            var upgradeStash = _world.GetStash<UpgradeSelectedEvent>();
            ref var selectEvent = ref upgradeStash.Add(eventEntity);

            selectEvent.SelectedUpgrade = _config;
            selectEvent.BaseWeaponId = _baseWeaponId;
            selectEvent.BaseWeaponType = _baseWeaponType;

            _uiService.HideLevelUpScreen();
        }

        private void OnDestroy()
        {
            _activeTween?.Kill();
        }
    }
}

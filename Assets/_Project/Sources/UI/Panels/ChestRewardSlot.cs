using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class ChestRewardSlot : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private RectTransform _background;

        private RectTransform _rectTransform;

        public Image Icon => _icon;

        public RectTransform BackgroundTransform => _background;

        public RectTransform RectTransform => _rectTransform;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }
    }
}
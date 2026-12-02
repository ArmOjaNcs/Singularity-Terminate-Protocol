using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;

public class ChestOpeningAnimator : MonoBehaviour
{
    [Header("Сундук")]
    [SerializeField] private Image _chestImage;
    [SerializeField] private Image _chestBackgroundImage;
    [SerializeField] private float _shakeDuration = 0.6f;
    [SerializeField] private float _shakeStrength = 20f;
    [SerializeField] private float _frameRate = 15f;

    [Header("Кредиты (счетчик)")]
    [SerializeField] private TextMeshProUGUI _creditsCountText;
    [SerializeField] private float _creditsCountDuration = 1.0f;

    [Header("Апгрейды")]
    [SerializeField] private RectTransform _chestCenterPoint;
    [SerializeField] private List<ChestRewardSlot> _rewardSlots;
    [SerializeField] private float _rewardFlyDuration = 0.4f;
    [SerializeField] private float _delayBetweenRewards = 0.12f;
    [SerializeField] private float _rewardRotateDuration = 0.8f;

    [Header("Кнопка закрытия окна")]
    [SerializeField] private Button _readyButton;

    private Sequence _mainSequence;
    private bool _isPlaying;

    public void PlaySequence(Sprite[] openFrames, int rewardCreditsAmount, List<UpgradeState> states, Color chestColor)
    {
        if (openFrames == null || openFrames.Length == 0)
            return;

        _mainSequence?.Kill();
        _isPlaying = true;
        _readyButton.gameObject.SetActive(false);

        RectTransform chestRect = _chestImage.rectTransform;
        Vector2 initialChestPos = chestRect.anchoredPosition;

        _chestImage.sprite = openFrames[0];
        _chestBackgroundImage.color = Color.white;
        chestRect.localScale = Vector3.one;

        if (_creditsCountText != null)
        {
            _creditsCountText.text = "0";
            _creditsCountText.transform.localScale = Vector3.one;
        }

        for (int i = 0; i < _rewardSlots.Count; i++)
            _rewardSlots[i].gameObject.SetActive(false);

        _mainSequence = DOTween.Sequence();

        _mainSequence.Append(
            chestRect.DOShakeAnchorPos(_shakeDuration, _shakeStrength, vibrato: 20, randomness: 90, fadeOut: false));

        _mainSequence.Join(
            chestRect.DOScale(1.15f, _shakeDuration).SetEase(Ease.InQuad));

        _mainSequence.Join(
            _chestBackgroundImage.DOColor(chestColor, _shakeDuration).SetEase(Ease.InQuad));

        float openDuration = openFrames.Length / _frameRate;
        int lastFrame = -1;

        _mainSequence.Append(chestRect.DOScale(1f, 0.25f).SetEase(Ease.OutBack));

        _mainSequence.Join(
            DOVirtual.Int(0, openFrames.Length - 1, openDuration, frameIndex =>
            {
                if (frameIndex != lastFrame)
                {
                    lastFrame = frameIndex;
                    _chestImage.sprite = openFrames[frameIndex];
                }
            }).SetEase(Ease.Linear));

        int countToSpawn = Mathf.Min(states.Count, _rewardSlots.Count);

        for (int i = 0; i < countToSpawn; i++)
        {
            RectTransform slot = _rewardSlots[i].RectTransform;
            RectTransform slotBackground = _rewardSlots[i].BackgroundTransform;
            Image slotImage = _rewardSlots[i].Icon;
            Vector2 targetAnchoredPos = slot.anchoredPosition;
            Sequence rewardSeq = DOTween.Sequence();

            slotImage.sprite = states[i].Icon;

            rewardSeq.AppendCallback(() =>
            {
                slot.position = _chestCenterPoint.position;
                slot.localScale = Vector3.zero;
                slot.gameObject.SetActive(true);
            });

            rewardSeq.Append(slot.DOAnchorPos(targetAnchoredPos, _rewardFlyDuration).SetEase(Ease.OutBack));
            rewardSeq.Join(slot.DOScale(Vector3.one, _rewardFlyDuration * 0.8f).SetEase(Ease.OutBack));
            rewardSeq.OnComplete(() =>
                slotBackground.DOLocalRotate(new Vector3(0f, 0f, -360f), _rewardRotateDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart));

            if (i == 0)
                _mainSequence.Append(rewardSeq);
            else
                _mainSequence.Insert(_mainSequence.Duration() - (_rewardFlyDuration - _delayBetweenRewards), rewardSeq);
        }

        if (_creditsCountText != null && rewardCreditsAmount > 0)
        {
            int lastDisplayedCredits = -1;

            Tween creditsTween = DOVirtual.Int(0, rewardCreditsAmount, _creditsCountDuration, value =>
            {
                if (value != lastDisplayedCredits)
                {
                    lastDisplayedCredits = value;
                    _creditsCountText.text = value.ToString();
                }
            })
            .SetEase(Ease.OutCubic)
            .OnComplete(() =>
            {
                _creditsCountText.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f, 5).SetUpdate(true);
            });

            float startCreditsTime = _shakeDuration + openDuration;
            _mainSequence.Insert(startCreditsTime, creditsTween);
        }

        _mainSequence
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                chestRect.anchoredPosition = initialChestPos;
                _readyButton.gameObject.SetActive(true);
                _isPlaying = false;
            });
    }

    public void StopAnimation()
    {
        if (_isPlaying)
            _mainSequence.Complete(true);
    }
}

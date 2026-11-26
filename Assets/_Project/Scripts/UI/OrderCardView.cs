using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Individual Buyer Order contract row inside Screen 6 Buyer Orders Panel:
    /// shows resource icon, buyer title, timer countdown, Coin/Gem rewards, live
    /// delivery progress bar, and READY COLLECT CTA.
    /// </summary>
    public class OrderCardView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _timerBadgeText;
        [SerializeField] private TMP_Text _countBadgeText;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _buyerText;
        [SerializeField] private TMP_Text _rewardText;
        [SerializeField] private TMP_Text _progressText;
        [SerializeField] private RectTransform _progressFillRect;
        [SerializeField] private Image _progressFillImage;

        [SerializeField] private UnityEngine.UI.Button _collectButton;
        [SerializeField] private Image _collectButtonImage;
        [SerializeField] private TMP_Text _collectTitleText;
        [SerializeField] private TMP_Text _collectSubText;

        private string _orderId;
        private Action<string> _onCollectClicked;

        private void Awake()
        {
            if (_collectButton != null)
                _collectButton.onClick.AddListener(HandleClick);
        }

        public void BindAndRefresh(BuyerOrderEntry order, Sprite iconSprite, Sprite readyGoldSpr, Sprite disabledSpr,
            Sprite greenFillSpr, Sprite blueFillSpr, Action<string> onCollectClicked)
        {
            if (order == null) return;
            _orderId = order.orderId;
            _onCollectClicked = onCollectClicked;

            if (_iconImage != null && iconSprite != null)
                _iconImage.sprite = iconSprite;

            bool ready = order.deliveredUnits >= order.requiredUnits;

            if (_titleText != null)
                _titleText.text = order.resourceName.ToUpperInvariant();

            if (_buyerText != null)
                _buyerText.text = $"Buyer: {order.buyerName}";

            if (_rewardText != null)
                _rewardText.text = $"Reward: <color=#FFD166>+${NumberFormatter.Format(order.coinReward)}</color>  •  <color=#7DD3FC>+{order.gemReward} GEMS</color>";

            if (_timerBadgeText != null)
            {
                _timerBadgeText.text = ready ? "READY!" : NumberFormatter.FormatDuration(Mathf.Max(0f, order.remainingSeconds));
                _timerBadgeText.color = ready ? new Color(0.29f, 0.87f, 0.50f) : new Color(1f, 0.82f, 0.40f);
            }

            if (_countBadgeText != null)
                _countBadgeText.text = $"{order.deliveredUnits}/{order.requiredUnits}";

            float ratio = order.requiredUnits > 0 ? Mathf.Clamp01((float)order.deliveredUnits / order.requiredUnits) : 0f;
            if (_progressText != null)
                _progressText.text = ready ? "CONTRACT COMPLETE — COLLECT REWARD!" : $"Producing: {order.deliveredUnits} / {order.requiredUnits} units";

            if (_progressFillRect != null)
            {
                float maxX = Mathf.Lerp(0.05f, 0.985f, ratio);
                _progressFillRect.anchorMin = new Vector2(0.015f, 0.14f);
                _progressFillRect.anchorMax = new Vector2(maxX, 0.86f);
                _progressFillRect.offsetMin = Vector2.zero;
                _progressFillRect.offsetMax = Vector2.zero;
                if (_progressFillImage != null)
                    _progressFillImage.sprite = ready ? greenFillSpr : blueFillSpr;
            }

            if (_collectButton != null)
                _collectButton.interactable = ready;

            if (_collectButtonImage != null)
                _collectButtonImage.sprite = ready ? readyGoldSpr : disabledSpr;

            if (_collectTitleText != null)
                _collectTitleText.text = ready ? "COLLECT" : "FILLING";

            if (_collectSubText != null)
            {
                _collectSubText.text = ready
                    ? $"+${NumberFormatter.Format(order.coinReward)} | +{order.gemReward}G"
                    : $"{Mathf.RoundToInt(ratio * 100f)}%";
                _collectSubText.color = ready ? Color.white : new Color(0.75f, 0.82f, 0.92f);
            }
        }

        private void HandleClick()
        {
            if (!string.IsNullOrEmpty(_orderId))
                _onCollectClicked?.Invoke(_orderId);
        }
    }
}

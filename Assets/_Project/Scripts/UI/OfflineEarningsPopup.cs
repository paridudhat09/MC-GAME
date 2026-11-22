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
    /// Screen 10 "Welcome Back!" offline earnings modal popup with away duration,
    /// capped idle coin summary, single Claim, and optional 2-Gem 2x Claim (no ads).
    /// </summary>
    public class OfflineEarningsPopup : ScreenBase
    {
        [Header("UI Elements")]
        [SerializeField] private TMP_Text _durationText;
        [SerializeField] private TMP_Text _rateInfoText;
        [SerializeField] private TMP_Text _rewardAmountText;
        [SerializeField] private UnityEngine.UI.Button _claimButton;
        [SerializeField] private TMP_Text _claimButtonLabel;
        [SerializeField] private UnityEngine.UI.Button _claimX2Button;
        [SerializeField] private TMP_Text _claimX2Label;
        [SerializeField] private UnityEngine.UI.Button _closeButton;

        private OfflineRewardInfo _currentInfo;
        private bool _claimed;

        protected override void Awake()
        {
            base.Awake();
            if (_claimButton != null)
                _claimButton.onClick.AddListener(OnClaimSingle);
            if (_claimX2Button != null)
                _claimX2Button.onClick.AddListener(OnClaimDouble);
            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnClaimSingle);
        }

        /// <summary>
        /// Populates labels from the latest OfflineRewardInfo snapshot and opens the popup.
        /// </summary>
        public void BindAndShow(OfflineRewardInfo info)
        {
            _currentInfo = info;
            _claimed = false;
            RefreshTexts();

            if (UIManager.Instance != null)
                UIManager.Instance.PushPopup(this);
            else
                Show();
        }

        public override bool OnBackPressed()
        {
            OnClaimSingle();
            return true;
        }

        private void RefreshTexts()
        {
            if (_durationText != null)
            {
                string timeStr = NumberFormatter.FormatDuration((float)_currentInfo.cappedSeconds);
                bool hitCap = _currentInfo.rawElapsedSeconds > _currentInfo.cappedSeconds + 1.0;
                _durationText.text = hitCap
                    ? $"You were away for {timeStr} (8h Max Cap)"
                    : $"You were away for {timeStr}";
            }

            if (_rateInfoText != null)
            {
                double idleRate = EconomyManager.Instance != null ? EconomyManager.Instance.BaseIdleIncomePerSec : 0.0;
                _rateInfoText.text = $"Offline Production (50% of {NumberFormatter.FormatCurrency(idleRate)}/s)";
            }

            if (_rewardAmountText != null)
                _rewardAmountText.text = "+" + NumberFormatter.FormatCurrency(_currentInfo.baseCoins);

            if (_claimButtonLabel != null)
                _claimButtonLabel.text = "CLAIM";

            if (_claimX2Label != null)
                _claimX2Label.text = $"CLAIM x2 (+{NumberFormatter.FormatCurrency(_currentInfo.baseCoins * 2.0)})\n2 GEMS";

            if (_claimX2Button != null)
                _claimX2Button.interactable = GameManager.Instance != null && GameManager.Instance.Data != null && GameManager.Instance.Data.gems >= 2;
        }

        private void OnClaimSingle()
        {
            if (_claimed) return;
            _claimed = true;

            if (OfflineEarningsManager.Instance != null && OfflineEarningsManager.Instance.PendingReward.isValid)
                OfflineEarningsManager.Instance.ClaimPending(false);

            CloseSelf();
        }

        private void OnClaimDouble()
        {
            if (_claimed) return;

            if (OfflineEarningsManager.Instance != null && OfflineEarningsManager.Instance.PendingReward.isValid)
            {
                OfflineEarningsManager.Instance.RequestDoubleClaim(success =>
                {
                    if (success)
                    {
                        _claimed = true;
                        CloseSelf();
                    }
                });
            }
            else
            {
                CloseSelf();
            }
        }

        private void CloseSelf()
        {
            if (UIManager.Instance != null && UIManager.Instance.PopupCount > 0)
                UIManager.Instance.PopPopup();
            else
                Hide();
        }
    }
}

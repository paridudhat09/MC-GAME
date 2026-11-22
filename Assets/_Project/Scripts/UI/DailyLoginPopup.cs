using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// 7-day Daily Login calendar popup with Claimed/Today/Locked states,
    /// 48-hour streak reset, device-clock tamper guard, and Claim x2 rewarded hook.
    /// </summary>
    public class DailyLoginPopup : ScreenBase
    {
        [Serializable]
        public class DaySlotView
        {
            public UnityEngine.UI.Image background;
            public TMP_Text dayLabel;
            public TMP_Text rewardLabel;
            public TMP_Text stateBadge;
        }

        [Header("Calendar Slots (Days 1..7)")]
        [SerializeField] private List<DaySlotView> _daySlots = new List<DaySlotView>();

        [Header("Sprites")]
        [SerializeField] private Sprite _claimedSprite;
        [SerializeField] private Sprite _todaySprite;
        [SerializeField] private Sprite _lockedSprite;

        [Header("Actions & Feedback")]
        [SerializeField] private UnityEngine.UI.Button _claimButton;
        [SerializeField] private TMP_Text _claimButtonLabel;
        [SerializeField] private UnityEngine.UI.Button _claimX2Button;
        [SerializeField] private UnityEngine.UI.Button _closeButton;
        [SerializeField] private TMP_Text _statusBannerText;

        private static readonly double[] CoinRewards = { 500, 1000, 1500, 2000, 2500, 3500, 5000 };
        private static readonly int[] GemRewards = { 2, 3, 5, 6, 8, 10, 20 };

        private const int DoubleClaimGemCost = 2;

        protected override void Awake()
        {
            base.Awake();
            if (_claimButton != null) _claimButton.onClick.AddListener(() => TryClaimReward(false));
            if (_claimX2Button != null) _claimX2Button.onClick.AddListener(RequestDoubleClaim);
            if (_closeButton != null) _closeButton.onClick.AddListener(() => UIManager.Instance?.PopPopup());
        }

        protected override void OnShown()
        {
            RefreshCalendar();
        }

        /// <summary>
        /// True when the player is eligible to claim today's login reward and clock is valid.
        /// </summary>
        public static bool IsRewardAvailableToday()
        {
            var data = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (data == null) return false;

            long nowTicks = DateTime.UtcNow.Ticks;
            if (SaveSystem.ClockTamperDetected || SaveSystem.IsClockTampered(data, nowTicks))
                return false;

            if (data.lastDailyClaimUtcTicks <= 0) return true;

            DateTime lastDate = new DateTime(data.lastDailyClaimUtcTicks, DateTimeKind.Utc).Date;
            DateTime todayDate = DateTime.UtcNow.Date;
            return todayDate > lastDate;
        }

        /// <summary>
        /// Refreshes all 7 day slots and button states from SaveData.
        /// </summary>
        public void RefreshCalendar()
        {
            var data = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (data == null) return;

            CheckStreakReset(data);

            bool tampered = SaveSystem.ClockTamperDetected || SaveSystem.IsClockTampered(data, DateTime.UtcNow.Ticks);
            bool canClaim = !tampered && IsRewardAvailableToday();
            int currentStreak = Mathf.Clamp(data.dailyLoginStreak, 0, 7);
            int todayIndex = canClaim ? (currentStreak % 7) : -1;

            for (int i = 0; i < _daySlots.Count && i < 7; i++)
            {
                var slot = _daySlots[i];
                if (slot == null) continue;

                bool claimed = i < currentStreak && !(canClaim && currentStreak == 7);
                bool isToday = i == todayIndex;

                if (slot.dayLabel != null)
                    slot.dayLabel.text = i == 6 ? "DAY 7 CHEST" : $"DAY {i + 1}";

                if (slot.rewardLabel != null)
                {
                    slot.rewardLabel.text = i == 6
                        ? $"+${NumberFormatter.Format(CoinRewards[i])} & +{GemRewards[i]} Gems"
                        : $"+${NumberFormatter.Format(CoinRewards[i])} + {GemRewards[i]}G";
                }

                if (slot.stateBadge != null)
                {
                    slot.stateBadge.text = claimed ? "CLAIMED" : (isToday ? "TODAY" : "LOCKED");
                    slot.stateBadge.color = isToday ? Color.white : (claimed ? new Color(0.88f, 1f, 0.90f) : new Color(0.75f, 0.82f, 0.92f));
                }

                if (slot.rewardLabel != null)
                {
                    slot.rewardLabel.color = (isToday || claimed) ? Color.white : new Color(1f, 0.82f, 0.40f);
                }

                if (slot.background != null)
                {
                    slot.background.sprite = claimed ? _claimedSprite : (isToday ? _todaySprite : _lockedSprite);
                    slot.background.color = Color.white;
                }
            }

            if (_claimButton != null) _claimButton.interactable = canClaim;
            if (_claimX2Button != null) _claimX2Button.interactable = canClaim;
            if (_claimButtonLabel != null)
                _claimButtonLabel.text = tampered ? "TIME ERROR" : (canClaim ? "CLAIM" : "CLAIMED TODAY");

            if (_statusBannerText != null)
            {
                if (tampered)
                    _statusBannerText.text = "Device clock change detected! Restore automatic time.";
                else if (canClaim)
                    _statusBannerText.text = $"Day {(currentStreak % 7) + 1} reward ready!";
                else
                    _statusBannerText.text = "Come back tomorrow for your next reward!";
            }
        }

        private void RequestDoubleClaim()
        {
            if (!IsRewardAvailableToday()) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            if (!gm.TrySpendGems(DoubleClaimGemCost))
            {
                if (_statusBannerText != null)
                    _statusBannerText.text = $"Need {DoubleClaimGemCost} Gems for 2x Bonus!";
                return;
            }

            TryClaimReward(true);
        }

        private void TryClaimReward(bool doubled)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;
            if (!IsRewardAvailableToday())
            {
                RefreshCalendar();
                return;
            }

            CheckStreakReset(gm.Data);
            int idx = gm.Data.dailyLoginStreak % 7;
            int mult = doubled ? 2 : 1;

            double coins = CoinRewards[idx] * mult;
            int gems = GemRewards[idx] * mult;

            gm.Data.dailyLoginStreak = idx + 1;
            gm.Data.lastDailyClaimUtcTicks = DateTime.UtcNow.Ticks;
            gm.Data.lastKnownUtcTicks = Math.Max(gm.Data.lastKnownUtcTicks, gm.Data.lastDailyClaimUtcTicks);

            gm.AddCoins(coins);
            gm.AddGems(gems);
            gm.SaveNow();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("collect");

            EventBus.RaiseDailyLoginClaimed(gm.Data.dailyLoginStreak);
            RefreshCalendar();
        }

        private static void CheckStreakReset(SaveData data)
        {
            if (data.lastDailyClaimUtcTicks <= 0) return;
            double hoursSinceLast = (DateTime.UtcNow - new DateTime(data.lastDailyClaimUtcTicks, DateTimeKind.Utc)).TotalHours;
            if (hoursSinceLast > 48.0)
                data.dailyLoginStreak = 0;
        }
    }
}

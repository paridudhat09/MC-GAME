using System;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// Snapshot of pending offline earnings calculated on cold start or app resume.
    /// </summary>
    public struct OfflineRewardInfo
    {
        public bool isValid;
        public bool clockTamperBlocked;
        public double baseCoins;
        public double cappedSeconds;
        public double rawElapsedSeconds;
    }

    /// <summary>
    /// Persistent service calculating capped offline idle earnings (max 8h at 50% rate),
    /// validating against device-clock tampering, and handling Claim / Claim x2 rewarded flow.
    /// </summary>
    public class OfflineEarningsManager : MonoBehaviour
    {
        public static OfflineEarningsManager Instance { get; private set; }

        [SerializeField] private EconomyConfigSO _config;

        private bool _evaluatedColdLaunch;
        private long _pausedAtUtcTicks;

        public OfflineRewardInfo PendingReward { get; private set; }

        /// <summary>
        /// Raised whenever eligible offline coins are available for the Welcome Back popup.
        /// </summary>
        public static event Action<OfflineRewardInfo> OnOfflineEarningsReady;

        /// <summary>
        /// Hook for rewarded video ads (M12 AdManager subscribes here; falls back to grant in dev builds).
        /// </summary>
        public static event Action<Action<bool>> OnRequestDoubleOfflineAd;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _pausedAtUtcTicks = DateTime.UtcNow.Ticks;
                return;
            }

            if (_pausedAtUtcTicks > 0 && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                EvaluateElapsedSinceTicks(_pausedAtUtcTicks);
                _pausedAtUtcTicks = 0;
            }
        }

        public void SetConfig(EconomyConfigSO config) => _config = config;

        /// <summary>
        /// Evaluates cold-launch offline earnings once when the player enters the Game scene.
        /// Returns true if a valid reward is ready to show in OfflineEarningsPopup.
        /// </summary>
        public bool TryEvaluateColdLaunch()
        {
            if (_evaluatedColdLaunch)
                return PendingReward.isValid;

            _evaluatedColdLaunch = true;
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.lastSavedUtcTicks <= 0)
                return false;

            return EvaluateElapsedSinceTicks(gm.Data.lastSavedUtcTicks);
        }

        /// <summary>
        /// Computes offline reward against an explicit UTC timestamp (also used by tests).
        /// </summary>
        public bool EvaluateElapsedSinceTicks(long fromUtcTicks)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            long nowTicks = DateTime.UtcNow.Ticks;
            if (SaveSystem.ClockTamperDetected || SaveSystem.IsClockTampered(gm.Data, nowTicks) || nowTicks < fromUtcTicks)
            {
                PendingReward = new OfflineRewardInfo
                {
                    isValid = false,
                    clockTamperBlocked = true
                };
                return false;
            }

            double elapsedSeconds = Math.Max(0.0, (nowTicks - fromUtcTicks) / (double)TimeSpan.TicksPerSecond);
            return EvaluateForElapsedSeconds(elapsedSeconds);
        }

        /// <summary>
        /// Pure simulation evaluation helper for deterministic verification tests.
        /// </summary>
        public bool EvaluateForElapsedSeconds(double elapsedSeconds)
        {
            double incomePerSec = EconomyManager.Instance != null ? EconomyManager.Instance.BaseIdleIncomePerSec : 4.0;
            OfflineRewardInfo info = CalculateReward(incomePerSec, elapsedSeconds);
            PendingReward = info;

            if (info.isValid)
                OnOfflineEarningsReady?.Invoke(info);

            return info.isValid;
        }

        /// <summary>
        /// Exact formula: incomePerSec * min(offlineSec, maxOfflineHours * 3600) * offlineRateMultiplier.
        /// </summary>
        public OfflineRewardInfo CalculateReward(double baseIncomePerSec, double rawElapsedSeconds)
        {
            double minPopupSecs = _config != null ? _config.minOfflineSecondsToShowPopup : 60.0;
            double maxSeconds = (_config != null ? _config.maxOfflineHours : 8.0f) * 3600.0;
            double rateMult = _config != null ? _config.offlineRateMultiplier : 0.5;

            double capped = Math.Min(Math.Max(0.0, rawElapsedSeconds), maxSeconds);
            double reward = Math.Floor(Math.Max(0.0, baseIncomePerSec) * capped * rateMult);

            bool valid = capped >= minPopupSecs && reward >= 1.0;
            return new OfflineRewardInfo
            {
                isValid = valid,
                clockTamperBlocked = false,
                baseCoins = reward,
                cappedSeconds = capped,
                rawElapsedSeconds = Math.Max(0.0, rawElapsedSeconds)
            };
        }

        /// <summary>
        /// Requests a rewarded ad for 2x offline coins or invokes fallback immediately.
        /// </summary>
        public void RequestDoubleClaim(Action<bool> onCompleted = null)
        {
            if (!PendingReward.isValid)
            {
                onCompleted?.Invoke(false);
                return;
            }

            if (OnRequestDoubleOfflineAd != null)
            {
                OnRequestDoubleOfflineAd.Invoke(watched =>
                {
                    if (watched)
                    {
                        ClaimPending(true);
                        onCompleted?.Invoke(true);
                    }
                    else
                    {
                        onCompleted?.Invoke(false);
                    }
                });
            }
            else
            {
                ClaimPending(true);
                onCompleted?.Invoke(true);
            }
        }

        /// <summary>
        /// Grants pending offline coins (1x or 2x), resets pending state, and saves immediately.
        /// </summary>
        public double ClaimPending(bool doubled)
        {
            if (!PendingReward.isValid || GameManager.Instance == null)
                return 0.0;

            double amount = PendingReward.baseCoins * (doubled ? 2.0 : 1.0);
            PendingReward = default;

            GameManager.Instance.AddCoins(amount);
            GameManager.Instance.SaveNow();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("collect");

            EventBus.RaiseOfflineEarningsClaimed(amount, doubled);
            return amount;
        }

        public void ResetEvaluationStateForTests()
        {
            _evaluatedColdLaunch = false;
            _pausedAtUtcTicks = 0;
            PendingReward = default;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapTycoon.Game;

namespace ScrapTycoon.Core
{
    /// <summary>
    /// Central game state: Coins, Gems, Green Score, Stages, Offline Earnings,
    /// Eco Rebirth, Daily Login, Settings, Shop/Skins, and Save/Load.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Economy & Progress")]
        public double Coins = 150;
        public double LifetimeCoins = 150;
        public int Gems = 15;
        [Range(0f, 100f)] public float GreenScore = 5f;
        public int TotalRecycledItems = 0;

        [Header("Stages (1-7)")]
        public int CurrentStage = 1;
        public static readonly string[] StageNames =
        {
            "1. Kabaad Yard",
            "2. Sorting Line",
            "3. Plastic Plant",
            "4. Metal Foundry",
            "5. Paper & Glass Mill",
            "6. E-Waste Lab",
            "7. Mega Recycling City"
        };
        public static readonly double[] StageUnlockCosts =
        {
            0, 2000, 25000, 300000, 4000000, 60000000, 1000000000
        };

        [Header("Prestige (Eco Rebirth)")]
        public int GreenPoints = 0;
        public float SpeedBoostTimer = 0f;

        [Header("Settings & Live Features")]
        public bool SfxEnabled = true;
        public bool MusicEnabled = true;
        public bool VibrationEnabled = true;
        public bool AdsRemoved = false;
        public bool StarterPackClaimed = false;
        public string EquippedBotSkin = "Default";
        public int DailyLoginStreak = 0;
        public string LastDailyClaimDate = "";

        public double OfflineCoinsEarnedOnLoad { get; private set; }
        public float SellerBonusMultiplier { get; set; } = 1f;

        private readonly HashSet<string> _unlockedSkins = new HashSet<string> { "Default" };

        public event Action OnStateChanged;
        public event Action<double, Vector3> OnCashEarned;
        public event Action<string> OnBotSkinChanged;

        private const string SaveKey = "SRFT_SaveData_v1";
        private float _saveTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadGame();
        }

        private void Update()
        {
            if (SpeedBoostTimer > 0f)
            {
                SpeedBoostTimer = Mathf.Max(0f, SpeedBoostTimer - Time.deltaTime);
                OnStateChanged?.Invoke();
            }

            _saveTimer += Time.deltaTime;
            if (_saveTimer >= 10f)
            {
                _saveTimer = 0f;
                SaveGame();
            }
        }

        private void OnApplicationQuit() => SaveGame();
        private void OnApplicationPause(bool pause) { if (pause) SaveGame(); }

        public float GlobalSpeedMultiplier => SpeedBoostTimer > 0f ? 2f : 1f;
        public float GreenBonusMultiplier => 1f + (GreenScore >= 100f ? 0.10f : (GreenScore >= 25f ? 0.03f : 0f));
        public float RebirthMultiplier => 1f + (GreenPoints * 0.03f);

        public void AddCoins(double amount, Vector3 worldPos, bool countForGreen = true)
        {
            double finalAmount = amount * GreenBonusMultiplier * RebirthMultiplier * SellerBonusMultiplier;
            Coins += finalAmount;
            LifetimeCoins += finalAmount;
            if (countForGreen)
            {
                TotalRecycledItems++;
                GreenScore = Mathf.Min(100f, GreenScore + 0.25f);
            }
            OnCashEarned?.Invoke(finalAmount, worldPos);
            OnStateChanged?.Invoke();
        }

        public bool SpendCoins(double cost)
        {
            if (Coins < cost) return false;
            Coins -= cost;
            OnStateChanged?.Invoke();
            return true;
        }

        public void AddGems(int amount)
        {
            Gems += amount;
            OnStateChanged?.Invoke();
        }

        public bool SpendGems(int cost)
        {
            if (Gems < cost) return false;
            Gems -= cost;
            OnStateChanged?.Invoke();
            SaveGame();
            return true;
        }

        public bool TryUnlockNextStage()
        {
            if (CurrentStage >= StageNames.Length) return false;
            double cost = StageUnlockCosts[CurrentStage];
            if (!SpendCoins(cost)) return false;
            CurrentStage++;
            OnStateChanged?.Invoke();
            SaveGame();
            return true;
        }

        public int CalculatePendingGreenPoints()
        {
            if (CurrentStage < 4) return 0;
            return Mathf.FloorToInt(Mathf.Sqrt((float)(LifetimeCoins / 1000000.0)));
        }

        public bool TryEcoRebirth()
        {
            int pending = CalculatePendingGreenPoints();
            if (pending <= 0) return false;
            GreenPoints += pending;
            Coins = 150;
            CurrentStage = 1;
            OnStateChanged?.Invoke();
            SaveGame();
            return true;
        }

        public void ActivateSpeedBoost(float seconds = 120f)
        {
            SpeedBoostTimer = Mathf.Max(SpeedBoostTimer, seconds);
            OnStateChanged?.Invoke();
        }

        public bool CanClaimDailyLogin()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return LastDailyClaimDate != today;
        }

        public bool TryClaimDailyLogin(out double coinReward, out int gemReward)
        {
            coinReward = 0;
            gemReward = 0;
            if (!CanClaimDailyLogin()) return false;

            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            LastDailyClaimDate = today;
            DailyLoginStreak = (DailyLoginStreak % 7) + 1;

            coinReward = 500 * DailyLoginStreak * System.Math.Max(1, CurrentStage);
            gemReward = DailyLoginStreak == 7 ? 15 : (DailyLoginStreak >= 4 ? 5 : 3);
            AddCoins(coinReward, Vector3.zero, false);
            AddGems(gemReward);
            SaveGame();
            return true;
        }

        public bool IsSkinUnlocked(string skinId) => _unlockedSkins.Contains(skinId);

        public bool TryUnlockOrEquipSkin(string skinId, int gemCost)
        {
            if (_unlockedSkins.Contains(skinId))
            {
                EquippedBotSkin = skinId;
                OnBotSkinChanged?.Invoke(skinId);
                OnStateChanged?.Invoke();
                SaveGame();
                return true;
            }
            if (!SpendGems(gemCost)) return false;
            _unlockedSkins.Add(skinId);
            EquippedBotSkin = skinId;
            OnBotSkinChanged?.Invoke(skinId);
            OnStateChanged?.Invoke();
            SaveGame();
            return true;
        }

        public void ToggleSetting(string settingName)
        {
            switch (settingName)
            {
                case "SFX": SfxEnabled = !SfxEnabled; break;
                case "Music": MusicEnabled = !MusicEnabled; break;
                case "Vibration": VibrationEnabled = !VibrationEnabled; break;
            }
            OnStateChanged?.Invoke();
            SaveGame();
        }

        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            Coins = 150;
            LifetimeCoins = 150;
            Gems = 15;
            GreenScore = 5f;
            TotalRecycledItems = 0;
            CurrentStage = 1;
            GreenPoints = 0;
            SpeedBoostTimer = 0f;
            AdsRemoved = false;
            StarterPackClaimed = false;
            EquippedBotSkin = "Default";
            _unlockedSkins.Clear();
            _unlockedSkins.Add("Default");
            DailyLoginStreak = 0;
            LastDailyClaimDate = "";
            OnBotSkinChanged?.Invoke(EquippedBotSkin);
            OnStateChanged?.Invoke();
            SaveGame();
        }

        public string GetCurrentStageName()
        {
            int idx = Mathf.Clamp(CurrentStage - 1, 0, StageNames.Length - 1);
            return StageNames[idx];
        }

        public double GetNextStageCost()
        {
            if (CurrentStage >= StageUnlockCosts.Length) return 0;
            return StageUnlockCosts[CurrentStage];
        }

        public float GetStageProgress01()
        {
            if (CurrentStage >= StageUnlockCosts.Length) return 1f;
            double cost = StageUnlockCosts[CurrentStage];
            if (cost <= 0) return 1f;
            return Mathf.Clamp01((float)(Coins / cost));
        }

        public static string FormatNumber(double value)
        {
            if (value >= 1e9) return (value / 1e9).ToString("0.##") + "B";
            if (value >= 1e6) return (value / 1e6).ToString("0.##") + "M";
            if (value >= 1e3) return (value / 1e3).ToString("0.##") + "K";
            return Mathf.FloorToInt((float)value).ToString();
        }

        [Serializable]
        private class SavePayload
        {
            public double coins;
            public double lifetimeCoins;
            public int gems;
            public float greenScore;
            public int totalRecycled;
            public int currentStage;
            public int greenPoints;
            public long lastSavedTicks;
            public bool sfxEnabled = true;
            public bool musicEnabled = true;
            public bool vibrationEnabled = true;
            public bool adsRemoved;
            public bool starterPackClaimed;
            public string equippedSkin = "Default";
            public List<string> unlockedSkins = new List<string> { "Default" };
            public int dailyStreak;
            public string lastDailyDate = "";
        }

        public void SaveGame()
        {
            var payload = new SavePayload
            {
                coins = Coins,
                lifetimeCoins = LifetimeCoins,
                gems = Gems,
                greenScore = GreenScore,
                totalRecycled = TotalRecycledItems,
                currentStage = CurrentStage,
                greenPoints = GreenPoints,
                lastSavedTicks = DateTime.UtcNow.Ticks,
                sfxEnabled = SfxEnabled,
                musicEnabled = MusicEnabled,
                vibrationEnabled = VibrationEnabled,
                adsRemoved = AdsRemoved,
                starterPackClaimed = StarterPackClaimed,
                equippedSkin = EquippedBotSkin,
                unlockedSkins = new List<string>(_unlockedSkins),
                dailyStreak = DailyLoginStreak,
                lastDailyDate = LastDailyClaimDate
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(payload));
            PlayerPrefs.Save();
        }

        public void LoadGame()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            try
            {
                var payload = JsonUtility.FromJson<SavePayload>(PlayerPrefs.GetString(SaveKey));
                if (payload == null) return;
                Coins = payload.coins;
                LifetimeCoins = payload.lifetimeCoins;
                Gems = payload.gems;
                GreenScore = payload.greenScore;
                TotalRecycledItems = payload.totalRecycled;
                CurrentStage = Mathf.Max(1, payload.currentStage);
                GreenPoints = payload.greenPoints;

                SfxEnabled = payload.sfxEnabled;
                MusicEnabled = payload.musicEnabled;
                VibrationEnabled = payload.vibrationEnabled;
                AdsRemoved = payload.adsRemoved;
                StarterPackClaimed = payload.starterPackClaimed;
                EquippedBotSkin = string.IsNullOrEmpty(payload.equippedSkin) ? "Default" : payload.equippedSkin;
                DailyLoginStreak = payload.dailyStreak;
                LastDailyClaimDate = payload.lastDailyDate ?? "";

                _unlockedSkins.Clear();
                _unlockedSkins.Add("Default");
                if (payload.unlockedSkins != null)
                {
                    foreach (var s in payload.unlockedSkins)
                    {
                        if (!string.IsNullOrEmpty(s)) _unlockedSkins.Add(s);
                    }
                }

                // Offline earnings (capped at 2 hours, or 4 hours if AdsRemoved)
                if (payload.lastSavedTicks > 0)
                {
                    double maxAway = AdsRemoved ? 14400.0 : 7200.0;
                    double secondsAway = (DateTime.UtcNow - new DateTime(payload.lastSavedTicks, DateTimeKind.Utc)).TotalSeconds;
                    secondsAway = Mathf.Clamp((float)secondsAway, 0f, (float)maxAway);
                    if (secondsAway > 30f)
                    {
                        double offlineRate = 2.0 * CurrentStage * RebirthMultiplier;
                        double earned = secondsAway * offlineRate * 0.5;
                        OfflineCoinsEarnedOnLoad = earned;
                        Coins += earned;
                        LifetimeCoins += earned;
                    }
                }
            }
            catch { /* Ignore corrupted save */ }
        }
    }
}

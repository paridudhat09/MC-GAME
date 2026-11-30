using System;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Central persistent game coordinator owning SaveData, GameState, auto-save timing,
    /// and core currency / stage mutations.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Persistence")]
        [SerializeField] private float _autoSaveIntervalSeconds = 1.5f;

        /// <summary>
        /// Active save state loaded via SaveSystem.
        /// </summary>
        public SaveData Data { get; private set; }

        /// <summary>
        /// Current high-level game loop state.
        /// </summary>
        public GameState CurrentState { get; private set; } = GameState.Boot;

        private float _autoSaveTimer;
        private bool _hasPendingSave;
        private float _pendingSaveDelay;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Data = SaveSystem.Load();
            ApplyDeviceSettings();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _autoSaveTimer += dt;
            if (_hasPendingSave)
            {
                _pendingSaveDelay -= dt;
                if (_pendingSaveDelay <= 0f)
                {
                    _autoSaveTimer = 0f;
                    SaveNow();
                    return;
                }
            }

            if (_autoSaveTimer >= _autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveNow();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveNow();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                SaveNow();
        }

        /// <summary>
        /// Transitions to a new GameState and notifies listeners via EventBus.
        /// </summary>
        public void SetState(GameState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            EventBus.RaiseGameStateChanged(newState);
        }

        /// <summary>
        /// Adds coins to the player's run and lifetime balances and queues fast auto-save.
        /// </summary>
        public void AddCoins(double amount)
        {
            if (amount <= 0 || Data == null) return;
            Data.coins += amount;
            Data.lifetimeCoinsThisRun += amount;
            Data.lifetimeCoinsAllTime += amount;
            EventBus.RaiseCoinsChanged(Data.coins, amount);
            MarkSaveDirty();
        }

        /// <summary>
        /// Attempts to deduct coins; persists immediately on success.
        /// </summary>
        public bool TrySpendCoins(double cost)
        {
            if (cost < 0 || Data == null || Data.coins < cost) return false;
            Data.coins -= cost;
            EventBus.RaiseCoinsChanged(Data.coins, -cost);
            SaveNow();
            return true;
        }

        /// <summary>
        /// Adds premium gems to the player's balance and persists immediately.
        /// </summary>
        public void AddGems(int amount)
        {
            if (amount <= 0 || Data == null) return;
            Data.gems += amount;
            EventBus.RaiseGemsChanged(Data.gems, amount);
            SaveNow();
        }

        /// <summary>
        /// Attempts to spend premium gems and persists immediately on success.
        /// </summary>
        public bool TrySpendGems(int cost)
        {
            if (cost < 0 || Data == null || Data.gems < cost) return false;
            Data.gems -= cost;
            EventBus.RaiseGemsChanged(Data.gems, -cost);
            SaveNow();
            return true;
        }

        /// <summary>
        /// Grants Green Points (typically via Eco Rebirth) and persists immediately.
        /// </summary>
        public void AddGreenPoints(int amount)
        {
            if (amount <= 0 || Data == null) return;
            Data.greenPoints += amount;
            EventBus.RaiseGreenPointsChanged(Data.greenPoints);
            SaveNow();
        }

        /// <summary>
        /// Updates the target FPS and quality settings from SaveData.
        /// </summary>
        public void ApplyDeviceSettings()
        {
            if (Data?.settings == null) return;
            Application.targetFrameRate = Data.settings.targetFps == 30 ? 30 : 60;
            QualitySettings.SetQualityLevel(Mathf.Clamp(Data.settings.qualityLevel, 0, Math.Max(0, QualitySettings.names.Length - 1)), true);
            EventBus.RaiseSettingsChanged();
        }

        /// <summary>
        /// Schedules a debounced background save within ~0.6s so frequent idle ticks persist safely.
        /// </summary>
        public void MarkSaveDirty()
        {
            if (!_hasPendingSave)
            {
                _hasPendingSave = true;
                _pendingSaveDelay = 0.6f;
            }
        }

        /// <summary>
        /// Writes SaveData immediately through SaveSystem.
        /// </summary>
        public void SaveNow()
        {
            _hasPendingSave = false;
            _autoSaveTimer = 0f;
            if (Data != null) SaveSystem.Save(Data);
        }

        /// <summary>
        /// Resets progress to a clean default SaveData while optionally preserving settings/IAP.
        /// </summary>
        public void ResetAllSaveData(bool preservePurchasesAndSettings = false)
        {
            var fresh = SaveData.CreateDefault();
            if (preservePurchasesAndSettings && Data != null)
            {
                fresh.settings = Data.settings;
                fresh.adsRemoved = Data.adsRemoved;
                fresh.starterPackClaimed = Data.starterPackClaimed;
                fresh.unlockedSkins = Data.unlockedSkins;
            }
            Data = fresh;
            SaveNow();
            EventBus.RaiseCoinsChanged(Data.coins, 0);
            EventBus.RaiseGemsChanged(Data.gems, 0);
            EventBus.RaiseGreenPointsChanged(Data.greenPoints);
            EventBus.RaiseSettingsChanged();
        }

        /// <summary>
        /// Loads the provided SaveData directly into active play session and notifies listeners.
        /// </summary>
        public void ApplyCustomSaveData(SaveData customData)
        {
            if (customData == null) return;
            Data = customData;
            SaveNow();
            EventBus.RaiseCoinsChanged(Data.coins, 0);
            EventBus.RaiseGemsChanged(Data.gems, 0);
            EventBus.RaiseGreenPointsChanged(Data.greenPoints);
            EventBus.RaiseGreenScoreChanged(Data.greenScore);
            EventBus.RaiseStageUnlocked(Data.currentStage);
            EventBus.RaiseSettingsChanged();
        }
    }
}

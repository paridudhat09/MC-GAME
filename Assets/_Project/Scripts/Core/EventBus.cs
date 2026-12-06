using System;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// High-level runtime states of the game loop.
    /// </summary>
    public enum GameState
    {
        Boot = 0,
        MainMenu = 1,
        Playing = 2,
        Paused = 3,
        Popup = 4
    }

    /// <summary>
    /// Lightweight static event bus for decoupled communication between core systems and UI.
    /// </summary>
    public static class EventBus
    {
        public static event Action<double, double> OnCoinsChanged;
        public static event Action<double> OnIncomeRateChanged;
        public static event Action<double, bool> OnOfflineEarningsClaimed;
        public static event Action<int, int> OnGemsChanged;
        public static event Action<int> OnGreenPointsChanged;
        public static event Action<float> OnGreenScoreChanged;
        public static event Action<int> OnStageUnlocked;
        public static event Action<string, int> OnMachineUpgraded;
        public static event Action<string, int> OnWorkerUpgraded;
        public static event Action<string, double, int> OnOrderCompleted;
        public static event Action<int> OnShipmentDispatched;
        public static event Action<int> OnDistrictUpgraded;
        public static event Action<int, int> OnRebirth;
        public static event Action<string, string> OnStateCompleted;
        public static event Action<string> OnStateChanged;
        public static event Action<int, string> OnTrophyEarned;
        public static event Action OnGreenIndiaCompleted;
        public static event Action<int> OnNewGamePlusStarted;
        public static event Action OnSettingsChanged;
        public static event Action<int> OnDailyLoginClaimed;
        public static event Action<GameState> OnGameStateChanged;
        public static event Action OnSaveCompleted;
        public static event Action OnQuitRequested;

        public static void RaiseCoinsChanged(double totalCoins, double delta) => OnCoinsChanged?.Invoke(totalCoins, delta);
        public static void RaiseIncomeRateChanged(double incomePerSec) => OnIncomeRateChanged?.Invoke(incomePerSec);
        public static void RaiseOfflineEarningsClaimed(double coinsGained, bool doubled) => OnOfflineEarningsClaimed?.Invoke(coinsGained, doubled);
        public static void RaiseGemsChanged(int totalGems, int delta) => OnGemsChanged?.Invoke(totalGems, delta);
        public static void RaiseGreenPointsChanged(int totalGreenPoints) => OnGreenPointsChanged?.Invoke(totalGreenPoints);
        public static void RaiseGreenScoreChanged(float greenScore) => OnGreenScoreChanged?.Invoke(greenScore);
        public static void RaiseStageUnlocked(int stageNumber) => OnStageUnlocked?.Invoke(stageNumber);
        public static void RaiseMachineUpgraded(string machineId, int newLevel) => OnMachineUpgraded?.Invoke(machineId, newLevel);
        public static void RaiseWorkerUpgraded(string workerId, int newLevel) => OnWorkerUpgraded?.Invoke(workerId, newLevel);
        public static void RaiseOrderCompleted(string orderId, double coinReward, int gemReward) => OnOrderCompleted?.Invoke(orderId, coinReward, gemReward);
        public static void RaiseShipmentDispatched(int totalShipments) => OnShipmentDispatched?.Invoke(totalShipments);
        public static void RaiseDistrictUpgraded(int totalDistrictLevels) => OnDistrictUpgraded?.Invoke(totalDistrictLevels);
        public static void RaiseRebirth(int gainedGp, int totalGp) => OnRebirth?.Invoke(gainedGp, totalGp);
        public static void RaiseStateCompleted(string completedStateId, string unlockedNextStateId) => OnStateCompleted?.Invoke(completedStateId, unlockedNextStateId);
        public static void RaiseStateChanged(string activeStateId) => OnStateChanged?.Invoke(activeStateId);
        public static void RaiseTrophyEarned(int tier, string trophyTitle) => OnTrophyEarned?.Invoke(tier, trophyTitle);
        public static void RaiseGreenIndiaCompleted() => OnGreenIndiaCompleted?.Invoke();
        public static void RaiseNewGamePlusStarted(int newGamePlusLevel) => OnNewGamePlusStarted?.Invoke(newGamePlusLevel);
        public static void RaiseSettingsChanged() => OnSettingsChanged?.Invoke();
        public static void RaiseDailyLoginClaimed(int newStreak) => OnDailyLoginClaimed?.Invoke(newStreak);
        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaiseSaveCompleted() => OnSaveCompleted?.Invoke();
        public static void RaiseQuitRequested() => OnQuitRequested?.Invoke();

        /// <summary>
        /// Clears all subscribers (useful in automated tests or when domain reload is disabled).
        /// </summary>
        public static void ClearAll()
        {
            OnCoinsChanged = null;
            OnIncomeRateChanged = null;
            OnOfflineEarningsClaimed = null;
            OnGemsChanged = null;
            OnGreenPointsChanged = null;
            OnGreenScoreChanged = null;
            OnStageUnlocked = null;
            OnMachineUpgraded = null;
            OnWorkerUpgraded = null;
            OnOrderCompleted = null;
            OnShipmentDispatched = null;
            OnDistrictUpgraded = null;
            OnRebirth = null;
            OnStateCompleted = null;
            OnStateChanged = null;
            OnTrophyEarned = null;
            OnGreenIndiaCompleted = null;
            OnNewGamePlusStarted = null;
            OnSettingsChanged = null;
            OnDailyLoginClaimed = null;
            OnGameStateChanged = null;
            OnSaveCompleted = null;
            OnQuitRequested = null;
        }
    }
}

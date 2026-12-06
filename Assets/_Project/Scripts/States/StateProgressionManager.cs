using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.States
{
    /// <summary>
    /// Manages per-state progression across 36 Indian states/UTs.
    /// Tracks which states are unlocked/completed, computes mastery multiplier
    /// and passive income from completed states. Persists via SaveData.
    /// </summary>
    public class StateProgressionManager : MonoBehaviour
    {
        public static StateProgressionManager Instance { get; private set; }

        private StateCatalogSO _catalog;
        private readonly Dictionary<string, IndianStateSO> _stateMap = new Dictionary<string, IndianStateSO>();
        private readonly Dictionary<int, IndianStateSO> _orderMap = new Dictionary<int, IndianStateSO>();

        /// <summary>Bonus income multiplier per State Mastery Point (e.g. 0.05 = +5% per point).</summary>
        private const float MasteryBonusPerPoint = 0.05f;

        /// <summary>First state ID players start in.</summary>
        public const string StarterStateId = "gujarat";

        public IReadOnlyList<IndianStateSO> AllStates => _catalog != null ? _catalog.states : (IReadOnlyList<IndianStateSO>)Array.Empty<IndianStateSO>();
        public int TotalStateCount => _catalog != null ? _catalog.states.Count : 0;

        // ──────────────── Lifecycle ────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadCatalog();
            EnsureSaveDataInitialized();
        }

        private void OnEnable()
        {
            EventBus.OnGameStateChanged += OnGameStateChangedHandler;
            EventBus.OnStageUnlocked += OnStageUnlockedHandler;
            EventBus.OnRebirth += OnRebirthHandler;
        }

        private void OnDisable()
        {
            EventBus.OnGameStateChanged -= OnGameStateChangedHandler;
            EventBus.OnStageUnlocked -= OnStageUnlockedHandler;
            EventBus.OnRebirth -= OnRebirthHandler;
        }

        /// <summary>Re-syncs starter and active state progress entries after save loads or resets.</summary>
        public void SyncFromSaveData() => EnsureSaveDataInitialized();

        private void OnGameStateChangedHandler(GameState state)
        {
            if (state == GameState.Playing)
                EnsureSaveDataInitialized();
        }

        private void OnStageUnlockedHandler(int stageNumber)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;
            EnsureSaveDataInitialized();
            var entry = GetOrCreateStateEntry(gm.Data.currentStateId);
            if (entry != null)
            {
                entry.unlocked = true;
                if (stageNumber > entry.highestStage)
                    entry.highestStage = stageNumber;
            }
        }

        private void OnRebirthHandler(int _, int __) => EnsureSaveDataInitialized();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[StateProgressionManager]");
            go.AddComponent<StateProgressionManager>();
        }

        // ──────────────── Catalog ────────────────

        private void LoadCatalog()
        {
            _catalog = Resources.Load<StateCatalogSO>("StateCatalog");
            _stateMap.Clear();
            _orderMap.Clear();

            if (_catalog == null)
            {
                Debug.LogWarning("[StateProgressionManager] StateCatalog not found in Resources.");
                return;
            }

            for (int i = 0; i < _catalog.states.Count; i++)
            {
                var s = _catalog.states[i];
                if (s == null) continue;
                if (!string.IsNullOrEmpty(s.stateId))
                    _stateMap[s.stateId] = s;
                _orderMap[s.unlockOrder] = s;
            }
        }

        // ──────────────── Save Data Bootstrap ────────────────

        private void EnsureSaveDataInitialized()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            // Ensure first state is unlocked
            if (gm.Data.stateProgress == null)
                gm.Data.stateProgress = new List<StateProgressEntry>();

            if (string.IsNullOrEmpty(gm.Data.currentStateId))
                gm.Data.currentStateId = StarterStateId;

            var starter = GetOrCreateStateEntry(StarterStateId);
            if (starter != null && !starter.unlocked)
            {
                starter.unlocked = true;
                starter.highestStage = Math.Max(1, starter.highestStage);
            }

            var current = GetOrCreateStateEntry(gm.Data.currentStateId);
            if (current != null)
            {
                current.unlocked = true;
                current.highestStage = Math.Max(current.highestStage, Math.Max(1, gm.Data.currentStage));
            }

            RecalculateCompletionCount();
            if (IsAllIndiaGreen())
            {
                gm.Data.greenIndiaCompleted = true;
                gm.Data.greenScore = 100f;
            }
        }

        // ──────────────── Lookups ────────────────

        /// <summary>Get state data SO by id.</summary>
        public IndianStateSO GetState(string stateId)
        {
            if (string.IsNullOrEmpty(stateId)) return null;
            return _stateMap.TryGetValue(stateId, out var s) ? s : null;
        }

        /// <summary>Get state data SO by unlock order (1-36).</summary>
        public IndianStateSO GetStateByOrder(int order)
        {
            return _orderMap.TryGetValue(order, out var s) ? s : null;
        }

        /// <summary>Get the currently active state data.</summary>
        public IndianStateSO GetCurrentState()
        {
            var gm = GameManager.Instance;
            string id = gm != null && gm.Data != null ? gm.Data.currentStateId : StarterStateId;
            return GetState(id);
        }

        // ──────────────── State Progress Entries ────────────────

        /// <summary>Get or create save entry for a state.</summary>
        public StateProgressEntry GetOrCreateStateEntry(string stateId)
        {
            if (string.IsNullOrEmpty(stateId)) return null;
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return null;

            for (int i = 0; i < gm.Data.stateProgress.Count; i++)
            {
                if (gm.Data.stateProgress[i].stateId == stateId)
                    return gm.Data.stateProgress[i];
            }

            var created = new StateProgressEntry
            {
                stateId = stateId,
                highestStage = 0,
                completed = false,
                unlocked = false,
                lifetimeCoinsInState = 0.0
            };
            gm.Data.stateProgress.Add(created);
            return created;
        }

        /// <summary>Get save entry without creating (read-only query).</summary>
        public StateProgressEntry GetStateEntry(string stateId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || string.IsNullOrEmpty(stateId)) return null;

            for (int i = 0; i < gm.Data.stateProgress.Count; i++)
            {
                if (gm.Data.stateProgress[i].stateId == stateId)
                    return gm.Data.stateProgress[i];
            }
            return null;
        }

        // ──────────────── Status Queries ────────────────

        public bool IsStateUnlocked(string stateId)
        {
            var entry = GetStateEntry(stateId);
            return entry != null && entry.unlocked;
        }

        public bool IsStateCompleted(string stateId)
        {
            var entry = GetStateEntry(stateId);
            return entry != null && entry.completed;
        }

        public bool IsCurrentState(string stateId)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Data != null && gm.Data.currentStateId == stateId;
        }

        /// <summary>Count of fully completed states.</summary>
        public int GetCompletedStateCount()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return 0;
            return gm.Data.stateCompletionCount;
        }

        /// <summary>True when all 36 states are completed — triggers Green India!</summary>
        public bool IsAllIndiaGreen()
        {
            return TotalStateCount > 0 && GetCompletedStateCount() >= TotalStateCount;
        }

        // ──────────────── Economy Multipliers ────────────────

        /// <summary>
        /// Permanent income multiplier from State Mastery Points:
        /// 1.0 + (masteryPoints × 0.05). Each completed state gives +1 mastery point.
        /// </summary>
        public double GetStateMasteryMultiplier()
        {
            var gm = GameManager.Instance;
            int pts = gm != null && gm.Data != null ? Math.Max(0, gm.Data.stateMasteryPoints) : 0;
            return 1.0 + pts * (double)MasteryBonusPerPoint;
        }

        /// <summary>
        /// Cost multiplier for the currently active state's difficulty tier.
        /// Applied to stage unlock costs, machine costs, etc.
        /// </summary>
        public float GetCurrentCostMultiplier()
        {
            var state = GetCurrentState();
            return state != null ? state.costMultiplier : 1.0f;
        }

        /// <summary>
        /// Income multiplier for the currently active state's difficulty tier.
        /// Higher difficulty states give more income per machine level.
        /// </summary>
        public float GetCurrentIncomeMultiplier()
        {
            var state = GetCurrentState();
            return state != null ? state.incomeMultiplier : 1.0f;
        }

        /// <summary>
        /// Specialty bonus percentage for the currently active state (applied to export & order rewards).
        /// </summary>
        public float GetCurrentSpecialtyBonusPercent()
        {
            var state = GetCurrentState();
            return state != null ? Mathf.Max(0f, state.specialtyBonusPercent) : 0f;
        }

        /// <summary>Multiplier from active state's specialty bonus (e.g. 1.10 to 1.25).</summary>
        public double GetSpecialtyExportMultiplier()
        {
            return 1.0 + GetCurrentSpecialtyBonusPercent() / 100.0;
        }

        /// <summary>
        /// True when the active state has reached Stage 10 and hasn't been completed yet.
        /// </summary>
        public bool CanCompleteCurrentState()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;
            return gm.Data.currentStage >= 10 && !IsStateCompleted(gm.Data.currentStateId);
        }
        /// <summary>
        /// Total passive income/sec from all completed states combined.
        /// Provides a steady trickle even while grinding a new state.
        /// </summary>
        public double GetCompletedStatesPassiveIncome()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || _catalog == null) return 0.0;

            double total = 0.0;
            for (int i = 0; i < gm.Data.stateProgress.Count; i++)
            {
                var entry = gm.Data.stateProgress[i];
                if (entry == null || !entry.completed) continue;

                var stateData = GetState(entry.stateId);
                if (stateData != null)
                    total += stateData.passiveIncomePerSec;
            }
            return total;
        }

        // ──────────────── State Completion & Per-State Transition (M14) ────────────────

        /// <summary>
        /// Snapshots the active state's factory setup (stage, coins, machines, workers) into SaveData.
        /// </summary>
        public void SnapshotActiveStateToSave()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || string.IsNullOrEmpty(gm.Data.currentStateId))
                return;

            var entry = GetOrCreateStateEntry(gm.Data.currentStateId);
            if (entry == null) return;

            entry.unlocked = true;
            entry.hasSnapshot = true;
            entry.currentStage = Math.Max(1, gm.Data.currentStage);
            entry.highestStage = Math.Max(entry.highestStage, entry.currentStage);
            entry.coins = gm.Data.coins;
            entry.lifetimeCoinsThisRun = gm.Data.lifetimeCoinsThisRun;
            entry.lifetimeCoinsInState = Math.Max(entry.lifetimeCoinsInState, gm.Data.lifetimeCoinsThisRun);
            entry.starterBuildStep = gm.Data.starterBuildStep;
            entry.automationUnlocked = gm.Data.automationUnlocked;
            entry.machines = CloneLevelList(gm.Data.machines);
            entry.workers = CloneLevelList(gm.Data.workers);
        }

        /// <summary>
        /// Marks current state as completed, awards Mastery Point, unlocks next state,
        /// and raises OnStateCompleted for celebration/travel UI.
        /// </summary>
        public bool TryCompleteCurrentState()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            var entry = GetOrCreateStateEntry(gm.Data.currentStateId);
            if (entry == null || entry.completed) return false;

            if (gm.Data.currentStage < 10) return false;

            entry.completed = true;
            entry.highestStage = 10;
            SnapshotActiveStateToSave();

            gm.Data.stateMasteryPoints++;
            RecalculateCompletionCount();
            bool allGreen = IsAllIndiaGreen();
            gm.Data.greenScore = allGreen ? 100f : Mathf.Min(100f, gm.Data.greenScore + 5f);
            if (allGreen)
                gm.Data.greenIndiaCompleted = true;

            string completedId = gm.Data.currentStateId;
            string unlockedNextId = null;

            var currentData = GetState(completedId);
            if (currentData != null)
            {
                int nextOrder = currentData.unlockOrder + 1;
                var nextState = GetStateByOrder(nextOrder);
                if (nextState != null)
                {
                    unlockedNextId = nextState.stateId;
                    var nextEntry = GetOrCreateStateEntry(unlockedNextId);
                    if (nextEntry != null)
                    {
                        nextEntry.unlocked = true;
                        nextEntry.highestStage = Math.Max(1, nextEntry.highestStage);
                    }
                }
            }

            TrophyManager.Instance?.EvaluateAndAwardTrophies(true);
            ScrapRecyclingFactoryTycoon.Economy.EconomyManager.Instance?.SyncFromSaveData();
            gm.SaveNow();
            EventBus.RaiseGreenScoreChanged(gm.Data.greenScore);
            EventBus.RaiseStateCompleted(completedId, unlockedNextId);
            if (allGreen)
                EventBus.RaiseGreenIndiaCompleted();
            return true;
        }

        /// <summary>
        /// Switches active gameplay to targetStateId (unlocked or completed):
        /// snapshots the outgoing state, resets/restores per-state factory data, and notifies systems.
        /// </summary>
        public bool TryTransitionToState(string targetStateId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || string.IsNullOrEmpty(targetStateId))
                return false;

            var targetData = GetState(targetStateId);
            if (targetData == null) return false;

            var targetEntry = GetOrCreateStateEntry(targetStateId);
            if (targetEntry == null || (!targetEntry.unlocked && !targetEntry.completed && targetStateId != StarterStateId))
                return false;

            if (gm.Data.currentStateId == targetStateId)
                return true;

            SnapshotActiveStateToSave();

            gm.Data.currentStateId = targetStateId;
            targetEntry.unlocked = true;

            if (targetEntry.hasSnapshot && targetEntry.machines != null && targetEntry.machines.Count > 0)
            {
                gm.Data.currentStage = Math.Max(1, targetEntry.currentStage);
                gm.Data.coins = targetEntry.coins;
                gm.Data.lifetimeCoinsThisRun = Math.Max(500.0, targetEntry.lifetimeCoinsThisRun);
                gm.Data.starterBuildStep = targetEntry.starterBuildStep;
                gm.Data.automationUnlocked = targetEntry.automationUnlocked;
                gm.Data.machines = CloneLevelList(targetEntry.machines);
                gm.Data.workers = CloneLevelList(targetEntry.workers);
            }
            else
            {
                // Fresh factory initialization in new state
                gm.Data.currentStage = 1;
                gm.Data.coins = 500.0;
                gm.Data.lifetimeCoinsThisRun = 500.0;
                gm.Data.starterBuildStep = 0;
                gm.Data.automationUnlocked = false;
                gm.Data.machines = new List<LevelEntry>();
                gm.Data.workers = new List<LevelEntry>();
                targetEntry.currentStage = 1;
                targetEntry.highestStage = Math.Max(1, targetEntry.highestStage);
            }

            ScrapRecyclingFactoryTycoon.Economy.EconomyManager.Instance?.SyncFromSaveData();
            gm.SaveNow();

            EventBus.RaiseCoinsChanged(gm.Data.coins, 0);
            EventBus.RaiseStageUnlocked(gm.Data.currentStage);
            EventBus.RaiseStateChanged(targetStateId);
            return true;
        }

        private static List<LevelEntry> CloneLevelList(List<LevelEntry> src)
        {
            var copy = new List<LevelEntry>();
            if (src == null) return copy;
            for (int i = 0; i < src.Count; i++)
            {
                var item = src[i];
                if (item == null) continue;
                copy.Add(new LevelEntry
                {
                    id = item.id,
                    level = item.level,
                    unlocked = item.unlocked
                });
            }
            return copy;
        }

        /// <summary>
        /// Gets the next unlocked-but-incomplete state the player should go to.
        /// </summary>
        public IndianStateSO GetNextAvailableState()
        {
            if (_catalog == null) return null;

            for (int order = 1; order <= _catalog.states.Count; order++)
            {
                var state = GetStateByOrder(order);
                if (state == null) continue;
                var entry = GetStateEntry(state.stateId);
                if (entry != null && entry.unlocked && !entry.completed)
                    return state;
            }
            return null;
        }

        // ──────────────── New Game+ (M15) ────────────────

        public int GetNewGamePlusLevel()
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Data != null ? Math.Max(0, gm.Data.newGamePlusLevel) : 0;
        }

        /// <summary>Cost difficulty multiplier for New Game+ cycles (2x per NG+ level).</summary>
        public float GetNewGamePlusCostMultiplier()
        {
            int level = GetNewGamePlusLevel();
            return level <= 0 ? 1f : Mathf.Pow(2f, level);
        }

        /// <summary>Income and export reward boost for New Game+ cycles (+150% per NG+ level).</summary>
        public float GetNewGamePlusRewardMultiplier()
        {
            int level = GetNewGamePlusLevel();
            return level <= 0 ? 1f : 1f + level * 1.5f;
        }

        /// <summary>
        /// Restarts all 36 states from Gujarat Stage 1 at higher difficulty &amp; rewards
        /// while permanently preserving Rebirth GP, State Mastery, Skins &amp; Trophies.
        /// </summary>
        public bool StartNewGamePlus()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            gm.Data.newGamePlusLevel = Math.Max(0, gm.Data.newGamePlusLevel) + 1;
            gm.Data.greenIndiaCompleted = false;
            gm.Data.stateCompletionCount = 0;
            gm.Data.greenScore = 5f;
            gm.Data.currentStateId = StarterStateId;
            gm.Data.currentStage = 1;
            gm.Data.coins = 500.0;
            gm.Data.lifetimeCoinsThisRun = 500.0;
            gm.Data.starterBuildStep = 0;
            gm.Data.automationUnlocked = false;
            gm.Data.machines = new List<LevelEntry>();
            gm.Data.workers = new List<LevelEntry>();
            gm.Data.activeOrders = new List<BuyerOrderEntry>();

            if (gm.Data.stateProgress == null)
                gm.Data.stateProgress = new List<StateProgressEntry>();
            gm.Data.stateProgress.Clear();

            var starter = GetOrCreateStateEntry(StarterStateId);
            if (starter != null)
            {
                starter.unlocked = true;
                starter.completed = false;
                starter.highestStage = 1;
                starter.hasSnapshot = false;
                starter.currentStage = 1;
                starter.coins = 500.0;
                starter.lifetimeCoinsThisRun = 500.0;
                starter.starterBuildStep = 0;
                starter.automationUnlocked = false;
            }

            ScrapRecyclingFactoryTycoon.Economy.EconomyManager.Instance?.SyncFromSaveData();
            TrophyManager.Instance?.SyncFromSaveData();
            AudioManager.Instance?.PlayDefaultMusic();
            gm.SaveNow();

            EventBus.RaiseCoinsChanged(gm.Data.coins, 0);
            EventBus.RaiseStageUnlocked(1);
            EventBus.RaiseGreenScoreChanged(gm.Data.greenScore);
            EventBus.RaiseStateChanged(StarterStateId);
            EventBus.RaiseNewGamePlusStarted(gm.Data.newGamePlusLevel);
            return true;
        }

        private void RecalculateCompletionCount()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.stateProgress == null) return;

            int count = 0;
            for (int i = 0; i < gm.Data.stateProgress.Count; i++)
            {
                var e = gm.Data.stateProgress[i];
                if (e != null && e.completed && (_stateMap.Count == 0 || _stateMap.ContainsKey(e.stateId)))
                    count++;
            }
            gm.Data.stateCompletionCount = count;
        }

        // ──────────────── Trophy Checks ────────────────

        /// <summary>Returns trophy tier: 0=none, 1=Bronze(10), 2=Silver(20), 3=Gold(30), 4=Diamond(36).</summary>
        public int GetTrophyTier()
        {
            if (TrophyManager.Instance != null)
                return TrophyManager.Instance.GetHighestTier();

            int count = GetCompletedStateCount();
            if (count >= TotalStateCount && TotalStateCount > 0) return 4; // Diamond
            if (count >= 30) return 3; // Gold
            if (count >= 20) return 2; // Silver
            if (count >= 10) return 1; // Bronze
            return 0;
        }

        public string GetTrophyName()
        {
            if (TrophyManager.Instance != null)
                return TrophyManager.Instance.GetHighestTrophyName();

            switch (GetTrophyTier())
            {
                case 1: return "Bronze Recycler";
                case 2: return "Silver Recycler";
                case 3: return "Gold Recycler";
                case 4: return "Master Recycler of India";
                default: return "";
            }
        }
    }
}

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

        // ──────────────── State Completion (wired in M14) ────────────────

        /// <summary>
        /// Marks current state as completed, awards Mastery Point, and unlocks next state.
        /// Called when player reaches Stage 10 in the active state. Full transition logic in M14.
        /// </summary>
        public bool TryCompleteCurrentState()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            var entry = GetOrCreateStateEntry(gm.Data.currentStateId);
            if (entry == null || entry.completed) return false;

            // Must be at Stage 10 to complete
            if (gm.Data.currentStage < 10) return false;

            entry.completed = true;
            entry.highestStage = 10;
            gm.Data.stateCompletionCount++;
            gm.Data.stateMasteryPoints++;

            // Unlock next state in order
            var currentData = GetState(gm.Data.currentStateId);
            if (currentData != null)
            {
                int nextOrder = currentData.unlockOrder + 1;
                var nextState = GetStateByOrder(nextOrder);
                if (nextState != null)
                {
                    var nextEntry = GetOrCreateStateEntry(nextState.stateId);
                    if (nextEntry != null)
                    {
                        nextEntry.unlocked = true;
                        if (nextEntry.highestStage < 1) nextEntry.highestStage = 1;
                    }
                }
            }

            gm.SaveNow();
            return true;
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

        // ──────────────── Trophy Checks ────────────────

        /// <summary>Returns trophy tier: 0=none, 1=Bronze(10), 2=Silver(20), 3=Gold(30), 4=Diamond(36).</summary>
        public int GetTrophyTier()
        {
            int count = GetCompletedStateCount();
            if (count >= TotalStateCount && TotalStateCount > 0) return 4; // Diamond
            if (count >= 30) return 3; // Gold
            if (count >= 20) return 2; // Silver
            if (count >= 10) return 1; // Bronze
            return 0;
        }

        public string GetTrophyName()
        {
            switch (GetTrophyTier())
            {
                case 1: return "🥉 Bronze Recycler";
                case 2: return "🥈 Silver Recycler";
                case 3: return "🥇 Gold Recycler";
                case 4: return "💎 Master Recycler of India";
                default: return "";
            }
        }
    }
}

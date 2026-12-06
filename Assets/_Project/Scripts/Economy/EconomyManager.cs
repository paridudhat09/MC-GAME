using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.States;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// Persistent core economy service managing ScriptableObject-driven machine/worker/stage
    /// progression, 0.1s zero-GC idle income ticking, XP leveling, 2x boost timer, and Rebirth math.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [Header("Balancing Data")]
        [SerializeField] private EconomyConfigSO _config;
        [SerializeField] private List<MachineDataSO> _machines = new List<MachineDataSO>();
        [SerializeField] private List<WorkerDataSO> _workers = new List<WorkerDataSO>();
        [SerializeField] private List<StageDataSO> _stages = new List<StageDataSO>();

        private readonly Dictionary<string, MachineDataSO> _machineMap = new Dictionary<string, MachineDataSO>();
        private readonly Dictionary<string, WorkerDataSO> _workerMap = new Dictionary<string, WorkerDataSO>();
        private readonly Dictionary<string, LevelEntry> _machineSaveCache = new Dictionary<string, LevelEntry>();
        private readonly Dictionary<string, LevelEntry> _workerSaveCache = new Dictionary<string, LevelEntry>();
        private readonly Dictionary<string, LevelEntry> _districtSaveCache = new Dictionary<string, LevelEntry>();

        public struct CityDistrictProfile
        {
            public string id;
            public string displayName;
            public string description;
            public int unlockStage;
            public double baseCost;
            public float costGrowth;
            public double bonusPerLevel;
            public float greenScorePerLevel;
            public int maxLevel;
        }

        private static readonly CityDistrictProfile[] CityDistrictProfiles =
        {
            new CityDistrictProfile
            {
                id = "city_suburbs", displayName = "Clean Suburbs",
                description = "Automated neighborhood pickup routes & curbside eco hubs.",
                unlockStage = 1, baseCost = 2500.0, costGrowth = 1.45f,
                bonusPerLevel = 0.08, greenScorePerLevel = 3f, maxLevel = 25
            },
            new CityDistrictProfile
            {
                id = "city_harbor", displayName = "Eco Harbor District",
                description = "Clean container port receiving export crates by barge.",
                unlockStage = 3, baseCost = 45000.0, costGrowth = 1.50f,
                bonusPerLevel = 0.12, greenScorePerLevel = 4f, maxLevel = 25
            },
            new CityDistrictProfile
            {
                id = "city_solar", displayName = "Solar Tech Park",
                description = "Zero-emission industrial campus powered by solar & wind.",
                unlockStage = 6, baseCost = 15000000.0, costGrowth = 1.55f,
                bonusPerLevel = 0.18, greenScorePerLevel = 5f, maxLevel = 25
            },
            new CityDistrictProfile
            {
                id = "city_metro", displayName = "Green Metropolis",
                description = "Circular city towers running on 100% recycled metals & polymers.",
                unlockStage = 8, baseCost = 450000000.0, costGrowth = 1.60f,
                bonusPerLevel = 0.25, greenScorePerLevel = 6f, maxLevel = 25
            }
        };

        private float _tickTimer;
        private double _cachedBaseIncomePerSec;
        private double _cachedTotalIncomePerSec;
        private bool _ratesDirty = true;

        public EconomyConfigSO Config => _config;
        public IReadOnlyList<MachineDataSO> Machines => _machines;
        public IReadOnlyList<WorkerDataSO> Workers => _workers;
        public IReadOnlyList<StageDataSO> Stages => _stages;

        /// <summary>
        /// Permanent idle income/sec excluding temporary ad boost (used for offline earnings).
        /// </summary>
        public double BaseIdleIncomePerSec
        {
            get
            {
                if (_ratesDirty) RecalculateRates();
                return _cachedBaseIncomePerSec;
            }
        }

        /// <summary>
        /// Active idle income/sec including Rebirth GP multiplier and active 2x boost.
        /// </summary>
        public double TotalIncomePerSec
        {
            get
            {
                if (_ratesDirty) RecalculateRates();
                return _cachedTotalIncomePerSec;
            }
        }

        public bool Is2xBoostActive
        {
            get
            {
                var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
                return d != null && d.boost2xRemainingSeconds > 0f;
            }
        }

        public float BoostRemainingSeconds
        {
            get
            {
                var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
                return d != null ? Mathf.Max(0f, d.boost2xRemainingSeconds) : 0f;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SyncMissingFromCatalogResource();
            BuildLookupTables();
            RebuildSaveCaches();
            RecalculateRates();
        }

        private void SyncMissingFromCatalogResource()
        {
            var cat = Resources.Load<EconomyCatalogSO>("EconomyCatalog");
            if (cat == null) return;
            if (_config == null && cat.config != null) _config = cat.config;
            if (cat.machines != null && _machines.Count < cat.machines.Count)
                _machines = new List<MachineDataSO>(cat.machines);
            if (cat.workers != null && _workers.Count < cat.workers.Count)
                _workers = new List<WorkerDataSO>(cat.workers);
            if (cat.stages != null && _stages.Count < cat.stages.Count)
                _stages = new List<StageDataSO>(cat.stages);
        }

        private void OnEnable()
        {
            EventBus.OnGreenPointsChanged += OnGreenPointsChanged;
            EventBus.OnStageUnlocked += OnStageChanged;
            EventBus.OnRebirth += OnRebirthHandler;
            EventBus.OnStateChanged += OnActiveStateChanged;
            EventBus.OnGameStateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventBus.OnGreenPointsChanged -= OnGreenPointsChanged;
            EventBus.OnStageUnlocked -= OnStageChanged;
            EventBus.OnRebirth -= OnRebirthHandler;
            EventBus.OnStateChanged -= OnActiveStateChanged;
            EventBus.OnGameStateChanged -= OnStateChanged;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (gm.Data.boost2xRemainingSeconds > 0f)
            {
                gm.Data.boost2xRemainingSeconds = Mathf.Max(0f, gm.Data.boost2xRemainingSeconds - dt);
                if (gm.Data.boost2xRemainingSeconds <= 0f)
                {
                    MarkRatesDirtyAndNotify();
                }
            }

            float interval = _config != null ? _config.tickIntervalSeconds : 0.1f;
            _tickTimer += dt;
            if (_tickTimer < interval)
                return;

            int ticks = Mathf.Min(10, (int)(_tickTimer / interval));
            _tickTimer -= ticks * interval;

            // Passive idle coins activate once player completes starter setup & unlocks Automation in Shop
            if (!gm.Data.automationUnlocked || gm.Data.starterBuildStep < 2)
                return;

            double rate = TotalIncomePerSec;
            if (rate <= 0.0) return;

            double earned = rate * (ticks * interval);
            if (earned > 0.0)
            {
                gm.AddCoins(earned);
                GrantXp(earned);
            }
        }

        /// <summary>
        /// Replaces ScriptableObject lists dynamically (useful for tests or editor tooling).
        /// </summary>
        public void ConfigureCatalog(EconomyConfigSO config, List<MachineDataSO> machines, List<WorkerDataSO> workers, List<StageDataSO> stages)
        {
            _config = config;
            if (machines != null) _machines = machines;
            if (workers != null) _workers = workers;
            if (stages != null) _stages = stages;
            BuildLookupTables();
            RebuildSaveCaches();
            MarkRatesDirtyAndNotify();
        }

        /// <summary>
        /// Ensures SaveData caches match current GameManager.Data after loads/resets.
        /// </summary>
        public void SyncFromSaveData()
        {
            RebuildSaveCaches();
            StateProgressionManager.Instance?.SyncFromSaveData();
            MarkRatesDirtyAndNotify();
        }

        public MachineDataSO GetMachineData(string machineId)
        {
            return !string.IsNullOrEmpty(machineId) && _machineMap.TryGetValue(machineId, out var m) ? m : null;
        }

        public WorkerDataSO GetWorkerData(string workerId)
        {
            return !string.IsNullOrEmpty(workerId) && _workerMap.TryGetValue(workerId, out var w) ? w : null;
        }

        public StageDataSO GetStageData(int stageNumber)
        {
            for (int i = 0; i < _stages.Count; i++)
            {
                if (_stages[i] != null && _stages[i].stageNumber == stageNumber)
                    return _stages[i];
            }
            return null;
        }

        public int GetMachineLevel(string machineId)
        {
            return GetOrCreateMachineEntry(machineId)?.level ?? 0;
        }

        public bool IsMachineUnlocked(string machineId)
        {
            var data = GetMachineData(machineId);
            var gm = GameManager.Instance;
            if (data == null || gm == null || gm.Data == null) return false;
            if (gm.Data.currentStage < data.unlockStage) return false;
            var entry = GetOrCreateMachineEntry(machineId);
            return entry != null && (entry.unlocked || entry.level > 0);
        }

        public LevelEntry GetWorkerEntry(string workerId)
        {
            return GetOrCreateWorkerEntry(workerId);
        }

        /// <summary>Cost multiplier from active Indian state's tier and New Game+ difficulty (1.0x baseline).</summary>
        public float GetActiveStateCostMultiplier()
        {
            var spm = StateProgressionManager.Instance;
            float baseMult = spm != null ? Mathf.Max(1f, spm.GetCurrentCostMultiplier()) : 1.0f;
            float ngPlusMult = spm != null ? Mathf.Max(1f, spm.GetNewGamePlusCostMultiplier()) : 1.0f;
            return baseMult * ngPlusMult;
        }

        /// <summary>Returns stage unlock cost scaled by the active state's difficulty tier.</summary>
        public double GetStageUnlockCost(int nextStage)
        {
            var stageData = GetStageData(nextStage);
            double baseCost = stageData != null ? stageData.unlockCost : 1000.0 * Math.Pow(8.0, nextStage - 2);
            return Math.Ceiling(baseCost * GetActiveStateCostMultiplier());
        }

        public double GetBulkUpgradeCost(string machineId, int count)
        {
            var data = GetMachineData(machineId);
            if (data == null) return 0.0;
            int lvl = GetMachineLevel(machineId);
            return Math.Ceiling(data.GetBulkUpgradeCost(lvl, count) * GetActiveStateCostMultiplier());
        }

        public int GetMaxAffordableLevels(string machineId)
        {
            var data = GetMachineData(machineId);
            var gm = GameManager.Instance;
            if (data == null || gm == null || gm.Data == null) return 0;
            if (gm.Data.currentStage < data.unlockStage) return 0;

            float mult = GetActiveStateCostMultiplier();
            int lvl = GetMachineLevel(machineId);
            int remaining = Mathf.Max(0, data.maxLevel - lvl);
            int est = data.GetMaxAffordableCount(lvl, gm.Data.coins / mult);
            while (est < remaining && GetBulkUpgradeCost(machineId, est + 1) <= gm.Data.coins)
                est++;
            while (est > 0 && GetBulkUpgradeCost(machineId, est) > gm.Data.coins)
                est--;
            return est;
        }

        /// <summary>Returns hire/upgrade cost for a worker scaled by the active state's difficulty tier.</summary>
        public double GetWorkerActionCost(string workerId)
        {
            var data = GetWorkerData(workerId);
            var entry = GetOrCreateWorkerEntry(workerId);
            if (data == null || entry == null) return 0.0;
            return Math.Ceiling(data.GetActionCost(entry.level, entry.unlocked) * GetActiveStateCostMultiplier());
        }

        /// <summary>
        /// Upgrades or unlocks a machine by count levels (x1 / x10 / x100 / Max).
        /// </summary>
        public bool TryUpgradeMachine(string machineId, int count = 1)
        {
            var gm = GameManager.Instance;
            var data = GetMachineData(machineId);
            if (gm == null || gm.Data == null || data == null || count <= 0)
                return false;

            if (gm.Data.currentStage < data.unlockStage)
                return false;
            if (machineId == "sorter" && gm.Data.starterBuildStep < 2)
                return false;
            if (machineId == "dock_packer" && gm.Data.starterBuildStep < 1)
                return false;

            var entry = GetOrCreateMachineEntry(machineId);
            int remaining = Mathf.Max(0, data.maxLevel - entry.level);
            int actualCount = Mathf.Min(count, remaining);
            if (actualCount <= 0)
                return false;

            double cost = GetBulkUpgradeCost(machineId, actualCount);
            if (!gm.TrySpendCoins(cost))
                return false;

            entry.unlocked = true;
            entry.level += actualCount;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("upgrade");

            EventBus.RaiseMachineUpgraded(machineId, entry.level);
            MarkRatesDirtyAndNotify();
            gm.SaveNow();
            return true;
        }

        /// <summary>
        /// Hires (unlocks) or upgrades a worker bot if stage &amp; coins allow.
        /// </summary>
        public bool TryHireOrUpgradeWorker(string workerId)
        {
            var gm = GameManager.Instance;
            var data = GetWorkerData(workerId);
            if (gm == null || gm.Data == null || data == null)
                return false;

            if (gm.Data.currentStage < data.unlockStage)
                return false;

            var entry = GetOrCreateWorkerEntry(workerId);
            if (entry.unlocked && entry.level >= data.maxLevel)
                return false;

            double cost = GetWorkerActionCost(workerId);
            if (!gm.TrySpendCoins(cost))
                return false;

            if (!entry.unlocked)
            {
                entry.unlocked = true;
                entry.level = Math.Max(1, entry.level);
            }
            else
            {
                entry.level++;
            }

            if (workerId == "collector" && gm.Data.starterBuildStep >= 2 && !gm.Data.automationUnlocked)
                gm.Data.automationUnlocked = true;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("upgrade");

            EventBus.RaiseWorkerUpgraded(workerId, entry.level);
            MarkRatesDirtyAndNotify();
            gm.SaveNow();
            return true;
        }

        /// <summary>
        /// Unlocks the next factory stage if sufficient coins exist.
        /// </summary>
        public bool TryUnlockNextStage()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            int nextStage = gm.Data.currentStage + 1;
            if (nextStage > 10) return false;

            double cost = GetStageUnlockCost(nextStage);
            if (!gm.TrySpendCoins(cost))
                return false;

            gm.Data.currentStage = nextStage;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("stage_unlock");

            EventBus.RaiseStageUnlocked(nextStage);
            MarkRatesDirtyAndNotify();
            gm.SaveNow();
            return true;
        }

        /// <summary>
        /// Activates or extends the 2x temporary income boost.
        /// </summary>
        public void Activate2xBoost(float durationSeconds)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || durationSeconds <= 0f) return;

            bool wasActive = Is2xBoostActive;
            gm.Data.boost2xRemainingSeconds += durationSeconds;
            if (!wasActive)
                MarkRatesDirtyAndNotify();
            gm.SaveNow();
        }

        /// <summary>
        /// Computes permanent Rebirth multiplier: 1 + 0.10 * totalGreenPoints.
        /// </summary>
        public double GetRebirthIncomeMultiplier()
        {
            var gm = GameManager.Instance;
            int gp = gm != null && gm.Data != null ? Math.Max(0, gm.Data.greenPoints) : 0;
            float perPoint = _config != null ? _config.greenPointBonusPerPoint : 0.10f;
            return 1.0 + gp * (double)perPoint;
        }

        /// <summary>
        /// Computes aggregate worker multiplier: 1 + sum(worker bonus fractions).
        /// </summary>
        public double GetWorkerBonusMultiplier()
        {
            double bonus = 1.0;
            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (w == null) continue;
                var entry = GetOrCreateWorkerEntry(w.workerId);
                if (entry != null)
                    bonus += w.GetIncomeBonusFraction(entry.level, entry.unlocked);
            }
            return bonus;
        }

        /// <summary>
        /// Previews Green Points gained from Eco Rebirth using Master Plan formula:
        /// GP_gain = floor(sqrt(lifetimeCoinsThisRun / 1e9) * stageBonus).
        /// </summary>
        public int PreviewRebirthGreenPoints()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return 0;

            double divisor = _config != null && _config.rebirthLifetimeDivisor > 0 ? _config.rebirthLifetimeDivisor : 1e9;
            var stageData = GetStageData(gm.Data.currentStage);
            double stageBonus = stageData != null ? stageData.rebirthStageBonus : 1.0;

            double ratio = Math.Max(0.0, gm.Data.lifetimeCoinsThisRun) / divisor;
            return (int)Math.Floor(Math.Sqrt(ratio) * stageBonus);
        }

        public bool CanRebirth()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;
            int minStage = _config != null ? _config.rebirthMinStage : 10;
            return gm.Data.currentStage >= minStage && PreviewRebirthGreenPoints() >= 1;
        }

        /// <summary>
        /// Executes Eco Rebirth: grants Green Points for permanent income multiplier boost,
        /// preserves Gems, Settings & All-Time Stats, and restarts run at Stage 1 cleanly.
        /// </summary>
        public bool TryPerformRebirth()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || !CanRebirth())
                return false;

            int gainedGp = PreviewRebirthGreenPoints();
            int newTotalGp = gm.Data.greenPoints + gainedGp;
            int newRebirthCount = gm.Data.rebirthCount + 1;
            int keepGems = gm.Data.gems;
            double keepAllTimeCoins = gm.Data.lifetimeCoinsAllTime;
            int keepOrders = gm.Data.totalOrdersCompleted;
            string keepStateId = gm.Data.currentStateId;
            int keepStateCompletions = gm.Data.stateCompletionCount;
            int keepStateMastery = gm.Data.stateMasteryPoints;
            var keepStateProgress = gm.Data.stateProgress;

            gm.ResetAllSaveData(true);

            gm.Data.greenPoints = newTotalGp;
            gm.Data.rebirthCount = newRebirthCount;
            gm.Data.gems = keepGems;
            gm.Data.lifetimeCoinsAllTime = keepAllTimeCoins;
            gm.Data.totalOrdersCompleted = keepOrders;
            gm.Data.currentStateId = string.IsNullOrEmpty(keepStateId) ? StateProgressionManager.StarterStateId : keepStateId;
            gm.Data.stateCompletionCount = keepStateCompletions;
            gm.Data.stateMasteryPoints = keepStateMastery;
            gm.Data.stateProgress = keepStateProgress ?? new List<StateProgressEntry>();
            gm.Data.coins = 500.0; // Generous Rebirth kick-start coins
            gm.Data.lifetimeCoinsThisRun = 500.0;

            RebuildSaveCaches();
            StateProgressionManager.Instance?.SyncFromSaveData();
            MarkRatesDirtyAndNotify();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("stage_unlock");

            EventBus.RaiseGreenPointsChanged(newTotalGp);
            EventBus.RaiseStageUnlocked(gm.Data.currentStage);
            EventBus.RaiseRebirth(gainedGp, newTotalGp);
            gm.SaveNow();
            return true;
        }

        public double GetXpRequiredForLevel(int level)
        {
            double baseXp = _config != null ? _config.baseXpPerLevel : 100.0;
            float growth = _config != null ? _config.xpLevelGrowth : 1.35f;
            return Math.Ceiling(baseXp * Math.Pow(growth, Math.Max(0, level - 1)));
        }

        public void RecalculateRates()
        {
            int interval = _config != null ? _config.milestoneInterval : 25;
            float mMult = _config != null ? _config.milestoneMultiplier : 2.0f;

            double machineSum = 0.0;
            for (int i = 0; i < _machines.Count; i++)
            {
                var m = _machines[i];
                if (m == null) continue;
                var entry = GetOrCreateMachineEntry(m.machineId);
                if (entry != null && entry.unlocked && entry.level > 0)
                    machineSum += m.GetOutputPerSec(entry.level, interval, mMult);
            }

            // Fallback starting yard output if catalog isn't populated yet
            if (machineSum <= 0.0 && _config != null)
                machineSum = _config.startingBaseIncomePerSec;

            var gm = GameManager.Instance;
            int stageNum = gm != null && gm.Data != null ? gm.Data.currentStage : 1;
            var stageData = GetStageData(stageNum);
            double stageMult = stageData != null ? stageData.stageMultiplier : 1.0;

            double workerMult = GetWorkerBonusMultiplier();
            double rebirthMult = GetRebirthIncomeMultiplier();
            double cityMult = GetCityIncomeMultiplier();

            // M12/M15: State difficulty income multiplier, mastery, NG+ bonus & passive income from completed states
            double stateIncomeMult = 1.0;
            double stateMasteryMult = 1.0;
            double statePassiveIncome = 0.0;
            double ngPlusRewardMult = 1.0;
            var spm = StateProgressionManager.Instance;
            if (spm != null)
            {
                stateIncomeMult = spm.GetCurrentIncomeMultiplier();
                stateMasteryMult = spm.GetStateMasteryMultiplier();
                statePassiveIncome = spm.GetCompletedStatesPassiveIncome();
                ngPlusRewardMult = spm.GetNewGamePlusRewardMultiplier();
            }

            _cachedBaseIncomePerSec = (machineSum * workerMult * stageMult * rebirthMult * cityMult * stateIncomeMult * stateMasteryMult * ngPlusRewardMult) + (statePassiveIncome * ngPlusRewardMult);

            float boostMult = _config != null ? _config.temporaryBoostMultiplier : 2.0f;
            _cachedTotalIncomePerSec = _cachedBaseIncomePerSec * (Is2xBoostActive ? boostMult : 1.0);
            _ratesDirty = false;
        }

        private void GrantXp(double coinsEarned)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            float factor = _config != null ? _config.xpPerCoinFactor : 0.25f;
            float xpGain = (float)(Math.Log10(1.0 + coinsEarned) * 2.0 * factor + 0.1);
            gm.Data.playerXp += xpGain;

            double req = GetXpRequiredForLevel(gm.Data.playerLevel);
            while (gm.Data.playerXp >= req)
            {
                gm.Data.playerXp -= (float)req;
                gm.Data.playerLevel++;
                req = GetXpRequiredForLevel(gm.Data.playerLevel);
            }
        }

        private void BuildLookupTables()
        {
            _machineMap.Clear();
            for (int i = 0; i < _machines.Count; i++)
            {
                var m = _machines[i];
                if (m != null && !string.IsNullOrEmpty(m.machineId))
                    _machineMap[m.machineId] = m;
            }

            _workerMap.Clear();
            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (w != null && !string.IsNullOrEmpty(w.workerId))
                    _workerMap[w.workerId] = w;
            }
        }

        private void RebuildSaveCaches()
        {
            _machineSaveCache.Clear();
            _workerSaveCache.Clear();
            _districtSaveCache.Clear();

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            for (int i = 0; i < gm.Data.machines.Count; i++)
            {
                var e = gm.Data.machines[i];
                if (e != null && !string.IsNullOrEmpty(e.id))
                    _machineSaveCache[e.id] = e;
            }

            for (int i = 0; i < gm.Data.workers.Count; i++)
            {
                var e = gm.Data.workers[i];
                if (e != null && !string.IsNullOrEmpty(e.id))
                    _workerSaveCache[e.id] = e;
            }

            for (int i = 0; i < gm.Data.districts.Count; i++)
            {
                var e = gm.Data.districts[i];
                if (e != null && !string.IsNullOrEmpty(e.id))
                    _districtSaveCache[e.id] = e;
            }

            // Ensure starter Sorter machine is unlocked at Level 1 on new save
            var sorter = GetOrCreateMachineEntry("sorter");
            if (sorter != null && !sorter.unlocked && sorter.level == 0)
            {
                sorter.unlocked = true;
                sorter.level = 1;
            }
        }

        private LevelEntry GetOrCreateMachineEntry(string machineId)
        {
            if (string.IsNullOrEmpty(machineId)) return null;
            if (_machineSaveCache.TryGetValue(machineId, out var existing))
                return existing;

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return null;

            bool isStarter = machineId == "sorter";
            var created = new LevelEntry
            {
                id = machineId,
                level = isStarter ? 1 : 0,
                unlocked = isStarter
            };
            gm.Data.machines.Add(created);
            _machineSaveCache[machineId] = created;
            return created;
        }

        private LevelEntry GetOrCreateWorkerEntry(string workerId)
        {
            if (string.IsNullOrEmpty(workerId)) return null;
            if (_workerSaveCache.TryGetValue(workerId, out var existing))
                return existing;

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return null;

            var created = new LevelEntry
            {
                id = workerId,
                level = 0,
                unlocked = false
            };
            gm.Data.workers.Add(created);
            _workerSaveCache[workerId] = created;
            return created;
        }

        private void MarkRatesDirtyAndNotify()
        {
            _ratesDirty = true;
            EventBus.RaiseIncomeRateChanged(TotalIncomePerSec);
        }

        public CityDistrictProfile[] GetCityDistricts() => CityDistrictProfiles;

        public LevelEntry GetDistrictEntry(string districtId)
        {
            if (string.IsNullOrEmpty(districtId)) return null;
            if (_districtSaveCache.TryGetValue(districtId, out var existing))
                return existing;

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return null;

            var created = new LevelEntry
            {
                id = districtId,
                level = 0,
                unlocked = false
            };
            gm.Data.districts.Add(created);
            _districtSaveCache[districtId] = created;
            return created;
        }

        public double GetDistrictUpgradeCost(CityDistrictProfile profile, int currentLevel)
        {
            return Math.Ceiling(profile.baseCost * Math.Pow(profile.costGrowth, Math.Max(0, currentLevel)));
        }

        public double GetCityIncomeMultiplier()
        {
            double mult = 1.0;
            for (int i = 0; i < CityDistrictProfiles.Length; i++)
            {
                var p = CityDistrictProfiles[i];
                var entry = GetDistrictEntry(p.id);
                if (entry != null && entry.unlocked && entry.level > 0)
                    mult += entry.level * p.bonusPerLevel;
            }
            return mult;
        }

        public bool TryUpgradeDistrict(string districtId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return false;

            int idx = -1;
            for (int i = 0; i < CityDistrictProfiles.Length; i++)
            {
                if (CityDistrictProfiles[i].id == districtId)
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0) return false;

            var profile = CityDistrictProfiles[idx];
            if (gm.Data.currentStage < profile.unlockStage) return false;

            var entry = GetDistrictEntry(districtId);
            if (entry == null || entry.level >= profile.maxLevel) return false;

            double cost = GetDistrictUpgradeCost(profile, entry.level);
            if (!gm.TrySpendCoins(cost)) return false;

            entry.unlocked = true;
            entry.level++;
            gm.Data.greenScore = Mathf.Min(100f, gm.Data.greenScore + profile.greenScorePerLevel);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("upgrade");

            EventBus.RaiseDistrictUpgraded(entry.level);
            EventBus.RaiseGreenScoreChanged(gm.Data.greenScore);
            MarkRatesDirtyAndNotify();
            gm.SaveNow();
            return true;
        }

        private void OnGreenPointsChanged(int _) => MarkRatesDirtyAndNotify();
        private void OnStageChanged(int _) => MarkRatesDirtyAndNotify();
        private void OnRebirthHandler(int _, int __) => SyncFromSaveData();
        private void OnActiveStateChanged(string _) => SyncFromSaveData();
        private void OnStateChanged(GameState newState)
        {
            if (newState == GameState.Playing)
            {
                SyncFromSaveData();
            }
        }
    }
}

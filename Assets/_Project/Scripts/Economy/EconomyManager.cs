using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;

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
            EventBus.OnGameStateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventBus.OnGreenPointsChanged -= OnGreenPointsChanged;
            EventBus.OnStageUnlocked -= OnStageChanged;
            EventBus.OnRebirth -= OnRebirthHandler;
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

        public double GetBulkUpgradeCost(string machineId, int count)
        {
            var data = GetMachineData(machineId);
            if (data == null) return 0.0;
            int lvl = GetMachineLevel(machineId);
            return data.GetBulkUpgradeCost(lvl, count);
        }

        public int GetMaxAffordableLevels(string machineId)
        {
            var data = GetMachineData(machineId);
            var gm = GameManager.Instance;
            if (data == null || gm == null || gm.Data == null) return 0;
            if (gm.Data.currentStage < data.unlockStage) return 0;
            return data.GetMaxAffordableCount(GetMachineLevel(machineId), gm.Data.coins);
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

            double cost = data.GetBulkUpgradeCost(entry.level, actualCount);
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
        /// Hires (unlocks) or upgrades a worker bot if stage & coins allow.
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

            double cost = data.GetActionCost(entry.level, entry.unlocked);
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

            var stageData = GetStageData(nextStage);
            double cost = stageData != null ? stageData.unlockCost : 1000.0 * Math.Pow(8.0, nextStage - 2);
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

            gm.ResetAllSaveData(true);

            gm.Data.greenPoints = newTotalGp;
            gm.Data.rebirthCount = newRebirthCount;
            gm.Data.gems = keepGems;
            gm.Data.lifetimeCoinsAllTime = keepAllTimeCoins;
            gm.Data.totalOrdersCompleted = keepOrders;
            gm.Data.coins = 500.0; // Generous Rebirth kick-start coins
            gm.Data.lifetimeCoinsThisRun = 500.0;

            RebuildSaveCaches();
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

            _cachedBaseIncomePerSec = machineSum * workerMult * stageMult * rebirthMult;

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

        private void OnGreenPointsChanged(int _) => MarkRatesDirtyAndNotify();
        private void OnStageChanged(int _) => MarkRatesDirtyAndNotify();
        private void OnRebirthHandler(int _, int __) => SyncFromSaveData();
        private void OnStateChanged(GameState newState)
        {
            if (newState == GameState.Playing)
            {
                SyncFromSaveData();
            }
        }
    }
}

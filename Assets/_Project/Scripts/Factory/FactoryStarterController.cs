using System;
using System.Collections;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.UI;
using ScrapRecyclingFactoryTycoon.Workers;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Guides soft starter progression on a clean empty yard:
    /// 0 -> Truck rolls in on empty yard -> player builds Conveyor Track ($25)
    /// 1 -> player builds Blue Sorter ($50)
    /// 2 -> player runs factory manually by tapping Truck/Collect, then unlocks Collector Bot Automation in Shop ($150).
    /// Also cleanly handles full Reset Progress for rapid testing.
    /// </summary>
    public class FactoryStarterController : MonoBehaviour
    {
        public const double ConveyorBuildCost = 25.0;
        public const double SorterBuildCost = 50.0;
        public const double AutomationBotCost = 150.0;

        [Header("Factory Scene Groups & Pads")]
        [SerializeField] private Transform _incomingTruck;
        [SerializeField] private IncomingTruckController _incomingTruckCtrl;
        [SerializeField] private GameObject _conveyorAndBayGroup;
        [SerializeField] private GameObject _conveyorBuildHoloPad;
        [SerializeField] private FactoryMachine _sorterMachine;
        [SerializeField] private GameObject _sorterBuildHoloPad;
        [SerializeField] private GameObject _collectorBot;
        [SerializeField] private GameObject _guideTruckSign;
        [SerializeField] private GameObject _guideSortSign;

        [Header("System References")]
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private StageManager _stageManager;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;

        private Vector3 _truckParkedPos;
        private bool _parkPosCaptured;
        private Coroutine _truckRoutine;

        public bool IsTruckArriving { get; private set; }

        public static event Action OnStarterProgressionChanged;

        private void Awake()
        {
            if (_incomingTruck != null)
            {
                _truckParkedPos = _incomingTruck.position;
                _parkPosCaptured = true;
            }
        }

        private void OnEnable()
        {
            EventBus.OnWorkerUpgraded += OnWorkerUpgradedHandler;
        }

        private void OnDisable()
        {
            EventBus.OnWorkerUpgraded -= OnWorkerUpgradedHandler;
        }

        private void OnWorkerUpgradedHandler(string workerId, int _)
        {
            if (workerId == "collector")
            {
                ApplyProgressionState(true);
                OnStarterProgressionChanged?.Invoke();
            }
        }

        private void Start()
        {
            ApplyProgressionState(false);

            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d != null && d.starterBuildStep == 0)
                PlayTruckArrival();
        }

        public void PlayTruckArrival()
        {
            if (_incomingTruckCtrl != null)
            {
                _incomingTruckCtrl.PlayArriveOnly();
                return;
            }
            if (_incomingTruck == null || !_parkPosCaptured) return;
            if (_truckRoutine != null) StopCoroutine(_truckRoutine);
            _truckRoutine = StartCoroutine(TruckArrivalRoutine());
        }

        public bool TryHandleWorldPadClick(GameObject hitObject)
        {
            if (hitObject == null) return false;
            if (_conveyorBuildHoloPad != null && hitObject.transform.IsChildOf(_conveyorBuildHoloPad.transform))
                return TryBuildConveyorTrack();
            if (_sorterBuildHoloPad != null && hitObject.transform.IsChildOf(_sorterBuildHoloPad.transform))
                return TryBuildSorterMachine();
            return false;
        }

        public bool TryBuildConveyorTrack()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.starterBuildStep >= 1) return false;

            if (!gm.TrySpendCoins(ConveyorBuildCost))
                return false;

            gm.Data.starterBuildStep = 1;
            gm.SaveNow();
            ApplyProgressionState(true);

            // Drop 2 starter raw scrap pieces right onto the new belt so player sees immediate track movement
            if (_conveyor != null)
                _conveyor.SpawnBurst(2);

            if (_floatingSpawner != null && _conveyorBuildHoloPad != null)
                _floatingSpawner.SpawnText(_conveyorBuildHoloPad.transform.position + Vector3.up * 1.4f, "TRACK BUILT!", new Color(0.32f, 0.96f, 0.56f, 1f));

            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("upgrade");
            OnStarterProgressionChanged?.Invoke();
            return true;
        }

        public bool TryBuildSorterMachine()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.starterBuildStep != 1) return false;

            if (!gm.TrySpendCoins(SorterBuildCost))
                return false;

            gm.Data.starterBuildStep = 2;
            gm.SaveNow();
            ApplyProgressionState(true);

            if (_conveyor != null)
                _conveyor.SpawnBurst(2);

            if (_floatingSpawner != null && _sorterMachine != null)
                _floatingSpawner.SpawnText(_sorterMachine.transform.position + Vector3.up * 2.0f, "SORTER READY!", new Color(0.35f, 0.85f, 1f, 1f));

            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("upgrade");
            OnStarterProgressionChanged?.Invoke();
            return true;
        }

        public bool TryUnlockAutomationBot()
        {
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.automationUnlocked) return false;
            if (gm.Data.starterBuildStep < 2) return false;

            if (!gm.TrySpendCoins(AutomationBotCost))
                return false;

            gm.Data.automationUnlocked = true;
            if (eco != null)
            {
                var entry = eco.GetWorkerEntry("collector");
                if (entry != null)
                {
                    entry.unlocked = true;
                    entry.level = Mathf.Max(1, entry.level);
                }
                eco.SyncFromSaveData();
            }
            gm.SaveNow();

            ApplyProgressionState(true);

            if (_floatingSpawner != null && _collectorBot != null)
                _floatingSpawner.SpawnText(_collectorBot.transform.position + Vector3.up * 1.8f, "AUTO-BOT ACTIVE!", new Color(0.35f, 0.96f, 0.56f, 1f));

            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("collect");
            OnStarterProgressionChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Wipes progress back to empty yard (Step 0) and replays Truck Arrival for clean user testing.
        /// </summary>
        public void ResetProgressAndRestart()
        {
            UIManager.Instance?.CloseAllPopups();
            _conveyor?.ClearAllItems();

            SaveSystem.DeleteAllSaves();
            GameManager.Instance?.ResetAllSaveData(false);
            OfflineEarningsManager.Instance?.ResetEvaluationStateForTests();
            EconomyManager.Instance?.SyncFromSaveData();
            _stageManager?.RefreshStageVisuals(false);

            ApplyProgressionState(false);
            PlayTruckArrival();
            OnStarterProgressionChanged?.Invoke();
        }

        public void ApplyProgressionState(bool animateNew)
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            int step = d != null ? d.starterBuildStep : 0;
            bool autoUnlocked = d != null && d.automationUnlocked;

            if (_conveyorAndBayGroup != null)
                _conveyorAndBayGroup.SetActive(step >= 1);

            if (_conveyorBuildHoloPad != null)
                _conveyorBuildHoloPad.SetActive(step == 0);

            if (_sorterBuildHoloPad != null)
                _sorterBuildHoloPad.SetActive(step == 1);

            if (_sorterMachine != null)
                _sorterMachine.RefreshUnlockState();

            if (_collectorBot != null)
                _collectorBot.SetActive(autoUnlocked && step >= 2);

            if (_guideTruckSign != null)
                _guideTruckSign.SetActive(step >= 1);

            if (_guideSortSign != null)
                _guideSortSign.SetActive(step >= 2);

            if (animateNew)
            {
                if (step == 1 && _conveyorAndBayGroup != null)
                    StartCoroutine(PopScale(_conveyorAndBayGroup.transform));
                else if (step == 2 && _sorterMachine != null)
                    StartCoroutine(PopScale(_sorterMachine.transform));
                else if (autoUnlocked && _collectorBot != null)
                    StartCoroutine(PopScale(_collectorBot.transform));
            }
        }

        private IEnumerator TruckArrivalRoutine()
        {
            IsTruckArriving = true;
            if (_guideTruckSign != null) _guideTruckSign.SetActive(false);

            Vector3 startPos = _truckParkedPos + new Vector3(-7.5f, 0f, -2.8f);
            _incomingTruck.position = startPos;

            float t = 0f;
            const float dur = 1.15f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - n, 3f);
                _incomingTruck.position = Vector3.Lerp(startPos, _truckParkedPos, eased);
                yield return null;
            }

            _incomingTruck.position = _truckParkedPos;
            IsTruckArriving = false;
            _truckRoutine = null;

            if (_floatingSpawner != null)
                _floatingSpawner.SpawnText(_truckParkedPos + Vector3.up * 2.0f, "SCRAP TRUCK ARRIVED!", new Color(1f, 0.88f, 0.35f, 1f));
        }

        private static IEnumerator PopScale(Transform target)
        {
            if (target == null) yield break;
            float t = 0f;
            const float dur = 0.32f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / dur);
                float s = 1f + Mathf.Sin(n * Mathf.PI) * 0.10f;
                target.localScale = Vector3.one * s;
                yield return null;
            }
            target.localScale = Vector3.one;
        }
    }
}

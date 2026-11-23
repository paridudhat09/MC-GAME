using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// 3D Factory processing station (Sorter, Shredder, Washer) placed along the conveyor belt.
    /// Reads unlock stage/speed from MachineDataSO and animates moving parts smoothly.
    /// </summary>
    public class FactoryMachine : MonoBehaviour
    {
        [Header("Machine Binding")]
        [SerializeField] private string _machineId = "sorter";
        [SerializeField] private int _waypointIndex = 1;
        [SerializeField] private ScrapProcessStage _outputStage = ScrapProcessStage.Sorted;

        [Header("3D Visual Parts")]
        [SerializeField] private Transform _rotatingPart;
        [SerializeField] private Transform _bobbingPart;
        [SerializeField] private Renderer _statusBeacon;

        private float _processCooldown;
        private float _tapBoostTimer;
        private Vector3 _bobBaseLocalPos;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public string MachineId => _machineId;
        public int WaypointIndex => _waypointIndex;
        public ScrapProcessStage OutputStage => _outputStage;
        public bool IsUnlocked { get; private set; }

        private void Awake()
        {
            if (_bobbingPart != null)
                _bobBaseLocalPos = _bobbingPart.localPosition;
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnProgressionChanged;
            EventBus.OnMachineUpgraded += OnMachineUpgradedHandler;
            RefreshUnlockState();
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnProgressionChanged;
            EventBus.OnMachineUpgraded -= OnMachineUpgradedHandler;
        }

        private void Start()
        {
            RefreshUnlockState();
        }

        private void Update()
        {
            if (!IsUnlocked) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float speedFactor = GetSpeedMultiplier();
            float dt = Time.deltaTime;

            if (_processCooldown > 0f)
                _processCooldown -= dt * speedFactor;

            if (_tapBoostTimer > 0f)
            {
                _tapBoostTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _tapBoostTimer) * 18f) * 0.08f;
                transform.localScale = new Vector3(s, s, s);
                if (_tapBoostTimer <= 0f)
                    transform.localScale = Vector3.one;
            }

            if (_rotatingPart != null)
                _rotatingPart.Rotate(Vector3.up, 110f * speedFactor * dt, Space.Self);

            if (_bobbingPart != null)
            {
                float offset = Mathf.Sin(Time.time * 4.5f * speedFactor) * 0.06f;
                _bobbingPart.localPosition = _bobBaseLocalPos + new Vector3(0f, offset, 0f);
            }
        }

        /// <summary>
        /// Refreshes active visibility based on current stage and MachineDataSO unlockStage.
        /// </summary>
        public void RefreshUnlockState()
        {
            var gmData = GameManager.Instance != null ? GameManager.Instance.Data : null;
            int currentStage = gmData != null ? gmData.currentStage : 1;
            int buildStep = gmData != null ? gmData.starterBuildStep : 2;

            int reqStage = 1;
            if (EconomyManager.Instance != null)
            {
                var data = EconomyManager.Instance.GetMachineData(_machineId);
                if (data != null) reqStage = data.unlockStage;
            }

            bool starterReady = _machineId != "sorter" || buildStep >= 2;
            IsUnlocked = currentStage >= reqStage && starterReady;
            gameObject.SetActive(IsUnlocked);
            ApplyBeaconColor(IsUnlocked ? new Color(0.22f, 0.92f, 0.45f) : Color.red);
        }

        public bool TryProcessItem(ScrapItemView item)
        {
            if (!IsUnlocked || item == null || _processCooldown > 0f)
                return false;

            float baseCycle = 0.22f;
            _processCooldown = baseCycle;
            item.AdvanceStage(_outputStage);
            return true;
        }

        /// <summary>
        /// Instant player tap speed-up on machine click/touch.
        /// </summary>
        public void TriggerTapBoost()
        {
            if (!IsUnlocked) return;
            _processCooldown = 0f;
            _tapBoostTimer = 0.28f;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayClick();
        }

        private float GetSpeedMultiplier()
        {
            float boost = EconomyManager.Instance != null && EconomyManager.Instance.Is2xBoostActive ? 1.8f : 1f;
            if (EconomyManager.Instance == null) return boost;

            var data = EconomyManager.Instance.GetMachineData(_machineId);
            int lvl = Mathf.Max(1, EconomyManager.Instance.GetMachineLevel(_machineId));
            return (data != null ? data.GetSpeedAtLevel(lvl) : 1f) * boost;
        }

        private void ApplyBeaconColor(Color col)
        {
            if (_statusBeacon == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _statusBeacon.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, col);
            _mpb.SetColor(ColorId, col);
            _statusBeacon.SetPropertyBlock(_mpb);
        }

        private void OnProgressionChanged(int _) => RefreshUnlockState();
        private void OnMachineUpgradedHandler(string id, int _)
        {
            if (id == _machineId)
            {
                _tapBoostTimer = 0.25f;
                RefreshUnlockState();
            }
        }
    }
}

using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// 3D Factory processing station (Sorter, Shredder, Washer) placed along the conveyor belt.
    /// Enforces a real upgrade-scaled processing timer per scrap item, animates mechanical parts,
    /// and updates its world-space timer badge cleanly.
    /// </summary>
    public class FactoryMachine : MonoBehaviour
    {
        [Header("Machine Binding")]
        [SerializeField] private string _machineId = "sorter";
        [SerializeField] private int _waypointIndex = 1;
        [SerializeField] private ScrapProcessStage _outputStage = ScrapProcessStage.Sorted;
        [SerializeField] private float _baseProcessDuration = 2.0f;

        [Header("3D Visual Parts & Badge")]
        [SerializeField] private Transform _rotatingPart;
        [SerializeField] private Transform _bobbingPart;
        [SerializeField] private GameObject _tierCrown;
        [SerializeField] private Renderer _statusBeacon;
        [SerializeField] private WorldStationBadge _stationBadge;

        private ScrapItemView _activeItem;
        private float _processTimer;
        private float _currentDuration = 2.0f;
        private float _releaseCooldown;
        private float _tapBoostTimer;
        private float _unlockPopTimer;
        private int _manualBatchRemaining;
        private bool _waitingForManualTap;
        private Vector3 _bobBaseLocalPos;
        private Vector3 _badgeBaseLocalScale;
        private bool _hasBadgeBaseScale;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public string MachineId => _machineId;
        public int WaypointIndex => _waypointIndex;
        public ScrapProcessStage OutputStage => _outputStage;
        public bool IsUnlocked { get; private set; }
        public bool IsBusy => _activeItem != null || _releaseCooldown > 0f;

        private void Awake()
        {
            if (_bobbingPart != null)
                _bobBaseLocalPos = _bobbingPart.localPosition;
            _mpb = new MaterialPropertyBlock();

            if (_stationBadge != null)
            {
                _stationBadge.SetClickHandler(TriggerTapBoost);
                _badgeBaseLocalScale = _stationBadge.transform.localScale;
                _hasBadgeBaseScale = true;
            }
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

            if (_releaseCooldown > 0f)
                _releaseCooldown = Mathf.Max(0f, _releaseCooldown - dt);

            if (_activeItem != null)
            {
                // Hold active item neatly centered inside the processing tunnel while scanning
                Vector3 holdPos = new Vector3(transform.position.x, _activeItem.transform.position.y, transform.position.z);
                _activeItem.transform.position = Vector3.Lerp(_activeItem.transform.position, holdPos, dt * 14f);

                _processTimer += dt;
                if (_processTimer >= _currentDuration)
                {
                    FinishActiveItem();
                }
            }

            float baseScale = GetUpgradedBaseScale();
            float appliedScale = baseScale;
            if (_unlockPopTimer > 0f)
            {
                _unlockPopTimer -= dt;
                float u = 1f - Mathf.Clamp01(_unlockPopTimer / 0.35f);
                float pop = Mathf.Sin(u * Mathf.PI) * 0.14f;
                appliedScale = baseScale * (0.88f + 0.12f * u + pop);
            }
            else if (_tapBoostTimer > 0f)
            {
                _tapBoostTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _tapBoostTimer) * 18f) * 0.08f;
                appliedScale = baseScale * s;
            }
            transform.localScale = Vector3.one * appliedScale;
            KeepChildBadgeReadable(appliedScale);

            float spinRate = _activeItem != null ? 240f : 65f;
            if (_rotatingPart != null)
                _rotatingPart.Rotate(Vector3.up, spinRate * speedFactor * dt, Space.Self);

            if (_bobbingPart != null)
            {
                float amp = _activeItem != null ? 0.11f : 0.045f;
                float offset = Mathf.Sin(Time.time * 5.2f * speedFactor) * amp;
                _bobbingPart.localPosition = _bobBaseLocalPos + new Vector3(0f, offset, 0f);
            }

            UpdateBadgeUI();
        }

        /// <summary>
        /// Refreshes active visibility based on current stage, starter onboarding, and actual machine purchase.
        /// Never auto-adds Stage 2+ machines until the player unlocks them in the Machines panel.
        /// </summary>
        public void RefreshUnlockState()
        {
            var gmData = GameManager.Instance != null ? GameManager.Instance.Data : null;
            int currentStage = gmData != null ? gmData.currentStage : 1;
            int buildStep = gmData != null ? gmData.starterBuildStep : 2;

            int reqStage = 1;
            bool purchased = _machineId == "sorter";
            if (EconomyManager.Instance != null)
            {
                var data = EconomyManager.Instance.GetMachineData(_machineId);
                if (data != null) reqStage = data.unlockStage;
                purchased = _machineId == "sorter" || EconomyManager.Instance.IsMachineUnlocked(_machineId);
            }

            bool starterReady = _machineId != "sorter" || buildStep >= 2;
            bool wasUnlocked = IsUnlocked;
            IsUnlocked = currentStage >= reqStage && starterReady && purchased;
            gameObject.SetActive(IsUnlocked);

            if (IsUnlocked)
            {
                if (!wasUnlocked) _unlockPopTimer = 0.35f;
                int lvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel(_machineId) : 1;
                float baseScale = GetUpgradedBaseScale();
                transform.localScale = Vector3.one * baseScale;
                KeepChildBadgeReadable(baseScale);
                if (_tierCrown != null) _tierCrown.SetActive(lvl >= 25);
            }
            else if (_activeItem != null)
            {
                _activeItem.IsBeingProcessed = false;
                _activeItem = null;
            }
            ApplyBeaconColor(IsUnlocked ? new Color(0.22f, 0.92f, 0.45f) : Color.red);
            UpdateBadgeUI();
        }

        /// <summary>
        /// Grows machine visual footprint clearly as levels increase so upgraded stations feel heftier.
        /// Early levels grow +1.5%/lv up to +14% at Lv 10, then continue smoothly to +28% max.
        /// </summary>
        public float GetUpgradedBaseScale()
        {
            int lvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel(_machineId) : 1;
            if (lvl <= 1) return 1.0f;
            float early = Mathf.Min(0.14f, (lvl - 1) * 0.015f);
            float late = Mathf.Min(0.14f, Mathf.Max(0, lvl - 10) * 0.0035f);
            return 1.0f + early + late;
        }

        private void KeepChildBadgeReadable(float rootScale)
        {
            if (!_hasBadgeBaseScale || _stationBadge == null || !_stationBadge.transform.IsChildOf(transform))
                return;
            float inv = 1f / Mathf.Max(0.5f, rootScale);
            float mildGrow = Mathf.Lerp(1f, rootScale, 0.20f);
            _stationBadge.transform.localScale = _badgeBaseLocalScale * (inv * mildGrow);
        }

        /// <summary>
        /// Attempts to accept an arriving conveyor item into the machine's timed processing chamber.
        /// </summary>
        public bool TryProcessItem(ScrapItemView item)
        {
            if (!IsUnlocked || item == null || _activeItem != null || _releaseCooldown > 0f)
                return false;

            bool isAuto = GameManager.Instance != null && GameManager.Instance.Data != null && GameManager.Instance.Data.automationUnlocked;
            if (!isAuto && _machineId == "sorter" && _manualBatchRemaining <= 0)
            {
                _waitingForManualTap = true;
                return false;
            }

            if (!isAuto && _machineId == "sorter" && _manualBatchRemaining > 0)
                _manualBatchRemaining--;

            _waitingForManualTap = false;
            _activeItem = item;
            _activeItem.IsBeingProcessed = true;
            _processTimer = 0f;
            _currentDuration = GetProcessDurationSeconds();
            ApplyBeaconColor(new Color(1f, 0.78f, 0.18f));
            return true;
        }

        /// <summary>
        /// Interactive click on machine or its badge: starts queued sorting in Manual mode
        /// or delivers a tactile crank assist to the active timer without skipping upgrades.
        /// </summary>
        public void TriggerTapBoost()
        {
            if (!IsUnlocked) return;

            bool isAuto = GameManager.Instance != null && GameManager.Instance.Data != null && GameManager.Instance.Data.automationUnlocked;
            if (!isAuto && _machineId == "sorter")
            {
                _manualBatchRemaining = Mathf.Max(_manualBatchRemaining, 3);
                _waitingForManualTap = false;
            }

            if (_activeItem != null)
            {
                // Small interactive nudge (max ~15% per tap) — upgrades remain essential for real speed!
                _processTimer = Mathf.Min(_currentDuration, _processTimer + _currentDuration * 0.14f);
            }

            _tapBoostTimer = 0.25f;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayClick();
        }

        public float GetProcessDurationSeconds()
        {
            float baseDur = _baseProcessDuration > 0.1f ? _baseProcessDuration : 2.0f;
            return Mathf.Clamp(baseDur / Mathf.Max(0.5f, GetSpeedMultiplier()), 0.30f, 3.2f);
        }

        private void FinishActiveItem()
        {
            if (_activeItem != null)
            {
                _activeItem.AdvanceStage(_outputStage);
                _activeItem.IsBeingProcessed = false;
                _activeItem.WaypointIndex++;
                _activeItem = null;
            }

            _processTimer = 0f;
            _releaseCooldown = 0.14f;
            _tapBoostTimer = 0.20f;
            ApplyBeaconColor(new Color(0.22f, 0.92f, 0.45f));

            if (FactoryVfxController.Instance != null)
                FactoryVfxController.Instance.PlayMachineBurst(transform.position + Vector3.up * 1.35f, GetMachineSparkColor());
        }

        private Color GetMachineSparkColor()
        {
            return _machineId switch
            {
                "sorter" => new Color(0.25f, 0.78f, 1f),
                "shredder" => new Color(1f, 0.42f, 0.28f),
                "washer" => new Color(0.22f, 0.94f, 0.76f),
                "melter" => new Color(1f, 0.78f, 0.15f),
                "packer" => new Color(0.75f, 0.46f, 1f),
                _ => Color.white
            };
        }

        private float GetSpeedMultiplier()
        {
            float boost = EconomyManager.Instance != null && EconomyManager.Instance.Is2xBoostActive ? 1.8f : 1f;
            if (EconomyManager.Instance == null) return boost;

            float repairBonus = 1f;
            var repairEntry = EconomyManager.Instance.GetWorkerEntry("repair");
            if (repairEntry != null && repairEntry.unlocked)
                repairBonus += Mathf.Min(1.2f, Mathf.Max(1, repairEntry.level) * 0.05f);

            var data = EconomyManager.Instance.GetMachineData(_machineId);
            int lvl = Mathf.Max(1, EconomyManager.Instance.GetMachineLevel(_machineId));
            return (data != null ? data.GetSpeedAtLevel(lvl) : 1f) * boost * repairBonus;
        }

        private string GetActiveVerb()
        {
            return _machineId switch
            {
                "shredder" => "SHREDDING",
                "washer" => "WASHING",
                "melter" => "SMELTING",
                "packer" => "PACKING",
                _ => "SORTING"
            };
        }

        private string GetReadyLabel()
        {
            return _machineId switch
            {
                "shredder" => "SHREDDER",
                "washer" => "WASHER",
                "melter" => "MELTER",
                "packer" => "PACKER",
                _ => "2. SORT"
            };
        }

        private void UpdateBadgeUI()
        {
            if (_stationBadge == null) return;

            if (_activeItem != null && _currentDuration > 0.01f)
            {
                float ratio = Mathf.Clamp01(_processTimer / _currentDuration);
                float rem = Mathf.Max(0f, _currentDuration - _processTimer);
                _stationBadge.SetDisplay($"{GetActiveVerb()} {rem:0.0}s", ratio, true, new Color(0.22f, 0.90f, 0.46f));
            }
            else if (_waitingForManualTap)
            {
                _stationBadge.SetDisplay($"{GetReadyLabel()} (TAP!)", 1f, true, new Color(1f, 0.78f, 0.18f));
            }
            else
            {
                _stationBadge.SetDisplay($"{GetReadyLabel()} ({GetProcessDurationSeconds():0.0}s)", 0f, false, Color.white);
            }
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

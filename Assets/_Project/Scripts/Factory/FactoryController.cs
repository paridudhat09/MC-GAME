using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.UI;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Coordinates 3D factory interactions: incoming scrap truck rumble & upgrade-scaled
    /// unload cooldown timers, world tap raycasting onto Truck/Machines/Export Dock, and
    /// timer-gated Auto-Collect bursts.
    /// </summary>
    public class FactoryController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private Transform _incomingTruck;
        [SerializeField] private IncomingTruckController _incomingTruckCtrl;
        [SerializeField] private Transform _truckDumpBed;
        [SerializeField] private Transform _rawScrapBay;
        [SerializeField] private Transform _outboundSellDock;
        [SerializeField] private ExportDeliveryTruck _exportTruck;
        [SerializeField] private WorldStationBadge _truckBadge;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;
        [SerializeField] private FactoryStarterController _starterController;

        [Header("Upgrade-Linked Timers")]
        [SerializeField] private float _baseTruckCooldown = 1.65f;
        [SerializeField] private float _baseCollectCooldown = 3.2f;

        private Vector3 _truckBasePos;
        private Quaternion _bedBaseRot;
        private float _truckBounceTimer;
        private float _truckCooldownRemaining;
        private float _truckCooldownTotal = 1.65f;
        private float _collectCooldownRemaining;
        private float _collectCooldownTotal = 3.2f;
        private float _waitPopupCooldown;

        public float CollectCooldownRemaining => _collectCooldownRemaining;
        public bool IsCollectReady => _collectCooldownRemaining <= 0.01f;

        public static event System.Action OnManualScrapTriggered;

        private void Awake()
        {
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_incomingTruck != null) _truckBasePos = _incomingTruck.position;
            if (_truckDumpBed != null) _bedBaseRot = _truckDumpBed.localRotation;

            if (_truckBadge != null)
                _truckBadge.SetClickHandler(TriggerManualScrapSpawn);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            if (_truckCooldownRemaining > 0f)
                _truckCooldownRemaining = Mathf.Max(0f, _truckCooldownRemaining - dt);
            if (_collectCooldownRemaining > 0f)
                _collectCooldownRemaining = Mathf.Max(0f, _collectCooldownRemaining - dt);
            if (_waitPopupCooldown > 0f)
                _waitPopupCooldown = Mathf.Max(0f, _waitPopupCooldown - dt);

            bool truckDrivingIn = _starterController != null && _starterController.IsTruckArriving;
            if (_incomingTruckCtrl == null && !truckDrivingIn)
                AnimateTruck(dt);

            UpdateTruckBadge();
            HandleWorldTapInput();
        }

        /// <summary>
        /// Triggers an immediate/timer-gated scrap burst onto the conveyor with floating feedback.
        /// </summary>
        public void TriggerAutoCollectBurst()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d != null && d.starterBuildStep < 1)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null)
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, "BUILD TRACK FIRST!", new Color(1f, 0.78f, 0.20f, 1f));
                return;
            }

            if (_collectCooldownRemaining > 0.05f)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null && _waitPopupCooldown <= 0f)
                {
                    _waitPopupCooldown = 0.45f;
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, $"RECHARGING {_collectCooldownRemaining:0.0}s", new Color(1f, 0.72f, 0.22f, 1f));
                }
                return;
            }

            if (_conveyor == null) return;
            int spawned = _conveyor.SpawnBurst(4);
            _collectCooldownTotal = GetEffectiveCooldown(_baseCollectCooldown, 0.7f);
            _collectCooldownRemaining = _collectCooldownTotal;
            BounceTruck();

            if (_floatingSpawner != null && _incomingTruck != null && spawned > 0)
                _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, $"SCRAP +{spawned}!", new Color(0.18f, 0.92f, 0.52f, 1f));

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("collect");
            OnManualScrapTriggered?.Invoke();
        }

        private void AnimateTruck(float dt)
        {
            if (_incomingTruck == null) return;

            float rumble = Mathf.Sin(Time.time * 9f) * 0.015f;
            _incomingTruck.position = _truckBasePos + new Vector3(0f, rumble, 0f);

            if (_truckBounceTimer > 0f)
            {
                _truckBounceTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _truckBounceTimer) * 20f) * 0.07f;
                _incomingTruck.localScale = new Vector3(s, s, s);
                if (_truckDumpBed != null)
                {
                    float tilt = Mathf.Sin(Mathf.Clamp01(_truckBounceTimer / 0.35f) * Mathf.PI) * -14f;
                    _truckDumpBed.localRotation = _bedBaseRot * Quaternion.Euler(0f, 0f, tilt);
                }
                if (_truckBounceTimer <= 0f)
                {
                    _incomingTruck.localScale = Vector3.one;
                    if (_truckDumpBed != null) _truckDumpBed.localRotation = _bedBaseRot;
                }
            }
        }

        private void HandleWorldTapInput()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Vector2 tapScreenPos = Vector2.zero;
            bool tapped = false;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                tapScreenPos = mouse.position.ReadValue();
                tapped = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapScreenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                tapped = true;
            }

            if (!tapped || _worldCamera == null) return;

            Ray ray = _worldCamera.ScreenPointToRay(tapScreenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 120f)) return;

            var machine = hit.collider.GetComponentInParent<FactoryMachine>();
            if (machine != null)
            {
                machine.TriggerTapBoost();
                if (_floatingSpawner != null)
                    _floatingSpawner.SpawnText(machine.transform.position + Vector3.up * 1.45f, "BOOST!", new Color(0.16f, 0.80f, 1f, 1f));
                return;
            }

            if (_outboundSellDock != null && hit.collider.transform.IsChildOf(_outboundSellDock))
            {
                _conveyor?.TriggerManualSellCycle();
                return;
            }

            if (_exportTruck != null && hit.collider.transform.IsChildOf(_exportTruck.transform))
            {
                _exportTruck.TryManualDispatch();
                return;
            }

            if ((_incomingTruck != null && hit.collider.transform.IsChildOf(_incomingTruck)) ||
                (_rawScrapBay != null && hit.collider.transform.IsChildOf(_rawScrapBay)))
            {
                TriggerManualScrapSpawn();
                return;
            }

            if (_starterController != null)
                _starterController.TryHandleWorldPadClick(hit.collider.gameObject);
        }

        public void TriggerManualScrapSpawn()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d != null && d.starterBuildStep < 1)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null)
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, "BUILD CONVEYOR FIRST!", new Color(1f, 0.78f, 0.20f, 1f));
                return;
            }

            if (_truckCooldownRemaining > 0.05f)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null && _waitPopupCooldown <= 0f)
                {
                    _waitPopupCooldown = 0.45f;
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.75f, $"RELOADING {_truckCooldownRemaining:0.0}s", new Color(1f, 0.75f, 0.22f, 1f));
                }
                return;
            }

            if (_incomingTruckCtrl != null && !_incomingTruckCtrl.TryUnloadOne(true))
            {
                if (_floatingSpawner != null && _incomingTruck != null && _waitPopupCooldown <= 0f)
                {
                    _waitPopupCooldown = 0.45f;
                    _floatingSpawner.SpawnText(_incomingTruckCtrl.ParkedPosition + Vector3.up * 1.85f, "TRUCK SWAPPING...", new Color(1f, 0.78f, 0.25f, 1f));
                }
                return;
            }

            _truckCooldownTotal = GetEffectiveCooldown(_baseTruckCooldown, 0.45f);
            _truckCooldownRemaining = _truckCooldownTotal;

            int burstCount = GetTruckBatchCount();
            int spawned = _conveyor != null ? _conveyor.SpawnBurst(burstCount) : 0;
            BounceTruck();

            if (_floatingSpawner != null && _incomingTruck != null && spawned > 0)
            {
                Vector3 txtPos = _incomingTruckCtrl != null ? _incomingTruckCtrl.ParkedPosition : _incomingTruck.position;
                _floatingSpawner.SpawnText(txtPos + Vector3.up * 1.75f, $"+{spawned} SCRAP!", new Color(0.14f, 0.84f, 1f, 1f));
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            OnManualScrapTriggered?.Invoke();
        }

        private float GetEffectiveCooldown(float baseCd, float minCd)
        {
            float mult = 1f;
            if (EconomyManager.Instance != null)
            {
                var colData = EconomyManager.Instance.GetWorkerData("collector");
                var colEntry = EconomyManager.Instance.GetWorkerEntry("collector");
                if (colData != null && colEntry != null && colEntry.unlocked)
                    mult = Mathf.Max(1f, colData.GetSpeed(Mathf.Max(1, colEntry.level)) * 0.48f);
                if (EconomyManager.Instance.Is2xBoostActive) mult *= 1.6f;
            }
            return Mathf.Clamp(baseCd / mult, minCd, baseCd);
        }

        private int GetTruckBatchCount()
        {
            if (EconomyManager.Instance == null) return 2;
            var colData = EconomyManager.Instance.GetWorkerData("collector");
            var colEntry = EconomyManager.Instance.GetWorkerEntry("collector");
            int lvl = colEntry != null && colEntry.unlocked ? Mathf.Max(1, colEntry.level) : 1;
            return colData != null ? Mathf.Clamp(colData.GetCapacity(lvl), 2, 4) : 2;
        }

        private void UpdateTruckBadge()
        {
            if (_truckBadge == null) return;
            if (_incomingTruckCtrl != null && _incomingTruckCtrl.IsDeparting)
            {
                _truckBadge.SetDisplay("TRUCK LEAVING", 1f, true, new Color(1f, 0.65f, 0.18f));
            }
            else if (_incomingTruckCtrl != null && _incomingTruckCtrl.IsArriving)
            {
                _truckBadge.SetDisplay("NEW TRUCK!", 1f, true, new Color(0.24f, 0.90f, 0.50f));
            }
            else if (_truckCooldownRemaining > 0.05f && _truckCooldownTotal > 0.01f)
            {
                float ratio = 1f - Mathf.Clamp01(_truckCooldownRemaining / _truckCooldownTotal);
                _truckBadge.SetDisplay($"RELOAD {_truckCooldownRemaining:0.0}s", ratio, true, new Color(0.20f, 0.78f, 1f));
            }
            else if (_incomingTruckCtrl != null)
            {
                _truckBadge.SetDisplay($"1. TRUCK ({_incomingTruckCtrl.CargoRemaining}/{_incomingTruckCtrl.Capacity})", 0f, false, Color.white);
            }
            else
            {
                _truckBadge.SetDisplay("1. TAP TRUCK", 0f, false, Color.white);
            }
        }

        private void BounceTruck()
        {
            _truckBounceTimer = 0.34f;
        }
    }
}

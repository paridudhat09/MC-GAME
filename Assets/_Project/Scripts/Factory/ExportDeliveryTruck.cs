using System;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.States;
using ScrapRecyclingFactoryTycoon.UI;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Controls the outbound Export Delivery Truck docked behind ExportPackerStation:
    /// visually stacks packed wooden crates inside its flatbed as sell batches finish,
    /// closes the tailgate and drives out along the East Export Road when full (or tapped),
    /// awards a bonus export payout + City shipment count, and backs a fresh empty truck in.
    /// </summary>
    public class ExportDeliveryTruck : MonoBehaviour
    {
        public enum ExportState
        {
            ParkedLoading = 0,
            ReadyPause = 1,
            Departing = 2,
            Arriving = 3
        }

        [Header("Truck Parts & UI")]
        [SerializeField] private GameObject[] _packedCrateSlots;
        [SerializeField] private Transform[] _wheelPivots;
        [SerializeField] private Transform _tailgatePivot;
        [SerializeField] private Renderer[] _cabAccentRenderers;
        [SerializeField] private WorldStationBadge _dockBadge;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;

        [Header("Lifecycle Tuning")]
        [SerializeField] private int _crateCapacity = 6;
        [SerializeField] private float _readyPauseDuration = 0.25f;
        [SerializeField] private float _departDuration = 0.92f;
        [SerializeField] private float _arriveDuration = 0.96f;
        [SerializeField] private float _driveDistanceX = 11.5f;

        private static readonly Color[] ExportPalette =
        {
            new Color(0.08f, 0.72f, 0.56f), // Eco Teal Export
            new Color(0.15f, 0.45f, 0.92f), // Blue Horizon Logistics
            new Color(0.95f, 0.50f, 0.14f), // Express Orange Cargo
            new Color(0.55f, 0.34f, 0.88f), // Prime Purple Freight
        };

        private Vector3 _parkedPos;
        private Quaternion _parkedRot;
        private bool _initialized;

        private ExportState _state = ExportState.ParkedLoading;
        private float _stateTimer;
        private float _bounceTimer;
        private int _loadedCrates;
        private int _pendingCrates;
        private double _shipmentCoinsAccum;
        private double _pendingCoinsAccum;
        private int _paletteIndex;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public int CrateCapacity => Mathf.Max(1, _crateCapacity);
        public int LoadedCrates => _loadedCrates;
        public ExportState State => _state;
        public bool IsCycling => _state != ExportState.ParkedLoading;
        public bool IsDeparting => _state == ExportState.Departing;
        public bool IsArriving => _state == ExportState.Arriving;
        public Vector3 ParkedPosition => _parkedPos;

        private void Awake()
        {
            InitializeIfNeeded();
            if (_dockBadge != null)
                _dockBadge.SetClickHandler(TryManualDispatch);
            ResetEmptyDocked(false);
        }

        private void OnEnable()
        {
            EventBus.OnRebirth += OnRebirthHandler;
        }

        private void OnDisable()
        {
            EventBus.OnRebirth -= OnRebirthHandler;
        }

        private void OnRebirthHandler(int _, int __) => ResetEmptyDocked(false);

        private void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;
            _parkedPos = transform.position;
            _parkedRot = transform.rotation;
            _mpb = new MaterialPropertyBlock();
            _crateCapacity = _packedCrateSlots != null && _packedCrateSlots.Length > 0 ? _packedCrateSlots.Length : Mathf.Max(1, _crateCapacity);
        }

        /// <summary>
        /// Dynamically updates the parked dock location when StageManager expands East wings.
        /// </summary>
        public void SetParkedPosition(Vector3 worldPos)
        {
            InitializeIfNeeded();
            _parkedPos = worldPos;
            if (_state == ExportState.ParkedLoading || _state == ExportState.ReadyPause)
                transform.position = _parkedPos;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            UpdateBounce(dt);

            switch (_state)
            {
                case ExportState.ParkedLoading:
                {
                    float idle = Mathf.Sin(Time.time * 7.5f) * 0.01f;
                    transform.position = _parkedPos + new Vector3(0f, idle, 0f);
                    transform.rotation = _parkedRot;
                    SetTailgateAngle(85f); // Down/open for loading crates!

                    if (_pendingCrates > 0)
                    {
                        int accept = Mathf.Min(_pendingCrates, CrateCapacity - _loadedCrates);
                        _loadedCrates += accept;
                        _pendingCrates -= accept;
                        _shipmentCoinsAccum += _pendingCoinsAccum;
                        _pendingCoinsAccum = 0.0;
                        SyncCrateVisuals();
                        _bounceTimer = 0.25f;
                        if (_loadedCrates >= CrateCapacity)
                        {
                            _state = ExportState.ReadyPause;
                            _stateTimer = 0f;
                        }
                    }
                    break;
                }
                case ExportState.ReadyPause:
                {
                    _stateTimer += dt;
                    transform.position = _parkedPos;
                    float gateT = Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, _readyPauseDuration));
                    SetTailgateAngle(Mathf.Lerp(85f, 0f, gateT));
                    if (_stateTimer >= _readyPauseDuration)
                    {
                        BeginDepart();
                    }
                    break;
                }
                case ExportState.Departing:
                {
                    _stateTimer += dt;
                    float n = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, _departDuration));
                    float eased = n * n;
                    Vector3 targetPos = _parkedPos + new Vector3(_driveDistanceX, 0f, 0f);
                    transform.position = Vector3.Lerp(_parkedPos, targetPos, eased);
                    transform.rotation = _parkedRot;
                    SetTailgateAngle(0f);
                    // Truck faces +X via Y=180 -> forward drive rolls wheels negative Z in local space
                    SpinWheels(-620f * dt);

                    if (n >= 1f)
                    {
                        BeginNextTruckArrival();
                    }
                    break;
                }
                case ExportState.Arriving:
                {
                    _stateTimer += dt;
                    float n = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, _arriveDuration));
                    float eased = 1f - Mathf.Pow(1f - n, 3f);
                    Vector3 startPos = _parkedPos + new Vector3(_driveDistanceX, 0f, 0f);
                    transform.position = Vector3.Lerp(startPos, _parkedPos, eased);
                    transform.rotation = _parkedRot;
                    SetTailgateAngle(Mathf.Lerp(0f, 85f, Mathf.Clamp01((n - 0.65f) / 0.35f)));
                    // Reversing into dock -> wheels rotate positive Z
                    SpinWheels((1f - n * 0.7f) * 520f * dt);

                    if (n >= 1f)
                    {
                        transform.position = _parkedPos;
                        transform.localScale = Vector3.one;
                        SetTailgateAngle(85f);
                        _state = ExportState.ParkedLoading;
                        _bounceTimer = 0.24f;
                    }
                    break;
                }
            }

            UpdateDockBadge();
        }

        /// <summary>
        /// Stacks 1-2 packed wooden crates onto the waiting Export Delivery Truck bed.
        /// Auto-dispatches smoothly when the truck reaches full capacity.
        /// </summary>
        public void NotifyBatchPacked(int packedCount, double batchCoins)
        {
            InitializeIfNeeded();
            if (packedCount <= 0) return;

            int crateAdd = packedCount >= 4 ? 2 : 1;
            if (_state != ExportState.ParkedLoading)
            {
                _pendingCrates += crateAdd;
                _pendingCoinsAccum += batchCoins;
                return;
            }

            _loadedCrates = Mathf.Min(CrateCapacity, _loadedCrates + crateAdd);
            _shipmentCoinsAccum += batchCoins;
            SyncCrateVisuals();
            _bounceTimer = 0.25f;

            if (_loadedCrates >= CrateCapacity)
            {
                _state = ExportState.ReadyPause;
                _stateTimer = 0f;
            }
        }

        /// <summary>
        /// Dispatches the Export Truck immediately if at least 1 crate is loaded.
        /// </summary>
        public void TryManualDispatch()
        {
            InitializeIfNeeded();
            if (_state != ExportState.ParkedLoading)
                return;

            if (_loadedCrates <= 0)
            {
                _bounceTimer = 0.16f;
                if (_floatingSpawner != null)
                    _floatingSpawner.SpawnText(_parkedPos + Vector3.up * 2.0f, "WAIT FOR CRATES!", new Color(1f, 0.78f, 0.20f, 1f));
                return;
            }

            _state = ExportState.ReadyPause;
            _stateTimer = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        public void ResetEmptyDocked(bool cyclePaint)
        {
            InitializeIfNeeded();
            if (cyclePaint)
                _paletteIndex = (_paletteIndex + 1) % ExportPalette.Length;

            _loadedCrates = 0;
            _pendingCrates = 0;
            _shipmentCoinsAccum = 0.0;
            _pendingCoinsAccum = 0.0;
            _state = ExportState.ParkedLoading;
            _stateTimer = 0f;
            _bounceTimer = 0f;
            transform.position = _parkedPos;
            transform.rotation = _parkedRot;
            transform.localScale = Vector3.one;
            SetTailgateAngle(85f);
            SyncCrateVisuals();
            ApplyCabTint(ExportPalette[_paletteIndex]);
            UpdateDockBadge();
        }

        private void BeginDepart()
        {
            _state = ExportState.Departing;
            _stateTimer = 0f;

            var gm = GameManager.Instance;
            var spm = StateProgressionManager.Instance;
            double specMult = spm != null ? spm.GetSpecialtyExportMultiplier() * spm.GetNewGamePlusRewardMultiplier() : 1.0;
            double dispatchBonus = Math.Max(4.0, Math.Round(_shipmentCoinsAccum * 0.25 * specMult));
            _shipmentCoinsAccum = 0.0;

            if (gm != null && gm.Data != null)
            {
                gm.Data.totalShipments++;
                gm.Data.greenScore = Mathf.Min(100f, gm.Data.greenScore + 0.5f);
                gm.AddCoins(dispatchBonus);
                EventBus.RaiseShipmentDispatched(gm.Data.totalShipments);
                EventBus.RaiseGreenScoreChanged(gm.Data.greenScore);
                gm.SaveNow();
            }

            if (_floatingSpawner != null)
                _floatingSpawner.SpawnCoinPopup(_parkedPos + Vector3.up * 2.25f, dispatchBonus);
            if (FactoryVfxController.Instance != null)
                FactoryVfxController.Instance.PlayExportConfetti(_parkedPos + Vector3.up * 1.45f);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCue("collect");
                AudioManager.Instance.PlayCue("truck_horn");
            }
        }

        private void BeginNextTruckArrival()
        {
            _paletteIndex = (_paletteIndex + 1) % ExportPalette.Length;
            ApplyCabTint(ExportPalette[_paletteIndex]);
            _loadedCrates = 0;
            SyncCrateVisuals();
            _state = ExportState.Arriving;
            _stateTimer = 0f;
            transform.position = _parkedPos + new Vector3(_driveDistanceX, 0f, 0f);
        }

        private void SyncCrateVisuals()
        {
            if (_packedCrateSlots == null) return;
            for (int i = 0; i < _packedCrateSlots.Length; i++)
            {
                if (_packedCrateSlots[i] != null)
                    _packedCrateSlots[i].SetActive(i < _loadedCrates);
            }
        }

        private void SetTailgateAngle(float xRotDeg)
        {
            if (_tailgatePivot != null)
                _tailgatePivot.localRotation = Quaternion.Euler(0f, 0f, xRotDeg);
        }

        private void ApplyCabTint(Color col)
        {
            if (_cabAccentRenderers == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < _cabAccentRenderers.Length; i++)
            {
                var r = _cabAccentRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, col);
                _mpb.SetColor(ColorId, col);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void UpdateBounce(float dt)
        {
            if (_bounceTimer <= 0f) return;
            _bounceTimer -= dt;
            float s = 1f + Mathf.Sin(Mathf.Max(0f, _bounceTimer) * 20f) * 0.05f;
            transform.localScale = Vector3.one * s;
            if (_bounceTimer <= 0f)
                transform.localScale = Vector3.one;
        }

        private void SpinWheels(float degrees)
        {
            if (_wheelPivots == null) return;
            for (int i = 0; i < _wheelPivots.Length; i++)
            {
                if (_wheelPivots[i] != null)
                    _wheelPivots[i].Rotate(Vector3.forward, degrees, Space.Self);
            }
        }

        private void UpdateDockBadge()
        {
            if (_dockBadge == null) return;
            if (_state == ExportState.Departing)
            {
                _dockBadge.SetDisplay("DELIVERING...", 1f, true, new Color(0.18f, 0.88f, 0.50f));
            }
            else if (_state == ExportState.Arriving)
            {
                _dockBadge.SetDisplay("TRUCK RETURNING", 1f, true, new Color(0.24f, 0.78f, 1f));
            }
            else if (_loadedCrates > 0)
            {
                float ratio = Mathf.Clamp01((float)_loadedCrates / CrateCapacity);
                _dockBadge.SetDisplay($"DISPATCH {_loadedCrates}/{CrateCapacity}", ratio, true, new Color(1f, 0.80f, 0.18f));
            }
            else
            {
                _dockBadge.SetDisplay("4. EXPORT DOCK", 0f, false, Color.white);
            }
        }
    }
}

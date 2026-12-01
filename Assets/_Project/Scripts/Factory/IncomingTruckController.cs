using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.UI;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Drives the full incoming scrap truck lifecycle:
    /// holds sculpted cargo units inside its open dump bed, depletes them visually as the
    /// Collector Bot or player unloads them onto the intake bay, then drives off empty along
    /// the road and brings in a fresh loaded scrap truck with varied cab paint.
    /// </summary>
    public class IncomingTruckController : MonoBehaviour
    {
        public enum TruckState
        {
            Parked = 0,
            EmptyPause = 1,
            Departing = 2,
            Arriving = 3
        }

        [Header("Cargo & Visual Parts")]
        [SerializeField] private Transform _dumpBed;
        [SerializeField] private GameObject[] _cargoScrapItems;
        [SerializeField] private Transform[] _wheelPivots;
        [SerializeField] private Renderer[] _cabAccentRenderers;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;

        [Header("Lifecycle Tuning")]
        [SerializeField] private int _capacity = 6;
        [SerializeField] private float _emptyPauseDuration = 0.24f;
        [SerializeField] private float _departDuration = 0.88f;
        [SerializeField] private float _arriveDuration = 0.96f;
        [SerializeField] private Vector3 _departOffset = new Vector3(-9.5f, 0f, 3.2f);
        [SerializeField] private Vector3 _arriveStartOffset = new Vector3(-8.4f, 0f, -5.2f);

        private static readonly Color[] CabPalette =
        {
            new Color(1.00f, 0.47f, 0.12f), // Industrial Orange
            new Color(0.16f, 0.49f, 0.94f), // Cobalt Fleet Blue
            new Color(0.92f, 0.70f, 0.10f), // Heavy Yellow Gold
            new Color(0.08f, 0.72f, 0.56f), // Eco Fleet Teal
        };

        private Vector3 _parkedPos;
        private Quaternion _parkedRot;
        private Quaternion _bedBaseRot;
        private bool _initialized;

        private TruckState _state = TruckState.Parked;
        private float _stateTimer;
        private float _bedBounceTimer;
        private int _cargoRemaining;
        private int _paletteIndex;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public int Capacity => Mathf.Max(1, _capacity);
        public int CargoRemaining => _cargoRemaining;
        public TruckState State => _state;
        public bool IsCycling => _state != TruckState.Parked;
        public bool IsDeparting => _state == TruckState.Departing;
        public bool IsArriving => _state == TruckState.Arriving;
        public bool IsReadyForUnload => _state == TruckState.Parked && _cargoRemaining > 0;
        public Vector3 ParkedPosition => _parkedPos;

        private void Awake()
        {
            InitializeIfNeeded();
            ResetFullLoad(false);
        }

        private void OnEnable()
        {
            EventBus.OnRebirth += OnRebirthHandler;
        }

        private void OnDisable()
        {
            EventBus.OnRebirth -= OnRebirthHandler;
        }

        private void OnRebirthHandler(int _, int __) => ResetFullLoad(false);

        private void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;
            _parkedPos = transform.position;
            _parkedRot = transform.rotation;
            if (_dumpBed != null)
                _bedBaseRot = _dumpBed.localRotation;
            _mpb = new MaterialPropertyBlock();
            _capacity = _cargoScrapItems != null && _cargoScrapItems.Length > 0 ? _cargoScrapItems.Length : Mathf.Max(1, _capacity);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            UpdateBedBounce(dt);

            switch (_state)
            {
                case TruckState.Parked:
                {
                    float rumble = Mathf.Sin(Time.time * 9f) * 0.015f;
                    transform.position = _parkedPos + new Vector3(0f, rumble, 0f);
                    transform.rotation = _parkedRot;
                    transform.localScale = _bedBounceTimer > 0f
                        ? Vector3.one * (1f + Mathf.Sin(Mathf.Max(0f, _bedBounceTimer) * 20f) * 0.055f)
                        : Vector3.one;
                    break;
                }
                case TruckState.EmptyPause:
                {
                    _stateTimer += dt;
                    transform.position = _parkedPos;
                    if (_stateTimer >= _emptyPauseDuration)
                    {
                        BeginDepart();
                    }
                    break;
                }
                case TruckState.Departing:
                {
                    _stateTimer += dt;
                    float n = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, _departDuration));
                    float eased = n * n;
                    Vector3 targetPos = _parkedPos + _departOffset;
                    transform.position = Vector3.Lerp(_parkedPos, targetPos, eased);

                    Vector3 moveDir = (_departOffset.sqrMagnitude > 0.01f) ? _departOffset.normalized : -(_parkedRot * Vector3.right);
                    // Truck forward axis is local -X -> Align -X along moveDir
                    Quaternion departRot = Quaternion.FromToRotation(Vector3.left, new Vector3(moveDir.x, 0f, moveDir.z));
                    transform.rotation = Quaternion.Slerp(_parkedRot, departRot, Mathf.Clamp01(n * 1.6f));
                    SpinWheels(-580f * dt);

                    if (n >= 1f)
                    {
                        BeginNextTruckArrival();
                    }
                    break;
                }
                case TruckState.Arriving:
                {
                    _stateTimer += dt;
                    float n = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, _arriveDuration));
                    float eased = 1f - Mathf.Pow(1f - n, 3f);

                    Vector3 startPos = _parkedPos + _arriveStartOffset;
                    transform.position = Vector3.Lerp(startPos, _parkedPos, eased);

                    Vector3 inVec = (_parkedPos - startPos);
                    Quaternion inRot = inVec.sqrMagnitude > 0.01f
                        ? Quaternion.FromToRotation(Vector3.left, new Vector3(inVec.x, 0f, inVec.z).normalized)
                        : _parkedRot;
                    transform.rotation = Quaternion.Slerp(inRot, _parkedRot, Mathf.Clamp01((n - 0.35f) / 0.65f));
                    SpinWheels(-(1f - n * 0.7f) * 560f * dt);

                    if (n >= 1f)
                    {
                        transform.position = _parkedPos;
                        transform.rotation = _parkedRot;
                        transform.localScale = Vector3.one;
                        _state = TruckState.Parked;
                        _bedBounceTimer = 0.28f;

                        if (_floatingSpawner != null)
                            _floatingSpawner.SpawnText(_parkedPos + Vector3.up * 2.0f, "NEW TRUCK!", new Color(1f, 0.88f, 0.35f, 1f));
                        if (FactoryVfxController.Instance != null)
                            FactoryVfxController.Instance.PlayTruckPuff(_parkedPos + Vector3.up * 1.15f);
                        if (AudioManager.Instance != null)
                            AudioManager.Instance.PlayCue("truck_horn");
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// Unloads 1 cargo batch from the parked incoming truck bed and automatically starts
        /// depart/replace when the truck becomes empty.
        /// </summary>
        public bool TryUnloadOne(bool showFeedback = true)
        {
            InitializeIfNeeded();
            if (_state != TruckState.Parked)
                return false;

            if (_cargoRemaining <= 0)
            {
                _state = TruckState.EmptyPause;
                _stateTimer = 0f;
                return false;
            }

            _cargoRemaining--;
            SyncCargoVisuals();
            _bedBounceTimer = 0.34f;

            if (_cargoRemaining <= 0)
            {
                _state = TruckState.EmptyPause;
                _stateTimer = 0f;
                if (showFeedback && _floatingSpawner != null)
                    _floatingSpawner.SpawnText(_parkedPos + Vector3.up * 1.95f, "TRUCK EMPTY!", new Color(1f, 0.75f, 0.25f, 1f));
            }
            return true;
        }

        /// <summary>
        /// Triggers only the initial arrival roll-in (used on clean Step 0 yard start / reset).
        /// </summary>
        public void PlayArriveOnly()
        {
            InitializeIfNeeded();
            ResetFullLoad(false);
            _state = TruckState.Arriving;
            _stateTimer = 0f;
            transform.position = _parkedPos + _arriveStartOffset;
        }

        /// <summary>
        /// Refills the truck cargo bed completely and parks at the bay immediately.
        /// </summary>
        public void ResetFullLoad(bool cyclePaint)
        {
            InitializeIfNeeded();
            if (cyclePaint)
                _paletteIndex = (_paletteIndex + 1) % CabPalette.Length;

            _cargoRemaining = Capacity;
            _state = TruckState.Parked;
            _stateTimer = 0f;
            _bedBounceTimer = 0f;
            transform.position = _parkedPos;
            transform.rotation = _parkedRot;
            transform.localScale = Vector3.one;
            if (_dumpBed != null)
                _dumpBed.localRotation = _bedBaseRot;

            SyncCargoVisuals();
            ApplyCabTint(CabPalette[_paletteIndex]);
        }

        private void BeginDepart()
        {
            _state = TruckState.Departing;
            _stateTimer = 0f;
            if (_dumpBed != null)
                _dumpBed.localRotation = _bedBaseRot;

            if (_floatingSpawner != null)
                _floatingSpawner.SpawnText(_parkedPos + Vector3.up * 2.1f, "NEXT TRUCK!", new Color(0.45f, 0.88f, 1f, 1f));
            if (FactoryVfxController.Instance != null)
                FactoryVfxController.Instance.PlayTruckPuff(_parkedPos + Vector3.up * 1.15f);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("truck_horn");
        }

        private void BeginNextTruckArrival()
        {
            _paletteIndex = (_paletteIndex + 1) % CabPalette.Length;
            ApplyCabTint(CabPalette[_paletteIndex]);
            _cargoRemaining = Capacity;
            SyncCargoVisuals();
            _state = TruckState.Arriving;
            _stateTimer = 0f;
            transform.position = _parkedPos + _arriveStartOffset;
        }

        private void SyncCargoVisuals()
        {
            if (_cargoScrapItems == null) return;
            for (int i = 0; i < _cargoScrapItems.Length; i++)
            {
                if (_cargoScrapItems[i] != null)
                    _cargoScrapItems[i].SetActive(i < _cargoRemaining);
            }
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

        private void UpdateBedBounce(float dt)
        {
            if (_bedBounceTimer <= 0f) return;
            _bedBounceTimer -= dt;
            if (_dumpBed != null)
            {
                float tilt = Mathf.Sin(Mathf.Clamp01(_bedBounceTimer / 0.34f) * Mathf.PI) * -14f;
                _dumpBed.localRotation = _bedBaseRot * Quaternion.Euler(0f, 0f, tilt);
            }
            if (_bedBounceTimer <= 0f)
            {
                if (_dumpBed != null)
                    _dumpBed.localRotation = _bedBaseRot;
                if (_state == TruckState.Parked)
                    transform.localScale = Vector3.one;
            }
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
    }
}

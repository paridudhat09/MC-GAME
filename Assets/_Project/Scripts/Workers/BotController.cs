using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;

namespace ScrapRecyclingFactoryTycoon.Workers
{
    /// <summary>
    /// Waypoint-patrolling 3D Factory Bot supporting Collector Bot (scrap-spawning),
    /// Loader Bot, Repair Drone (overhead rotor spin), and Seller AI units, scaling patrol
    /// speed and carried batch cleanly from WorkerDataSO.
    /// </summary>
    public class BotController : MonoBehaviour
    {
        [Header("Binding & Route")]
        [SerializeField] private string _workerId = "collector";
        [SerializeField] private bool _activeByDefault = false;
        [SerializeField] private bool _spawnsBeltScrap = false;
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private IncomingTruckController _unloadTruck;
        [SerializeField] private Transform _pickupWaypoint;
        [SerializeField] private Transform _dropoffWaypoint;
        [SerializeField] private GameObject _carriedScrapVisual;
        [SerializeField] private Transform _rotorPart;

        private bool _headingToDropoff = true;
        private float _pauseTimer;
        private float _baseY;

        public string WorkerId => _workerId;
        public int DeliveredBatches { get; private set; }

        private void Awake()
        {
            _baseY = transform.position.y;
            if (_pickupWaypoint != null)
                transform.position = _pickupWaypoint.position;
            SetCarrying(_unloadTruck == null);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (!IsBotActive()) return;
            if (_pickupWaypoint == null || _dropoffWaypoint == null) return;

            float dt = Time.deltaTime;
            if (_rotorPart != null)
                _rotorPart.Rotate(Vector3.up, 720f * dt, Space.Self);

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                return;
            }

            float speed = GetSpeed();
            Transform target = _headingToDropoff ? _dropoffWaypoint : _pickupWaypoint;
            Vector3 targetPos = new Vector3(target.position.x, _baseY, target.position.z);

            Vector3 curr = transform.position;
            Vector3 flatCurr = new Vector3(curr.x, _baseY, curr.z);
            Vector3 dir = targetPos - flatCurr;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 10f);
            }

            flatCurr = Vector3.MoveTowards(flatCurr, targetPos, speed * dt);
            float hover = Mathf.Sin(Time.time * 5.2f) * (_rotorPart != null ? 0.14f : 0.05f);
            transform.position = new Vector3(flatCurr.x, _baseY + hover, flatCurr.z);

            if ((flatCurr - targetPos).sqrMagnitude < 0.02f)
            {
                if (_headingToDropoff)
                {
                    if (_spawnsBeltScrap && _conveyor != null)
                        _conveyor.SpawnBurst(GetBatchSize());
                    DeliveredBatches++;
                    SetCarrying(false);
                    _pauseTimer = 0.22f;
                }
                else
                {
                    if (_unloadTruck != null)
                    {
                        // Wait cleanly at curb while empty truck leaves and fresh truck parks
                        if (!_unloadTruck.IsReadyForUnload || !_unloadTruck.TryUnloadOne(true))
                        {
                            SetCarrying(false);
                            if (_unloadTruck.transform != null)
                            {
                                Vector3 lookVec = _unloadTruck.transform.position - transform.position;
                                lookVec.y = 0f;
                                if (lookVec.sqrMagnitude > 0.01f)
                                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookVec.normalized, Vector3.up), dt * 8f);
                            }
                            return;
                        }
                    }

                    SetCarrying(true);
                    _pauseTimer = 0.20f;
                }

                _headingToDropoff = !_headingToDropoff;
            }
        }

        public bool IsBotActive()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null || d.starterBuildStep < 2)
                return false;

            if (_workerId == "collector")
            {
                if (!d.automationUnlocked) return false;
                if (_activeByDefault) return true;
            }

            if (EconomyManager.Instance == null) return false;
            var entry = EconomyManager.Instance.GetWorkerEntry(_workerId);
            return entry != null && entry.unlocked;
        }

        private float GetSpeed()
        {
            float baseSpd = 2.2f;
            if (EconomyManager.Instance != null)
            {
                var data = EconomyManager.Instance.GetWorkerData(_workerId);
                var entry = EconomyManager.Instance.GetWorkerEntry(_workerId);
                int lvl = entry != null && entry.level > 0 ? entry.level : 1;
                if (data != null) baseSpd = data.GetSpeed(lvl);
                if (EconomyManager.Instance.Is2xBoostActive) baseSpd *= 1.4f;
            }
            return baseSpd;
        }

        private int GetBatchSize()
        {
            if (EconomyManager.Instance == null) return 1;
            var data = EconomyManager.Instance.GetWorkerData(_workerId);
            var entry = EconomyManager.Instance.GetWorkerEntry(_workerId);
            int lvl = entry != null && entry.level > 0 ? entry.level : 1;
            return data != null ? Mathf.Clamp(data.GetCapacity(lvl), 1, 5) : 1;
        }

        private void SetCarrying(bool carrying)
        {
            if (_carriedScrapVisual != null)
                _carriedScrapVisual.SetActive(carrying);
        }
    }
}

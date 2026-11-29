using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Controls the upgradeable 3D Export Packing Station (dock_packer) at the end of the conveyor:
    /// scales up with upgrade levels, animates the hydraulic crate-sealing press when active or
    /// operated by Packer Bot, and unlocks extra crate stacks & Lv.25 Golden Tier Crown.
    /// </summary>
    public class ExportPackerStation : MonoBehaviour
    {
        [SerializeField] private string _machineId = "dock_packer";
        [SerializeField] private string _workerId = "packer_bot";
        [SerializeField] private Transform _sealerPressArm;
        [SerializeField] private Transform _crateSpinner;
        [SerializeField] private GameObject _bonusCrateStack;
        [SerializeField] private GameObject _tierCrown;
        [SerializeField] private Renderer _statusBeacon;

        private float _bounceTimer;
        private float _upgradePopTimer;
        private Vector3 _sealerBasePos;
        private bool _hasSealerPos;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (_sealerPressArm != null)
            {
                _sealerBasePos = _sealerPressArm.localPosition;
                _hasSealerPos = true;
            }
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            EventBus.OnMachineUpgraded += OnMachineUpgraded;
            EventBus.OnWorkerUpgraded += OnWorkerUpgraded;
            RefreshVisuals(false);
        }

        private void OnDisable()
        {
            EventBus.OnMachineUpgraded -= OnMachineUpgraded;
            EventBus.OnWorkerUpgraded -= OnWorkerUpgraded;
        }

        private void Start()
        {
            RefreshVisuals(false);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            float baseScale = GetUpgradedBaseScale();
            float appliedScale = baseScale;

            if (_upgradePopTimer > 0f)
            {
                _upgradePopTimer -= dt;
                float u = 1f - Mathf.Clamp01(_upgradePopTimer / 0.30f);
                appliedScale = baseScale * (1f + Mathf.Sin(u * Mathf.PI) * 0.12f);
            }
            else if (_bounceTimer > 0f)
            {
                _bounceTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _bounceTimer) * 20f) * 0.08f;
                appliedScale = baseScale * s;
            }

            transform.localScale = Vector3.one * appliedScale;

            float speed = GetAnimationSpeed();
            if (_hasSealerPos && _sealerPressArm != null)
            {
                float stroke = Mathf.Sin(Time.time * 4.5f * speed) * 0.08f;
                _sealerPressArm.localPosition = _sealerBasePos + new Vector3(0f, stroke, 0f);
            }

            if (_crateSpinner != null)
            {
                _crateSpinner.Rotate(Vector3.up, 75f * speed * dt, Space.Self);
            }
        }

        public void TriggerPackBounce()
        {
            _bounceTimer = 0.24f;
        }

        public float GetUpgradedBaseScale()
        {
            int lvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel(_machineId) : 0;
            if (lvl <= 1) return 1.0f;
            float early = Mathf.Min(0.12f, (lvl - 1) * 0.014f);
            float late = Mathf.Min(0.14f, Mathf.Max(0, lvl - 10) * 0.0035f);
            return 1.0f + early + late;
        }

        public void RefreshVisuals(bool pop)
        {
            int lvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel(_machineId) : 0;
            var worker = EconomyManager.Instance != null ? EconomyManager.Instance.GetWorkerEntry(_workerId) : null;
            bool workerActive = worker != null && worker.unlocked;

            if (pop) _upgradePopTimer = 0.30f;
            transform.localScale = Vector3.one * GetUpgradedBaseScale();

            if (_bonusCrateStack != null) _bonusCrateStack.SetActive(lvl >= 5 || workerActive);
            if (_tierCrown != null) _tierCrown.SetActive(lvl >= 25);

            if (_statusBeacon != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                Color col = (lvl > 0 || workerActive)
                    ? new Color(0.22f, 0.92f, 0.45f)
                    : new Color(1f, 0.78f, 0.18f);
                _statusBeacon.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, col);
                _mpb.SetColor(ColorId, col);
                _statusBeacon.SetPropertyBlock(_mpb);
            }
        }

        private float GetAnimationSpeed()
        {
            float spd = 1f;
            if (EconomyManager.Instance != null)
            {
                int lvl = EconomyManager.Instance.GetMachineLevel(_machineId);
                if (lvl > 0)
                {
                    var d = EconomyManager.Instance.GetMachineData(_machineId);
                    if (d != null) spd *= d.GetSpeedAtLevel(lvl);
                }
                var w = EconomyManager.Instance.GetWorkerEntry(_workerId);
                if (w != null && w.unlocked) spd *= 1.35f;
                if (EconomyManager.Instance.Is2xBoostActive) spd *= 1.5f;
            }
            return Mathf.Clamp(spd, 0.8f, 3.2f);
        }

        private void OnMachineUpgraded(string id, int _)
        {
            if (id == _machineId) RefreshVisuals(true);
        }

        private void OnWorkerUpgraded(string id, int _)
        {
            if (id == _workerId) RefreshVisuals(true);
        }
    }
}

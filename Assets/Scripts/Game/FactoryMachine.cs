using System;
using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Controls an individual recycling machine (Sorter, Shredder, Melter/Press, Packer),
    /// including upgrades, throughput speed, animations, and random breakdowns.
    /// </summary>
    public class MachineController : MonoBehaviour
    {
        public string MachineName = "Sorter";
        public string RoleDescription = "Sorts raw scrap";
        public ProcessStage OutputStage = ProcessStage.Sorted;
        public int Level = 1;
        public int MaxLevel = 20;
        public double BaseUpgradeCost = 100;
        public float BaseProcessTime = 0.9f;

        [Header("Visuals")]
        public Transform RotatingPart;
        public Transform BobbingPart;
        public Renderer StatusLight;

        public bool IsBroken { get; private set; }
        public bool HasBottleneck { get; set; }

        private float _breakdownTimer;
        private float _processCooldown;
        private float _boostFlash;
        private Material _lightMat;

        public event Action<MachineController> OnMachineClicked;

        private void Start()
        {
            _breakdownTimer = UnityEngine.Random.Range(180f, 360f);
            if (StatusLight != null)
            {
                _lightMat = Palette.CreateLitMaterial(MachineName + "_Light", Palette.EcoGreen, 0.5f, 0f);
                StatusLight.sharedMaterial = _lightMat;
            }
            UpdateLight();
        }

        private void Update()
        {
            float mult = GameManager.Instance != null ? GameManager.Instance.GlobalSpeedMultiplier : 1f;

            if (!IsBroken)
            {
                if (RotatingPart != null)
                    RotatingPart.Rotate(Vector3.up, 90f * SpeedMultiplier * mult * Time.deltaTime, Space.Self);

                if (BobbingPart != null)
                {
                    float y = Mathf.Sin(Time.time * 5f * SpeedMultiplier * mult) * 0.08f;
                    var p = BobbingPart.localPosition;
                    BobbingPart.localPosition = new Vector3(p.x, 0.85f + y, p.z);
                }

                _breakdownTimer -= Time.deltaTime;
                if (_breakdownTimer <= 0f)
                {
                    TriggerBreakdown();
                }
            }

            if (_processCooldown > 0f)
                _processCooldown -= Time.deltaTime * SpeedMultiplier * mult;

            if (_boostFlash > 0f)
            {
                _boostFlash -= Time.deltaTime;
                float s = 1f + Mathf.Sin(_boostFlash * 15f) * 0.08f;
                transform.localScale = new Vector3(s, s, s);
                if (_boostFlash <= 0f) transform.localScale = Vector3.one;
            }

            UpdateLight();
        }

        private void OnMouseDown()
        {
            if (IsBroken)
            {
                Repair();
                return;
            }
            TapBoost();
        }

        public void TapBoost()
        {
            _processCooldown = Mathf.Max(0f, _processCooldown - 0.35f);
            _boostFlash = 0.25f;
            OnMachineClicked?.Invoke(this);
        }

        public float SpeedMultiplier => 1f + (Level - 1) * 0.08f;

        public double GetUpgradeCost()
        {
            return System.Math.Round(BaseUpgradeCost * System.Math.Pow(1.16, Level - 1));
        }

        public bool TryUpgrade()
        {
            if (Level >= MaxLevel || GameManager.Instance == null) return false;
            double cost = GetUpgradeCost();
            if (!GameManager.Instance.SpendCoins(cost)) return false;
            Level++;
            _boostFlash = 0.4f;
            return true;
        }

        public bool CanProcess()
        {
            if (IsBroken) return false;
            if (_processCooldown > 0f) return false;
            _processCooldown = BaseProcessTime;
            return true;
        }

        public void TriggerBreakdown()
        {
            IsBroken = true;
            UpdateLight();
        }

        public void Repair()
        {
            IsBroken = false;
            _breakdownTimer = UnityEngine.Random.Range(240f, 420f);
            _boostFlash = 0.3f;
            UpdateLight();
        }

        private void UpdateLight()
        {
            if (_lightMat == null) return;
            Color c = IsBroken ? Palette.ShredderRed : (HasBottleneck ? Palette.PressAmber : Palette.EcoGreen);
            if (_lightMat.HasProperty("_BaseColor")) _lightMat.SetColor("_BaseColor", c);
            else _lightMat.color = c;
        }
    }
}

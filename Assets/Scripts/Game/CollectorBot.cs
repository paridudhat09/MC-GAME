using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    public enum BotRoleType
    {
        Collector = 0,
        Loader = 1,
        Repair = 2,
        Seller = 3
    }

    /// <summary>
    /// Automated helper bot (Collector Bot, Loader Bot, Repair Drone, Seller AI)
    /// that patrols the factory, automates tasks, and supports custom shop skins.
    /// </summary>
    public class CollectorBot : MonoBehaviour
    {
        public string BotName = "Collector Bot";
        public string Role = "Auto-unloads scrap trucks";
        public BotRoleType RoleType = BotRoleType.Collector;
        public bool IsUnlocked = false;
        public int Level = 1;
        public int MaxLevel = 10;
        public double UnlockCost = 1500;
        public double UpgradeBaseCost = 500;
        public Color DefaultBodyColor = new Color(0.23f, 0.53f, 1f);

        [Header("Behavior")]
        public TruckController IncomingTruck;
        public MachineController[] WatchedMachines;
        public bool CanAutoRepair = false;
        public Vector3 PatrolPointA;
        public Vector3 PatrolPointB;

        private float _actionTimer;
        private bool _goingToB = true;
        private Material _bodyMat;

        private void Awake()
        {
            var body = transform.Find("Body");
            if (body != null)
            {
                var r = body.GetComponent<Renderer>();
                if (r != null) _bodyMat = r.sharedMaterial;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBotSkinChanged += ApplySkin;
                ApplySkin(GameManager.Instance.EquippedBotSkin);
                RefreshSellerBonus();
            }
            gameObject.SetActive(IsUnlocked);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnBotSkinChanged -= ApplySkin;
        }

        private void Update()
        {
            if (!IsUnlocked) return;

            float speed = (2.0f + Level * 0.35f) * (GameManager.Instance != null ? GameManager.Instance.GlobalSpeedMultiplier : 1f);
            Vector3 target = _goingToB ? PatrolPointB : PatrolPointA;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, target) < 0.1f)
                _goingToB = !_goingToB;

            // Gentle hover/bob
            transform.position += Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.002f);

            _actionTimer += Time.deltaTime;
            float interval = Mathf.Max(0.4f, 1.8f - Level * 0.12f);
            if (_actionTimer >= interval)
            {
                _actionTimer = 0f;
                if (IncomingTruck != null && (RoleType == BotRoleType.Collector || RoleType == BotRoleType.Loader))
                {
                    int batch = RoleType == BotRoleType.Loader ? 2 : 1;
                    for (int i = 0; i < batch; i++) IncomingTruck.UnloadOneScrap();
                }

                if ((CanAutoRepair || RoleType == BotRoleType.Repair) && WatchedMachines != null)
                {
                    foreach (var m in WatchedMachines)
                    {
                        if (m != null && m.IsBroken) m.Repair();
                    }
                }
            }
        }

        public double GetActionCost()
        {
            if (!IsUnlocked) return UnlockCost;
            return System.Math.Round(UpgradeBaseCost * System.Math.Pow(1.25, Level - 1));
        }

        public bool TryUnlockOrUpgrade()
        {
            if (GameManager.Instance == null) return false;
            if (IsUnlocked && Level >= MaxLevel) return false;
            double cost = GetActionCost();
            if (!GameManager.Instance.SpendCoins(cost)) return false;

            if (!IsUnlocked)
            {
                IsUnlocked = true;
                gameObject.SetActive(true);
            }
            else
            {
                Level++;
            }
            RefreshSellerBonus();
            return true;
        }

        private void RefreshSellerBonus()
        {
            if (RoleType == BotRoleType.Seller && GameManager.Instance != null)
            {
                GameManager.Instance.SellerBonusMultiplier = IsUnlocked ? (1f + Level * 0.12f) : 1f;
            }
        }

        public void ApplySkin(string skinId)
        {
            if (_bodyMat == null) return;
            Color targetColor = skinId switch
            {
                "Gold" => Palette.Hex("#FACC15"),
                "Cyber" => Palette.Hex("#C084FC"),
                "Eco" => Palette.Hex("#4ADE80"),
                _ => DefaultBodyColor
            };
            if (_bodyMat.HasProperty("_BaseColor")) _bodyMat.SetColor("_BaseColor", targetColor);
            else _bodyMat.color = targetColor;
        }
    }
}

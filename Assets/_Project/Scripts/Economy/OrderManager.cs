using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.States;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// Manages up to 3 persistent timed Buyer Order contracts synced with SaveData.activeOrders,
    /// filling from conveyor deliveries and idle production and paying Coins, Gems & Green Score.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        public static OrderManager Instance { get; private set; }

        [SerializeField] private int _maxActiveOrders = 3;

        private struct OrderTemplate
        {
            public string buyer;
            public string resource;
            public string typeKey;
            public int minStage;
            public int baseUnits;
            public double rewardMult;
            public int gems;
            public float duration;
        }

        private static readonly OrderTemplate[] Templates =
        {
            new OrderTemplate { buyer = "City Collector",   resource = "Raw Plastic",    typeKey = "raw",     minStage = 1, baseUnits = 10, rewardMult = 18.0, gems = 2, duration = 240f },
            new OrderTemplate { buyer = "GreenPack Co.",    resource = "Sorted Bales",   typeKey = "sorted",  minStage = 1, baseUnits = 14, rewardMult = 26.0, gems = 3, duration = 270f },
            new OrderTemplate { buyer = "EcoLogistics",     resource = "Packed Crates",  typeKey = "crates",  minStage = 1, baseUnits = 18, rewardMult = 36.0, gems = 4, duration = 300f },
            new OrderTemplate { buyer = "Metro SteelWorks", resource = "Aluminum Ingots",typeKey = "ingots",  minStage = 2, baseUnits = 20, rewardMult = 45.0, gems = 5, duration = 320f },
            new OrderTemplate { buyer = "PurePoly Ltd.",    resource = "Plastic Pellets",typeKey = "pellets", minStage = 3, baseUnits = 24, rewardMult = 58.0, gems = 6, duration = 340f },
            new OrderTemplate { buyer = "EcoCert Agency",   resource = "Eco Verified",   typeKey = "eco",     minStage = 3, baseUnits = 28, rewardMult = 72.0, gems = 8, duration = 360f },
        };

        private float _idleUnitAccum;
        private int _nextTemplateCursor;
        private float _uiNotifyTimer;

        public static event Action OnOrdersUpdated;

        public IReadOnlyList<BuyerOrderEntry> ActiveOrders =>
            GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.activeOrders
                : null;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            EnsureActiveOrders();
        }

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnProgressionChanged;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnProgressionChanged;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.CurrentState != GameState.Playing)
                return;

            EnsureActiveOrders();
            var list = gm.Data.activeOrders;
            float dt = Time.deltaTime;
            bool dirty = false;

            // Accumulate passive deliveries when automated factory runs
            if (gm.Data.automationUnlocked && gm.Data.starterBuildStep >= 2)
            {
                float rate = 0.45f;
                if (EconomyManager.Instance != null)
                {
                    if (EconomyManager.Instance.Is2xBoostActive) rate *= 1.6f;
                    var collectorEntry = EconomyManager.Instance.GetWorkerEntry("collector");
                    if (collectorEntry != null && collectorEntry.unlocked)
                        rate += Mathf.Min(1.5f, collectorEntry.level * 0.08f);
                }

                _idleUnitAccum += rate * dt;
                if (_idleUnitAccum >= 1f)
                {
                    int whole = Mathf.FloorToInt(_idleUnitAccum);
                    _idleUnitAccum -= whole;
                    ApplyUnitsToOrders(whole);
                    dirty = true;
                }
            }

            // Tick countdown timers on incomplete contracts
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var o = list[i];
                if (o == null) continue;
                if (o.deliveredUnits >= o.requiredUnits) continue;

                o.remainingSeconds -= dt;
                if (o.remainingSeconds <= 0f)
                {
                    list[i] = CreateOrderForStage(gm.Data.currentStage);
                    dirty = true;
                }
            }

            _uiNotifyTimer += dt;
            if (dirty || _uiNotifyTimer >= 0.5f)
            {
                _uiNotifyTimer = 0f;
                OnOrdersUpdated?.Invoke();
            }
        }

        /// <summary>
        /// Guarantees 3 active Buyer Order entries exist in SaveData without resetting completed progress.
        /// </summary>
        public void EnsureActiveOrders()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            var list = gm.Data.activeOrders;
            if (list == null)
            {
                gm.Data.activeOrders = new List<BuyerOrderEntry>();
                list = gm.Data.activeOrders;
            }

            int stage = Mathf.Max(1, gm.Data.currentStage);
            while (list.Count < _maxActiveOrders)
                list.Add(CreateOrderForStage(stage));
        }

        /// <summary>
        /// Adds real production deliveries from ConveyorSystem batches to active incomplete orders.
        /// </summary>
        public void NotifyScrapDelivered(int units)
        {
            if (units <= 0) return;
            EnsureActiveOrders();
            ApplyUnitsToOrders(units);
            OnOrdersUpdated?.Invoke();
        }

        /// <summary>
        /// Claims Coins, Gems & Green Score once an order reaches requiredUnits, then issues a fresh contract.
        /// </summary>
        public bool TryCollectOrder(string orderId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || string.IsNullOrEmpty(orderId)) return false;

            var list = gm.Data.activeOrders;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o == null || o.orderId != orderId) continue;
                if (o.deliveredUnits < o.requiredUnits) return false;

                double coins = Math.Max(50.0, o.coinReward);
                int gems = Mathf.Max(1, o.gemReward);

                gm.AddCoins(coins);
                gm.AddGems(gems);
                gm.Data.totalOrdersCompleted++;
                gm.Data.orderStreak++;
                gm.Data.greenScore = Mathf.Min(100f, gm.Data.greenScore + 2f);

                EventBus.RaiseOrderCompleted(o.orderId, coins, gems);
                EventBus.RaiseGreenScoreChanged(gm.Data.greenScore);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("collect");

                list[i] = CreateOrderForStage(gm.Data.currentStage);
                gm.SaveNow();
                OnOrdersUpdated?.Invoke();
                return true;
            }
            return false;
        }

        public bool IsAnyOrderReady()
        {
            var list = ActiveOrders;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].deliveredUnits >= list[i].requiredUnits)
                    return true;
            }
            return false;
        }

        private void ApplyUnitsToOrders(int units)
        {
            var list = ActiveOrders;
            if (list == null || units <= 0) return;

            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o == null || o.deliveredUnits >= o.requiredUnits) continue;
                o.deliveredUnits = Mathf.Min(o.requiredUnits, o.deliveredUnits + units);
            }
            GameManager.Instance?.MarkSaveDirty();
        }

        private BuyerOrderEntry CreateOrderForStage(int stage)
        {
            var eligible = new List<OrderTemplate>();
            for (int i = 0; i < Templates.Length; i++)
            {
                if (Templates[i].minStage <= stage)
                    eligible.Add(Templates[i]);
            }
            if (eligible.Count == 0) eligible.Add(Templates[0]);

            int pick = _nextTemplateCursor % eligible.Count;
            _nextTemplateCursor++;
            OrderTemplate tpl = eligible[pick];

            double rate = EconomyManager.Instance != null ? EconomyManager.Instance.TotalIncomePerSec : 4.0;
            double streakMult = 1.0 + Math.Min(1.5, (GameManager.Instance?.Data?.orderStreak ?? 0) * 0.05);
            var spm = StateProgressionManager.Instance;
            double specMult = spm != null ? spm.GetSpecialtyExportMultiplier() * spm.GetNewGamePlusRewardMultiplier() : 1.0;
            double coins = Math.Max(80.0, Math.Round(rate * tpl.rewardMult * streakMult * specMult));
            int req = tpl.baseUnits + Math.Min(30, (stage - 1) * 4);

            return new BuyerOrderEntry
            {
                orderId = Guid.NewGuid().ToString("N").Substring(0, 8),
                buyerName = tpl.buyer,
                resourceName = tpl.resource,
                resourceType = tpl.typeKey,
                requiredUnits = req,
                deliveredUnits = 0,
                coinReward = coins,
                gemReward = tpl.gems,
                remainingSeconds = tpl.duration,
                durationSeconds = tpl.duration,
                minStage = tpl.minStage
            };
        }

        private void OnProgressionChanged(int _) => EnsureActiveOrders();
    }
}

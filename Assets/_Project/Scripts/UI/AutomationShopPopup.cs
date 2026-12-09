using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Pure In-Game Automation & Boost Shop popup (zero real-money IAP, zero ads).
    /// Allows unlocking Collector Bot automation ($150 Coins), 2x Speed Turbo (3 Gems),
    /// and Express Scrap Surge ($40 Coins).
    /// </summary>
    public class AutomationShopPopup : ScreenBase
    {
        [Header("Navigation & Balance")]
        [SerializeField] private UnityEngine.UI.Button _closeButton;
        [SerializeField] private TMP_Text _balanceText;
        [SerializeField] private TMP_Text _statusBannerText;

        [Header("Card 1: Collector Bot Automation")]
        [SerializeField] private UnityEngine.UI.Button _buyAutoBotButton;
        [SerializeField] private TMP_Text _buyAutoBotLabel;
        [SerializeField] private TMP_Text _autoBotDescText;

        [Header("Card 2: 2x Speed Turbo (5m)")]
        [SerializeField] private UnityEngine.UI.Button _buyTurboButton;
        [SerializeField] private TMP_Text _buyTurboLabel;

        [Header("Card 3: Express Scrap Delivery")]
        [SerializeField] private UnityEngine.UI.Button _buySurgeButton;
        [SerializeField] private TMP_Text _buySurgeLabel;

        [Header("Scene Links")]
        [SerializeField] private FactoryStarterController _starterController;
        [SerializeField] private ConveyorSystem _conveyor;

        private const int TurboGemCost = 3;
        private const double SurgeCoinCost = 40.0;

        public RectTransform BuyAutoBotButtonRect => _buyAutoBotButton != null ? _buyAutoBotButton.GetComponent<RectTransform>() : null;
        public RectTransform CloseButtonRect => _closeButton != null ? _closeButton.GetComponent<RectTransform>() : null;

        protected override void Awake()
        {
            base.Awake();
            if (_closeButton != null) _closeButton.onClick.AddListener(CloseSelf);
            if (_buyAutoBotButton != null) _buyAutoBotButton.onClick.AddListener(OnBuyAutoBot);
            if (_buyTurboButton != null) _buyTurboButton.onClick.AddListener(OnBuyTurbo);
            if (_buySurgeButton != null) _buySurgeButton.onClick.AddListener(OnBuySurge);
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnCurrencyChanged;
            EventBus.OnGemsChanged += OnCurrencyChangedInt;
            FactoryStarterController.OnStarterProgressionChanged += RefreshUI;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnCurrencyChanged;
            EventBus.OnGemsChanged -= OnCurrencyChangedInt;
            FactoryStarterController.OnStarterProgressionChanged -= RefreshUI;
        }

        protected override void OnShown()
        {
            RefreshUI();
        }

        public void RefreshUI()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null) return;

            if (_balanceText != null)
                _balanceText.text = $"Coins: ${NumberFormatter.Format(d.coins)}   |   Gems: {d.gems}";

            bool autoDone = d.automationUnlocked;
            bool stepReady = d.starterBuildStep >= 2;

            if (_buyAutoBotButton != null)
                _buyAutoBotButton.interactable = !autoDone && stepReady && d.coins >= FactoryStarterController.AutomationBotCost;

            if (_buyAutoBotLabel != null)
                _buyAutoBotLabel.text = autoDone ? "ACTIVE" : (stepReady ? $"BUY\n${FactoryStarterController.AutomationBotCost:F0}" : "LOCKED");

            if (_autoBotDescText != null)
                _autoBotDescText.text = autoDone
                    ? "Auto-collecting scrap & generating idle Coins!"
                    : (stepReady
                        ? "Auto-loads conveyor & turns ON continuous idle Coins!"
                        : "First build Track & Sorter on your factory yard.");

            bool boostOn = EconomyManager.Instance != null && EconomyManager.Instance.Is2xBoostActive;
            if (_buyTurboButton != null)
                _buyTurboButton.interactable = d.gems >= TurboGemCost;
            if (_buyTurboLabel != null)
                _buyTurboLabel.text = boostOn ? $"EXTEND\n{TurboGemCost} GEMS" : $"ACTIVATE\n{TurboGemCost} GEMS";

            bool canSurge = d.starterBuildStep >= 1 && d.coins >= SurgeCoinCost;
            if (_buySurgeButton != null)
                _buySurgeButton.interactable = canSurge;
            if (_buySurgeLabel != null)
                _buySurgeLabel.text = d.starterBuildStep >= 1 ? $"DROP +8\n${SurgeCoinCost:F0}" : "LOCKED";

            if (_statusBannerText != null)
            {
                if (autoDone)
                    _statusBannerText.text = "Factory Automated! Use 2x Turbo + Express Drop for mega Coins!";
                else if (stepReady)
                    _statusBannerText.text = "Buy Collector Bot above to automate your factory!";
                else
                    _statusBannerText.text = "Build Conveyor & Sorter on your yard first!";
            }
        }

        private void OnBuyAutoBot()
        {
            if (_starterController != null && _starterController.TryUnlockAutomationBot())
            {
                if (_statusBannerText != null)
                    _statusBannerText.text = "Collector Bot Activated! Automation running!";
                RefreshUI();
            }
            else if (_statusBannerText != null)
            {
                _statusBannerText.text = $"Need Track+Sorter & ${FactoryStarterController.AutomationBotCost:F0} Coins!";
            }
        }

        private void OnBuyTurbo()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.TrySpendGems(TurboGemCost))
            {
                if (_statusBannerText != null) _statusBannerText.text = $"Need {TurboGemCost} Gems!";
                return;
            }

            EconomyManager.Instance?.Activate2xBoost(300f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("collect");
            if (_statusBannerText != null) _statusBannerText.text = "2x Speed Turbo activated for 5 mins!";
            RefreshUI();
        }

        private void OnBuySurge()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.Data.starterBuildStep < 1) return;
            if (!gm.TrySpendCoins(SurgeCoinCost))
            {
                if (_statusBannerText != null) _statusBannerText.text = $"Need ${SurgeCoinCost:F0} Coins!";
                return;
            }

            _conveyor?.SpawnBurst(8);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("collect");
            if (_statusBannerText != null) _statusBannerText.text = "+8 Express Scrap dropped onto conveyor!";
            RefreshUI();
        }

        private void CloseSelf()
        {
            if (UIManager.Instance != null && UIManager.Instance.PopupCount > 0)
                UIManager.Instance.PopPopup();
            else
                Hide();
        }

        private void OnCurrencyChanged(double _, double __) { if (IsVisible) RefreshUI(); }
        private void OnCurrencyChangedInt(int _, int __) { if (IsVisible) RefreshUI(); }
    }
}

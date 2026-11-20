using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Event-driven M3 Game scene presenter validating live idle economy ticks,
    /// machine upgrade scaling, 2x boost, and OfflineEarningsPopup display before M4 HUD/3D Factory.
    /// </summary>
    public class GameEconomyView : ScreenBase
    {
        [Header("Status Display")]
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private TMP_Text _incomeRateText;
        [SerializeField] private TMP_Text _stageAndLevelText;
        [SerializeField] private TMP_Text _upgradeSorterLabel;
        [SerializeField] private TMP_Text _boostLabel;

        [Header("Interactive Controls")]
        [SerializeField] private UnityEngine.UI.Button _upgradeSorterButton;
        [SerializeField] private UnityEngine.UI.Button _boost2xButton;
        [SerializeField] private UnityEngine.UI.Button _menuButton;

        [Header("Popups")]
        [SerializeField] private OfflineEarningsPopup _offlinePopup;

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += HandleCoinsChanged;
            EventBus.OnIncomeRateChanged += HandleRateChanged;
            EventBus.OnMachineUpgraded += HandleMachineChanged;
            EventBus.OnStageUnlocked += HandleStageChanged;
            OfflineEarningsManager.OnOfflineEarningsReady += HandleOfflineReady;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= HandleCoinsChanged;
            EventBus.OnIncomeRateChanged -= HandleRateChanged;
            EventBus.OnMachineUpgraded -= HandleMachineChanged;
            EventBus.OnStageUnlocked -= HandleStageChanged;
            OfflineEarningsManager.OnOfflineEarningsReady -= HandleOfflineReady;
        }

        protected override void Awake()
        {
            base.Awake();
            if (_upgradeSorterButton != null)
                _upgradeSorterButton.onClick.AddListener(OnUpgradeSorterClicked);
            if (_boost2xButton != null)
                _boost2xButton.onClick.AddListener(OnBoost2xClicked);
            if (_menuButton != null)
                _menuButton.onClick.AddListener(ReturnToMainMenu);
        }

        private void Start()
        {
            if (_offlinePopup != null)
                _offlinePopup.gameObject.SetActive(false);

            if (GameManager.Instance != null)
                GameManager.Instance.SetState(GameState.Playing);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowPrimaryScreen(this);
            else
                Show();

            RefreshAll();

            if (OfflineEarningsManager.Instance != null && OfflineEarningsManager.Instance.TryEvaluateColdLaunch())
            {
                HandleOfflineReady(OfflineEarningsManager.Instance.PendingReward);
            }
        }

        public override bool OnBackPressed()
        {
            ReturnToMainMenu();
            return true;
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (gm == null || gm.Data == null) return;

            if (_coinsText != null)
                _coinsText.text = NumberFormatter.FormatCurrency(gm.Data.coins);

            double rate = eco != null ? eco.TotalIncomePerSec : 0.0;
            if (_incomeRateText != null)
                _incomeRateText.text = $"{NumberFormatter.FormatCurrency(rate)} / sec";

            if (_stageAndLevelText != null)
                _stageAndLevelText.text = $"Stage {gm.Data.currentStage}/10  |  Lv.{gm.Data.playerLevel}  |  GP: {gm.Data.greenPoints}";

            if (_upgradeSorterLabel != null && eco != null)
            {
                int lvl = eco.GetMachineLevel("sorter");
                double cost = eco.GetBulkUpgradeCost("sorter", 1);
                _upgradeSorterLabel.text = $"SORTER Lv.{lvl}  ->  UPGRADE ({NumberFormatter.FormatCurrency(cost)})";
                if (_upgradeSorterButton != null)
                    _upgradeSorterButton.interactable = gm.Data.coins >= cost;
            }

            if (_boostLabel != null && eco != null)
            {
                _boostLabel.text = eco.Is2xBoostActive
                    ? $"2x BOOST ACTIVE ({NumberFormatter.FormatDuration(eco.BoostRemainingSeconds)})"
                    : "ACTIVATE 2x BOOST (5m)";
            }
        }

        private void HandleOfflineReady(OfflineRewardInfo info)
        {
            if (info.isValid && _offlinePopup != null)
                _offlinePopup.BindAndShow(info);
        }

        private void HandleCoinsChanged(double _, double __) => RefreshAll();
        private void HandleRateChanged(double _) => RefreshAll();
        private void HandleMachineChanged(string _, int __) => RefreshAll();
        private void HandleStageChanged(int _) => RefreshAll();

        private void OnUpgradeSorterClicked()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.TryUpgradeMachine("sorter", 1);
        }

        private void OnBoost2xClicked()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.Activate2xBoost(300f);
            RefreshAll();
        }

        private void ReturnToMainMenu()
        {
            if (SceneFader.Instance != null)
                SceneFader.Instance.TransitionToScene("MainMenu", 0.35f);
            else
                SceneManager.LoadSceneAsync("MainMenu");
        }
    }
}

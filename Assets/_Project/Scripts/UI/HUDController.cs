using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;
using ScrapRecyclingFactoryTycoon.States;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Event-driven Screen 3 Main HUD controller: Top currency/XP/Stage bar, right-side
    /// Boost/Daily Gift/Auto-Collect floating actions, bottom 5-tab navigation dock,
    /// Settings/Offline popup wiring, and non-blocking M5-M11 status toast.
    /// </summary>
    public class HUDController : ScreenBase
    {
        [Header("Top Currencies & Settings")]
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private UnityEngine.UI.Button _coinsPlusButton;
        [SerializeField] private TMP_Text _gemsText;
        [SerializeField] private UnityEngine.UI.Button _gemsPlusButton;
        [SerializeField] private TMP_Text _greenPointsText;
        [SerializeField] private UnityEngine.UI.Button _greenPointsButton;
        [SerializeField] private UnityEngine.UI.Button _settingsButton;

        [Header("XP & Stage Progress Bar")]
        [SerializeField] private TMP_Text _incomeRateText;
        [SerializeField] private TMP_Text _playerLevelText;
        [SerializeField] private RectTransform _xpFillRect;
        [SerializeField] private TMP_Text _stageLabelText;
        [SerializeField] private RectTransform _stageFillRect;
        [SerializeField] private UnityEngine.UI.Button _nextStageButton;
        [SerializeField] private TMP_Text _nextStageLabel;

        [Header("Right Floating Actions")]
        [SerializeField] private UnityEngine.UI.Button _boost2xButton;
        [SerializeField] private TMP_Text _boost2xLabel;
        [SerializeField] private UnityEngine.UI.Button _dailyGiftButton;
        [SerializeField] private TMP_Text _dailyGiftLabel;
        [SerializeField] private UnityEngine.UI.Button _autoCollectButton;
        [SerializeField] private TMP_Text _autoCollectLabel;

        [Header("Bottom Navigation Tabs")]
        [SerializeField] private UnityEngine.UI.Button _machinesTabButton;
        [SerializeField] private UnityEngine.UI.Button _workersTabButton;
        [SerializeField] private UnityEngine.UI.Button _ordersTabButton;
        [SerializeField] private UnityEngine.UI.Button _shopTabButton;
        [SerializeField] private UnityEngine.UI.Button _cityTabButton;

        [Header("Build Onboarding")]
        [SerializeField] private GameObject _buildBannerContainer;
        [SerializeField] private TMP_Text _buildStepTitleText;
        [SerializeField] private UnityEngine.UI.Button _buildStepActionButton;
        [SerializeField] private TMP_Text _buildStepActionLabel;

        [Header("India State Selector (M13)")]
        [SerializeField] private UnityEngine.UI.Button _stateSelectorButton;
        [SerializeField] private TMP_Text _stateSelectorNameText;
        [SerializeField] private TMP_Text _stateSelectorProgressText;

        [Header("Feedback Toast & Scene Popups")]
        [SerializeField] private GameObject _toastContainer;
        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private OfflineEarningsPopup _offlinePopup;
        [SerializeField] private SettingsPopup _settingsPopup;
        [SerializeField] private AutomationShopPopup _shopPopup;
        [SerializeField] private RebirthPopup _rebirthPopup;
        [SerializeField] private MachinesPanel _machinesPanel;
        [SerializeField] private WorkersPanel _workersPanel;
        [SerializeField] private OrdersPanel _ordersPanel;
        [SerializeField] private CityPanel _cityPanel;
        [SerializeField] private FactoryController _factoryController;
        [SerializeField] private FactoryStarterController _starterController;

        private float _toastTimer;
        private float _hudRefreshTimer;
        private int _lastReportedSecond = -1;
        private ScreenBase _activeDrawerPanel;

        public static event Action<string> OnBottomTabSelected;

        protected override void Awake()
        {
            base.Awake();

            if (_coinsPlusButton != null) _coinsPlusButton.onClick.AddListener(() => ShowToast("Tap Truck or COLLECT to process extra scrap for Coins!"));
            if (_gemsPlusButton != null) _gemsPlusButton.onClick.AddListener(() => ShowToast("Earn Gems from Daily Login, Free Gift & Buyer Orders!"));
            if (_greenPointsButton != null) _greenPointsButton.onClick.AddListener(OpenRebirthPopup);
            if (_settingsButton != null) _settingsButton.onClick.AddListener(OpenSettingsPopup);
            if (_nextStageButton != null) _nextStageButton.onClick.AddListener(OnNextStageClicked);

            if (_boost2xButton != null) _boost2xButton.onClick.AddListener(OnBoost2xClicked);
            if (_dailyGiftButton != null) _dailyGiftButton.onClick.AddListener(OnDailyGiftClicked);
            if (_autoCollectButton != null) _autoCollectButton.onClick.AddListener(OnAutoCollectClicked);

            if (_machinesTabButton != null) _machinesTabButton.onClick.AddListener(ToggleMachinesPanel);
            if (_workersTabButton != null) _workersTabButton.onClick.AddListener(ToggleWorkersPanel);
            if (_ordersTabButton != null) _ordersTabButton.onClick.AddListener(ToggleOrdersPanel);
            if (_shopTabButton != null) _shopTabButton.onClick.AddListener(OpenShopPopup);
            if (_cityTabButton != null) _cityTabButton.onClick.AddListener(ToggleCityPanel);

            if (_machinesPanel != null) _machinesPanel.OnCloseRequested += CloseActiveDrawer;
            if (_workersPanel != null) _workersPanel.OnCloseRequested += CloseActiveDrawer;
            if (_ordersPanel != null) _ordersPanel.OnCloseRequested += CloseActiveDrawer;
            if (_cityPanel != null)
            {
                _cityPanel.OnCloseRequested += CloseActiveDrawer;
                _cityPanel.OnStatusMessageRequested += msg => ShowToast(msg);
            }
            if (_stateSelectorButton != null)
                _stateSelectorButton.onClick.AddListener(OpenIndiaMapDrawer);
            if (_buildStepActionButton != null) _buildStepActionButton.onClick.AddListener(OnBuildActionClicked);
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnCoinsChanged;
            EventBus.OnGemsChanged += OnGemsChanged;
            EventBus.OnGreenPointsChanged += OnGreenPointsChanged;
            EventBus.OnIncomeRateChanged += OnIncomeChanged;
            EventBus.OnStageUnlocked += OnStageChanged;
            EventBus.OnStateCompleted += OnStateCompletedHandler;
            EventBus.OnStateChanged += OnActiveStateChangedHandler;
            EventBus.OnTrophyEarned += OnTrophyEarnedHandler;
            EventBus.OnGreenIndiaCompleted += OnGreenIndiaCompletedHandler;
            EventBus.OnNewGamePlusStarted += OnNewGamePlusStartedHandler;
            OfflineEarningsManager.OnOfflineEarningsReady += HandleOfflineReady;
            FactoryStarterController.OnStarterProgressionChanged += RefreshAll;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnCoinsChanged;
            EventBus.OnGemsChanged -= OnGemsChanged;
            EventBus.OnGreenPointsChanged -= OnGreenPointsChanged;
            EventBus.OnIncomeRateChanged -= OnIncomeChanged;
            EventBus.OnStageUnlocked -= OnStageChanged;
            EventBus.OnStateCompleted -= OnStateCompletedHandler;
            EventBus.OnStateChanged -= OnActiveStateChangedHandler;
            EventBus.OnTrophyEarned -= OnTrophyEarnedHandler;
            EventBus.OnGreenIndiaCompleted -= OnGreenIndiaCompletedHandler;
            EventBus.OnNewGamePlusStarted -= OnNewGamePlusStartedHandler;
            OfflineEarningsManager.OnOfflineEarningsReady -= HandleOfflineReady;
            FactoryStarterController.OnStarterProgressionChanged -= RefreshAll;
        }

        private void Start()
        {
            if (_offlinePopup != null) _offlinePopup.gameObject.SetActive(false);
            if (_settingsPopup != null) _settingsPopup.gameObject.SetActive(false);
            if (_shopPopup != null) _shopPopup.gameObject.SetActive(false);
            if (_rebirthPopup != null) _rebirthPopup.gameObject.SetActive(false);
            if (_machinesPanel != null) _machinesPanel.gameObject.SetActive(false);
            if (_workersPanel != null) _workersPanel.gameObject.SetActive(false);
            if (_ordersPanel != null) _ordersPanel.gameObject.SetActive(false);
            if (_cityPanel != null) _cityPanel.gameObject.SetActive(false);
            if (_toastContainer != null) _toastContainer.SetActive(false);

            if (GameManager.Instance != null)
                GameManager.Instance.SetState(GameState.Playing);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowPrimaryScreen(this);
            else
                Show();

            RefreshAll();

            if (OfflineEarningsManager.Instance != null && OfflineEarningsManager.Instance.TryEvaluateColdLaunch())
                HandleOfflineReady(OfflineEarningsManager.Instance.PendingReward);
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastContainer != null)
                    _toastContainer.SetActive(false);
            }

            // Update countdown badges cleanly when 2x Boost or Auto-Collect recharge timer is active
            if (_autoCollectLabel != null && _factoryController != null)
            {
                float rem = _factoryController.CollectCooldownRemaining;
                _autoCollectLabel.text = rem > 0.1f ? $"{rem:0.0}s" : "COLLECT";
            }

            if (EconomyManager.Instance != null && EconomyManager.Instance.Is2xBoostActive)
            {
                _hudRefreshTimer += Time.unscaledDeltaTime;
                if (_hudRefreshTimer >= 0.5f)
                {
                    _hudRefreshTimer = 0f;
                    int sec = Mathf.CeilToInt(EconomyManager.Instance.BoostRemainingSeconds);
                    if (sec != _lastReportedSecond)
                    {
                        _lastReportedSecond = sec;
                        RefreshBoostLabel();
                    }
                }
            }
        }

        public override bool OnBackPressed()
        {
            if (_activeDrawerPanel != null && _activeDrawerPanel.IsVisible)
            {
                CloseActiveDrawer();
                return true;
            }
            if (_settingsPopup != null)
            {
                OpenSettingsPopup();
                return true;
            }
            return false;
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (gm == null || gm.Data == null) return;

            SaveData d = gm.Data;

            if (_coinsText != null) _coinsText.text = NumberFormatter.Format(d.coins);
            if (_gemsText != null) _gemsText.text = d.gems.ToString();
            if (_greenPointsText != null) _greenPointsText.text = d.greenPoints.ToString();

            double rate = eco != null ? eco.TotalIncomePerSec : 4.0;
            bool isManual = !d.automationUnlocked || d.starterBuildStep < 2;
            if (_incomeRateText != null)
            {
                _incomeRateText.text = isManual ? "MANUAL" : $"{NumberFormatter.FormatCurrency(rate)}/s";
                _incomeRateText.color = isManual ? new Color(1f, 0.82f, 0.40f) : new Color(0.29f, 0.87f, 0.50f);
            }

            if (_playerLevelText != null) _playerLevelText.text = $"LV.{d.playerLevel}";
            if (_xpFillRect != null && eco != null)
            {
                double req = eco.GetXpRequiredForLevel(d.playerLevel);
                float xpRatio = req > 0.0 ? Mathf.Clamp01((float)(d.playerXp / req)) : 0f;
                SetBarFill(_xpFillRect, xpRatio);
            }

            StageDataSO currStage = eco != null ? eco.GetStageData(d.currentStage) : null;
            StageDataSO nextStage = eco != null && d.currentStage < 10 ? eco.GetStageData(d.currentStage + 1) : null;

            if (_stageLabelText != null)
            {
                string stName = currStage != null ? currStage.stageName.ToUpperInvariant() : "SCRAP YARD";
                _stageLabelText.text = $"STAGE {d.currentStage}/10 - {stName}";
            }

            double nextStageCost = nextStage != null && eco != null
                ? eco.GetStageUnlockCost(nextStage.stageNumber)
                : (nextStage != null ? nextStage.unlockCost : 0.0);

            if (_stageFillRect != null)
            {
                float progress = nextStage != null && nextStageCost > 0.0
                    ? Mathf.Clamp01((float)(d.coins / nextStageCost))
                    : 1f;
                SetBarFill(_stageFillRect, progress);
            }

            if (_nextStageButton != null && _nextStageLabel != null)
            {
                var spm = StateProgressionManager.Instance;
                if (nextStage == null)
                {
                    _nextStageButton.interactable = true;
                    if (spm != null && spm.CanCompleteCurrentState())
                        _nextStageLabel.text = "COMPLETE\nSTATE";
                    else if (spm != null && spm.GetNextAvailableState() != null)
                        _nextStageLabel.text = "NEXT\nSTATE";
                    else
                        _nextStageLabel.text = "ECO\nREBIRTH";
                }
                else if (d.starterBuildStep < 2)
                {
                    _nextStageButton.interactable = false;
                    _nextStageLabel.text = "SETUP\nFIRST";
                }
                else
                {
                    _nextStageLabel.text = $"NEXT\n${NumberFormatter.Format(nextStageCost)}";
                    _nextStageButton.interactable = d.coins >= nextStageCost;
                }
            }

            RefreshBuildOnboardingBanner(d);
            RefreshStateSelectorPill(d);
            RefreshBoostLabel();
            RefreshGiftLabel();
        }

        private void RefreshStateSelectorPill(SaveData d)
        {
            var spm = StateProgressionManager.Instance;
            string stateName = "GUJARAT";
            int done = d != null ? d.stateCompletionCount : 0;
            int total = 36;

            int tier = 1;
            if (spm != null)
            {
                var st = spm.GetCurrentState();
                if (st != null && !string.IsNullOrEmpty(st.displayName))
                {
                    stateName = st.displayName.ToUpperInvariant();
                    tier = st.difficultyTier;
                }
                done = spm.GetCompletedStateCount();
                if (spm.TotalStateCount > 0) total = spm.TotalStateCount;
            }

            if (_stateSelectorNameText != null)
                _stateSelectorNameText.text = stateName;
            if (_stateSelectorProgressText != null)
            {
                bool readyToComplete = spm != null && spm.CanCompleteCurrentState();
                bool allGreen = spm != null && spm.IsAllIndiaGreen();
                int ng = spm != null ? spm.GetNewGamePlusLevel() : 0;
                string ngTag = ng > 0 ? $"  •  NG+{ng}" : "";

                if (allGreen)
                    _stateSelectorProgressText.text = $"100% GREEN! ({done}/{total}){ngTag}";
                else if (readyToComplete)
                    _stateSelectorProgressText.text = $"COMPLETE READY!  •  {done}/{total}";
                else
                    _stateSelectorProgressText.text = $"{done}/{total} GREEN  •  TIER {tier}{ngTag}";
            }
        }

        /// <summary>Closes any open bottom drawer cleanly (used before state travel overlays).</summary>
        public void CloseAllDrawersForTransition() => CloseActiveDrawer();

        /// <summary>Opens the India Map drawer directly to the 36-state map view.</summary>
        public void OpenIndiaMapDrawer()
        {
            OnBottomTabSelected?.Invoke("IndiaMap");
            if (_cityPanel == null) return;
            if (_activeDrawerPanel != _cityPanel)
            {
                CloseActiveDrawer();
                _activeDrawerPanel = _cityPanel;
                _cityPanel.Show();
            }
            _cityPanel.ShowIndiaMapTab();
        }

        private void RefreshBuildOnboardingBanner(SaveData d)
        {
            if (_buildBannerContainer == null) return;

            if (d.automationUnlocked)
            {
                _buildBannerContainer.SetActive(false);
                return;
            }

            _buildBannerContainer.SetActive(true);
            if (d.starterBuildStep == 0)
            {
                if (_buildStepTitleText != null) _buildStepTitleText.text = "STEP 1/3: BUILD CONVEYOR TRACK";
                if (_buildStepActionLabel != null) _buildStepActionLabel.text = $"BUILD ${FactoryStarterController.ConveyorBuildCost:F0}";
                if (_buildStepActionButton != null) _buildStepActionButton.interactable = d.coins >= FactoryStarterController.ConveyorBuildCost;
            }
            else if (d.starterBuildStep == 1)
            {
                if (_buildStepTitleText != null) _buildStepTitleText.text = "STEP 2/3: PLACE BLUE SORTER";
                if (_buildStepActionLabel != null) _buildStepActionLabel.text = $"BUILD ${FactoryStarterController.SorterBuildCost:F0}";
                if (_buildStepActionButton != null) _buildStepActionButton.interactable = d.coins >= FactoryStarterController.SorterBuildCost;
            }
            else
            {
                if (_buildStepTitleText != null) _buildStepTitleText.text = "MANUAL RUN: Tap Truck/Collect! Get Auto in SHOP";
                if (_buildStepActionLabel != null) _buildStepActionLabel.text = "SHOP";
                if (_buildStepActionButton != null) _buildStepActionButton.interactable = true;
            }
        }

        private void OnBuildActionClicked()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null || _starterController == null) return;

            if (d.starterBuildStep == 0)
            {
                if (_starterController.TryBuildConveyorTrack())
                    ShowToast("Track Built! Now place the Sorter Machine!");
                else
                    ShowToast("Need $25 Coins to build Conveyor!");
            }
            else if (d.starterBuildStep == 1)
            {
                if (_starterController.TryBuildSorterMachine())
                    ShowToast("Sorter Placed! Tap TRUCK or COLLECT to run manually!");
                else
                    ShowToast("Need $50 Coins to place Sorter!");
            }
            else if (!d.automationUnlocked)
            {
                OpenShopPopup();
            }
        }

        private void ToggleMachinesPanel()
        {
            OnBottomTabSelected?.Invoke("Machines");
            ToggleDrawerPanel(_machinesPanel);
        }

        private void ToggleWorkersPanel()
        {
            OnBottomTabSelected?.Invoke("Workers");
            ToggleDrawerPanel(_workersPanel);
        }

        private void ToggleOrdersPanel()
        {
            OnBottomTabSelected?.Invoke("Orders");
            ToggleDrawerPanel(_ordersPanel);
        }

        private void ToggleCityPanel()
        {
            OnBottomTabSelected?.Invoke("City");
            if (_cityPanel != null)
                ToggleDrawerPanel(_cityPanel);
            else
                HandleTabClick("City", "Eco City Export Hub active!");
        }

        private void ToggleDrawerPanel(ScreenBase panel)
        {
            if (panel == null) return;
            if (_activeDrawerPanel == panel && panel.IsVisible)
            {
                CloseActiveDrawer();
                return;
            }

            CloseActiveDrawer();
            _activeDrawerPanel = panel;
            panel.Show();
        }

        private void CloseActiveDrawer()
        {
            if (_activeDrawerPanel != null)
            {
                _activeDrawerPanel.Hide();
                _activeDrawerPanel = null;
            }
        }

        private void OpenShopPopup()
        {
            CloseActiveDrawer();
            OnBottomTabSelected?.Invoke("Shop");
            if (_shopPopup == null) return;
            if (UIManager.Instance != null)
                UIManager.Instance.PushPopup(_shopPopup);
            else
                _shopPopup.Show();
        }

        public void ShowToast(string message, float duration = 2.0f)
        {
            if (_toastContainer == null || _toastText == null) return;
            _toastText.text = message;
            _toastContainer.SetActive(true);
            _toastTimer = duration;
        }

        private void RefreshBoostLabel()
        {
            if (_boost2xLabel == null || EconomyManager.Instance == null) return;
            _boost2xLabel.text = EconomyManager.Instance.Is2xBoostActive
                ? NumberFormatter.FormatDuration(EconomyManager.Instance.BoostRemainingSeconds)
                : "2x SPEED";
        }

        private void RefreshGiftLabel()
        {
            if (_dailyGiftLabel == null || GameManager.Instance == null || GameManager.Instance.Data == null) return;
            bool ready = IsFreeGiftReady();
            _dailyGiftLabel.text = ready ? "GIFT!" : "READY";
            if (_dailyGiftButton != null) _dailyGiftButton.interactable = true;
        }

        private bool IsFreeGiftReady()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null || d.lastFreeGiftUtcTicks <= 0) return true;
            double secs = (DateTime.UtcNow - new DateTime(d.lastFreeGiftUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            return secs >= 1800.0;
        }

        private void OnNextStageClicked()
        {
            if (EconomyManager.Instance == null) return;
            int currentStage = GameManager.Instance != null && GameManager.Instance.Data != null ? GameManager.Instance.Data.currentStage : 1;
            if (currentStage >= 10)
            {
                var spm = StateProgressionManager.Instance;
                if (spm != null && spm.CanCompleteCurrentState())
                {
                    spm.TryCompleteCurrentState();
                    RefreshAll();
                    return;
                }
                var nextState = spm != null ? spm.GetNextAvailableState() : null;
                if (nextState != null && StateTransitionDirector.Instance != null)
                {
                    StateTransitionDirector.Instance.BeginTransitionToState(nextState.stateId);
                    return;
                }
                OpenRebirthPopup();
                return;
            }

            if (EconomyManager.Instance.TryUnlockNextStage())
            {
                int stage = GameManager.Instance != null && GameManager.Instance.Data != null ? GameManager.Instance.Data.currentStage : 1;
                ShowToast(stage >= 10
                    ? "Stage 10 Reached! Tap COMPLETE STATE when ready!"
                    : $"Stage {stage} Unlocked!");
            }
            else
            {
                ShowToast("Need more Coins to unlock next Stage!");
            }
        }

        private void OpenRebirthPopup()
        {
            CloseActiveDrawer();
            if (_rebirthPopup == null) return;
            if (UIManager.Instance != null)
                UIManager.Instance.PushPopup(_rebirthPopup);
            else
                _rebirthPopup.Show();
        }

        private void OnBoost2xClicked()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.Activate2xBoost(300f);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("upgrade");
            RefreshBoostLabel();
            ShowToast("2x Production Speed Active (5m)!");
        }

        private void OnDailyGiftClicked()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            if (!IsFreeGiftReady())
            {
                double secsLeft = 1800.0 - (DateTime.UtcNow - new DateTime(gm.Data.lastFreeGiftUtcTicks, DateTimeKind.Utc)).TotalSeconds;
                ShowToast($"Next Free Gift in {NumberFormatter.FormatDuration((float)secsLeft)}");
                return;
            }

            double bonusCoins = Math.Max(150.0, (EconomyManager.Instance != null ? EconomyManager.Instance.TotalIncomePerSec : 4.0) * 60.0);
            gm.Data.lastFreeGiftUtcTicks = DateTime.UtcNow.Ticks;
            gm.AddCoins(bonusCoins);
            gm.AddGems(3);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCue("collect");
            RefreshGiftLabel();
            ShowToast($"Free Gift: +{NumberFormatter.FormatCurrency(bonusCoins)} & +3 Gems!");
        }

        private void OnAutoCollectClicked()
        {
            if (_factoryController != null)
                _factoryController.TriggerAutoCollectBurst();
            else
                ShowToast("Scrap collected!");
        }

        private void OpenSettingsPopup()
        {
            CloseActiveDrawer();
            if (_settingsPopup == null) return;
            if (UIManager.Instance != null)
                UIManager.Instance.PushPopup(_settingsPopup);
            else
                _settingsPopup.Show();
        }

        private void HandleTabClick(string tabName, string infoMsg)
        {
            CloseActiveDrawer();
            OnBottomTabSelected?.Invoke(tabName);
            ShowToast(infoMsg);
        }

        private void HandleOfflineReady(OfflineRewardInfo info)
        {
            CloseActiveDrawer();
            if (info.isValid && _offlinePopup != null)
                _offlinePopup.BindAndShow(info);
        }

        private static void SetBarFill(RectTransform rt, float ratio)
        {
            float maxX = Mathf.Lerp(0.04f, 0.985f, Mathf.Clamp01(ratio));
            rt.anchorMin = new Vector2(0.015f, 0.14f);
            rt.anchorMax = new Vector2(maxX, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void OnCoinsChanged(double _, double __) => RefreshAll();
        private void OnGemsChanged(int _, int __) => RefreshAll();
        private void OnGreenPointsChanged(int _) => RefreshAll();
        private void OnIncomeChanged(double _) => RefreshAll();
        private void OnStageChanged(int _) => RefreshAll();
        private void OnStateCompletedHandler(string _, string __) => RefreshAll();
        private void OnTrophyEarnedHandler(int _, string trophyTitle)
        {
            ShowToast($"TROPHY UNLOCKED: {trophyTitle}!", 3.2f);
            RefreshAll();
        }
        private void OnGreenIndiaCompletedHandler() => RefreshAll();
        private void OnNewGamePlusStartedHandler(int _)
        {
            CloseActiveDrawer();
            RefreshAll();
        }
        private void OnActiveStateChangedHandler(string _)
        {
            CloseActiveDrawer();
            RefreshAll();
        }
    }
}

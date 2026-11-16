using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapTycoon.Core;
using ScrapTycoon.Game;

namespace ScrapTycoon.UI
{
    public enum UiScreenState
    {
        Splash = 0,
        MainMenu = 1,
        Hud = 2,
        Machines = 3,
        Workers = 4,
        Orders = 5,
        Shop = 6,
        CityMap = 7,
        EcoRebirth = 8
    }

    [Serializable]
    public class UIAssetBundle
    {
        public TMP_FontAsset Font;
        public Material FontShadowMat;

        public Sprite PanelNavyRounded;
        public Sprite PanelCardDark;
        public Sprite PanelPillDark;
        public Sprite BtnGreenGlossy;
        public Sprite BtnBlueGlossy;
        public Sprite BtnOrangeGlossy;
        public Sprite BtnPurpleGlossy;
        public Sprite BtnRedGlossy;
        public Sprite BtnGrayGlossy;
        public Sprite BtnCircleGlossy;
        public Sprite BarTrack;
        public Sprite BarFill;
        public Sprite BadgeCircle;

        public Sprite IconCoin;
        public Sprite IconGem;
        public Sprite IconLeaf;
        public Sprite IconLightning;
        public Sprite IconGift;

        public Sprite IconMachineSorter;
        public Sprite IconMachineShredder;
        public Sprite IconMachineMelter;
        public Sprite IconMachinePacker;

        public Sprite IconBotCollector;
        public Sprite IconBotLoader;
        public Sprite IconBotRepair;
        public Sprite IconBotSeller;

        public Sprite IconProductPlastic;
        public Sprite IconProductPaper;
        public Sprite IconProductMetal;
        public Sprite IconProductGlass;
        public Sprite IconProductEWaste;

        public Sprite IconShopNoAds;
        public Sprite IconShopStarterPack;
        public Sprite IconShopGemsPack;
        public Sprite IconSkinGold;
        public Sprite IconSkinCyber;
        public Sprite IconSkinEco;
    }

    /// <summary>
    /// Full mobile UI controller for Kabaad Kingdom: Splash Screen, Main Menu (Daily Login, Settings, Credits),
    /// Main HUD, Machines, Workers & Bots, Buyer Contracts, Shop/IAP, City Map (Before/After), and Eco Rebirth.
    /// </summary>
    public class TycoonHUD : MonoBehaviour
    {
        [Header("Scene Gameplay Links")]
        public MachineController[] Machines;
        public CollectorBot[] Bots;

        [Header("Assets & Theme")]
        [SerializeField] private UIAssetBundle _assets;

        [Header("Root Panels & Backdrops")]
        [SerializeField] private GameObject _splashBackdrop;
        [SerializeField] private GameObject _subScreenBackdrop;
        [SerializeField] private GameObject _splashPanel;
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _topBar;
        [SerializeField] private GameObject _rightSideButtons;
        [SerializeField] private GameObject _bottomNavBar;
        [SerializeField] private GameObject _subScreenArea;

        [Header("Splash & Main Menu Controls")]
        [SerializeField] private UnityEngine.UI.Image _splashLoadingFill;
        [SerializeField] private TMP_Text _splashPercentText;
        [SerializeField] private TMP_Text _splashStatusText;
        [SerializeField] private UnityEngine.UI.Button _playButton;
        [SerializeField] private UnityEngine.UI.Button _dailyLoginMenuBtn;
        [SerializeField] private UnityEngine.UI.Button _settingsMenuBtn;
        [SerializeField] private UnityEngine.UI.Button _creditsMenuBtn;

        [Header("Top HUD & Side Controls")]
        [SerializeField] private RectTransform _topBarRt;
        [SerializeField] private GameObject _stageRow;
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private TMP_Text _gemsText;
        [SerializeField] private TMP_Text _greenText;
        [SerializeField] private UnityEngine.UI.Image _greenFill;
        [SerializeField] private TMP_Text _stageText;
        [SerializeField] private UnityEngine.UI.Image _stageFill;
        [SerializeField] private UnityEngine.UI.Button _nextStageBtn;
        [SerializeField] private TMP_Text _nextStageText;
        [SerializeField] private UnityEngine.UI.Button _menuMiniBtn;

        [SerializeField] private UnityEngine.UI.Button _boost2xBtn;
        [SerializeField] private TMP_Text _boost2xLabel;
        [SerializeField] private UnityEngine.UI.Button _giftSideBtn;
        [SerializeField] private UnityEngine.UI.Button _cityMapSideBtn;
        [SerializeField] private UnityEngine.UI.Button _rebirthSideBtn;

        [Header("Bottom Tabs")]
        [SerializeField] private UnityEngine.UI.Button _tabMachinesBtn;
        [SerializeField] private UnityEngine.UI.Button _tabWorkersBtn;
        [SerializeField] private UnityEngine.UI.Button _tabOrdersBtn;
        [SerializeField] private UnityEngine.UI.Button _tabShopBtn;

        [Header("Sub-Screen Shared & Pages")]
        [SerializeField] private GameObject _subHeader;
        [SerializeField] private UnityEngine.UI.Button _backBtn;
        [SerializeField] private TMP_Text _subTitleText;
        [SerializeField] private GameObject _machinesPage;
        [SerializeField] private Transform _machinesContent;
        [SerializeField] private GameObject _workersPage;
        [SerializeField] private Transform _workersContent;
        [SerializeField] private GameObject _ordersPage;
        [SerializeField] private Transform _ordersContent;
        [SerializeField] private GameObject _shopPage;
        [SerializeField] private Transform _shopContent;

        [Header("City Map Page")]
        [SerializeField] private GameObject _cityMapPage;
        [SerializeField] private UnityEngine.UI.Image _cityGreenFill;
        [SerializeField] private TMP_Text _cityScoreBadgeText;
        [SerializeField] private TMP_Text _cityMilestone1Text;
        [SerializeField] private TMP_Text _cityMilestone2Text;
        [SerializeField] private UnityEngine.UI.Button _cityEcoBoostBtn;

        [Header("Eco Rebirth Page")]
        [SerializeField] private GameObject _ecoRebirthPage;
        [SerializeField] private RectTransform _rebirthPortalRect;
        [SerializeField] private TMP_Text _rebirthPointsText;
        [SerializeField] private TMP_Text _rebirthBoostText;
        [SerializeField] private TMP_Text _rebirthHintText;
        [SerializeField] private UnityEngine.UI.Button _rebirthActionBtn;
        [SerializeField] private UnityEngine.UI.Button _rebirthBackBtn;

        [Header("Modals")]
        [SerializeField] private GameObject _modalBackdrop;
        [SerializeField] private GameObject _dailyLoginModal;
        [SerializeField] private Transform _dailyGridContent;
        [SerializeField] private UnityEngine.UI.Button _dailyClaimBtn;
        [SerializeField] private TMP_Text _dailyClaimText;
        [SerializeField] private UnityEngine.UI.Button _dailyCloseBtn;

        [SerializeField] private GameObject _settingsModal;
        [SerializeField] private UnityEngine.UI.Button _sfxToggleBtn;
        [SerializeField] private TMP_Text _sfxToggleText;
        [SerializeField] private UnityEngine.UI.Button _musicToggleBtn;
        [SerializeField] private TMP_Text _musicToggleText;
        [SerializeField] private UnityEngine.UI.Button _vibToggleBtn;
        [SerializeField] private TMP_Text _vibToggleText;
        [SerializeField] private UnityEngine.UI.Button _settingsMainMenuBtn;
        [SerializeField] private UnityEngine.UI.Button _settingsResetBtn;
        [SerializeField] private TMP_Text _settingsResetText;
        [SerializeField] private UnityEngine.UI.Button _settingsCloseBtn;

        [SerializeField] private GameObject _creditsModal;
        [SerializeField] private UnityEngine.UI.Button _creditsCloseBtn;

        public UiScreenState CurrentScreen { get; private set; } = UiScreenState.Splash;

        private readonly List<BuyerOrder> _orders = new List<BuyerOrder>();
        private float _splashTimer;
        private bool _splashAutoAdvance = true;
        private float _orderTimer;
        private bool _resetArmed;
        private float _portalPulseTime;

        [Serializable]
        private class BuyerOrder
        {
            public ScrapType Type;
            public int TargetCount;
            public int CurrentCount;
            public double CoinReward;
            public int GemReward;
            public float SecondsLeft;
        }

        private void Awake()
        {
            SeedOrders();
            BindButtons();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnCashEarned += HandleCashEarned;
            }
            ShowSplash(true);
            RefreshHUD();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnCashEarned -= HandleCashEarned;
            }
        }

        private void Update()
        {
            if (CurrentScreen == UiScreenState.Splash && _splashAutoAdvance)
            {
                _splashTimer += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(_splashTimer / 1.8f);
                SetSplashProgress(p);
                if (p >= 1f)
                {
                    _splashAutoAdvance = false;
                    ShowMainMenu();
                }
            }

            if (CurrentScreen == UiScreenState.EcoRebirth && _rebirthPortalRect != null)
            {
                _portalPulseTime += Time.unscaledDeltaTime * 2.4f;
                float s = 1f + Mathf.Sin(_portalPulseTime) * 0.04f;
                _rebirthPortalRect.localScale = new Vector3(s, s, 1f);
            }

            if (_orders.Count > 0)
            {
                _orderTimer += Time.deltaTime;
                if (_orderTimer >= 1f)
                {
                    _orderTimer -= 1f;
                    foreach (var o in _orders)
                    {
                        if (o.SecondsLeft > 0f) o.SecondsLeft = Mathf.Max(0f, o.SecondsLeft - 1f);
                    }
                    if (CurrentScreen == UiScreenState.Orders) RebuildOrders();
                }
            }
        }

        private void BindButtons()
        {
            if (_playButton != null) _playButton.onClick.AddListener(EnterGameplay);
            if (_dailyLoginMenuBtn != null) _dailyLoginMenuBtn.onClick.AddListener(() => OpenModal("DailyLogin"));
            if (_settingsMenuBtn != null) _settingsMenuBtn.onClick.AddListener(() => OpenModal("Settings"));
            if (_creditsMenuBtn != null) _creditsMenuBtn.onClick.AddListener(() => OpenModal("Credits"));

            if (_nextStageBtn != null) _nextStageBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.TryUnlockNextStage())
                {
                    UITheme.EmitSound("upgrade");
                    RefreshHUD();
                }
            });
            if (_menuMiniBtn != null) _menuMiniBtn.onClick.AddListener(() => OpenModal("Settings"));

            if (_boost2xBtn != null) _boost2xBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                {
                    UITheme.EmitSound("upgrade");
                    GameManager.Instance.ActivateSpeedBoost(120f);
                }
            });
            if (_giftSideBtn != null) _giftSideBtn.onClick.AddListener(() => OpenModal("DailyLogin"));
            if (_cityMapSideBtn != null) _cityMapSideBtn.onClick.AddListener(() => OpenScreen(UiScreenState.CityMap));
            if (_rebirthSideBtn != null) _rebirthSideBtn.onClick.AddListener(() => OpenScreen(UiScreenState.EcoRebirth));

            if (_tabMachinesBtn != null) _tabMachinesBtn.onClick.AddListener(() => ToggleScreen(UiScreenState.Machines));
            if (_tabWorkersBtn != null) _tabWorkersBtn.onClick.AddListener(() => ToggleScreen(UiScreenState.Workers));
            if (_tabOrdersBtn != null) _tabOrdersBtn.onClick.AddListener(() => ToggleScreen(UiScreenState.Orders));
            if (_tabShopBtn != null) _tabShopBtn.onClick.AddListener(() => ToggleScreen(UiScreenState.Shop));

            if (_backBtn != null) _backBtn.onClick.AddListener(CloseSubScreen);
            if (_rebirthBackBtn != null) _rebirthBackBtn.onClick.AddListener(CloseSubScreen);

            if (_cityEcoBoostBtn != null) _cityEcoBoostBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.GreenScore < 100f && GameManager.Instance.SpendGems(5))
                {
                    UITheme.EmitSound("upgrade");
                    GameManager.Instance.GreenScore = Mathf.Min(100f, GameManager.Instance.GreenScore + 10f);
                    RefreshCityMap();
                    RefreshHUD();
                }
            });

            if (_rebirthActionBtn != null) _rebirthActionBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.TryEcoRebirth())
                {
                    UITheme.EmitSound("rebirth");
                    RefreshEcoRebirth();
                    RefreshHUD();
                }
            });

            if (_dailyClaimBtn != null) _dailyClaimBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.TryClaimDailyLogin(out _, out _))
                {
                    UITheme.EmitSound("collect");
                    RebuildDailyLogin();
                    RefreshHUD();
                }
            });
            if (_dailyCloseBtn != null) _dailyCloseBtn.onClick.AddListener(() => OpenModal(""));

            if (_sfxToggleBtn != null) _sfxToggleBtn.onClick.AddListener(() => ToggleSetting("SFX"));
            if (_musicToggleBtn != null) _musicToggleBtn.onClick.AddListener(() => ToggleSetting("Music"));
            if (_vibToggleBtn != null) _vibToggleBtn.onClick.AddListener(() => ToggleSetting("Vibration"));
            if (_settingsMainMenuBtn != null) _settingsMainMenuBtn.onClick.AddListener(() =>
            {
                OpenModal("");
                ShowMainMenu();
            });
            if (_settingsResetBtn != null) _settingsResetBtn.onClick.AddListener(() =>
            {
                if (!_resetArmed)
                {
                    _resetArmed = true;
                    if (_settingsResetText != null) _settingsResetText.text = "TAP AGAIN TO RESET!";
                    return;
                }
                _resetArmed = false;
                if (GameManager.Instance != null) GameManager.Instance.ResetProgress();
                OpenModal("");
                ShowMainMenu();
            });
            if (_settingsCloseBtn != null) _settingsCloseBtn.onClick.AddListener(() => OpenModal(""));
            if (_creditsCloseBtn != null) _creditsCloseBtn.onClick.AddListener(() => OpenModal(""));
        }

        private void SeedOrders()
        {
            _orders.Clear();
            _orders.Add(new BuyerOrder { Type = ScrapType.Plastic, TargetCount = 25, CurrentCount = 12, CoinReward = 1500, GemReward = 2, SecondsLeft = 1800 });
            _orders.Add(new BuyerOrder { Type = ScrapType.Metal, TargetCount = 20, CurrentCount = 8, CoinReward = 3500, GemReward = 3, SecondsLeft = 2400 });
            _orders.Add(new BuyerOrder { Type = ScrapType.Paper, TargetCount = 30, CurrentCount = 18, CoinReward = 950, GemReward = 2, SecondsLeft = 1500 });
            _orders.Add(new BuyerOrder { Type = ScrapType.Glass, TargetCount = 22, CurrentCount = 5, CoinReward = 2200, GemReward = 3, SecondsLeft = 2700 });
            _orders.Add(new BuyerOrder { Type = ScrapType.EWaste, TargetCount = 15, CurrentCount = 2, CoinReward = 12000, GemReward = 6, SecondsLeft = 3600 });
        }

        private void HandleStateChanged()
        {
            RefreshHUD();
        }

        private void HandleCashEarned(double amount, Vector3 worldPos)
        {
            foreach (var o in _orders)
            {
                if (o.CurrentCount < o.TargetCount)
                {
                    o.CurrentCount++;
                    break;
                }
            }
            if (CurrentScreen == UiScreenState.Orders) RebuildOrders();
        }

        // --- Public Screen Flow Methods ---
        public void ShowSplash(bool autoAdvance = true)
        {
            _splashAutoAdvance = autoAdvance;
            _splashTimer = 0f;
            SetSplashProgress(0.75f);
            OpenScreen(UiScreenState.Splash);
        }

        public void SetSplashProgress(float p01)
        {
            p01 = Mathf.Clamp01(p01);
            SetBarFill(_splashLoadingFill, p01);
            if (_splashPercentText != null) _splashPercentText.text = $"{Mathf.RoundToInt(p01 * 100f)}%";
            if (_splashStatusText != null) _splashStatusText.text = p01 >= 0.99f ? "READY!" : "LOADING...";
        }

        public void SkipSplash()
        {
            _splashAutoAdvance = false;
            ShowMainMenu();
        }

        public void ShowMainMenu()
        {
            OpenModal("");
            OpenScreen(UiScreenState.MainMenu);
        }

        public void EnterGameplay()
        {
            UITheme.EmitSound("click");
            OpenModal("");
            OpenScreen(UiScreenState.Hud);
        }

        public void CloseSubScreen()
        {
            UITheme.EmitSound("click");
            OpenScreen(UiScreenState.Hud);
        }

        public void ToggleScreen(UiScreenState target)
        {
            UITheme.EmitSound("tab");
            OpenScreen(CurrentScreen == target ? UiScreenState.Hud : target);
        }

        public void OpenScreen(UiScreenState state)
        {
            CurrentScreen = state;
            bool isSplash = state == UiScreenState.Splash;
            bool isMenu = state == UiScreenState.MainMenu;
            bool isHud = state == UiScreenState.Hud;
            bool isSub = !isSplash && !isMenu && !isHud;
            bool isRebirth = state == UiScreenState.EcoRebirth;

            if (_splashBackdrop != null) _splashBackdrop.SetActive(isSplash || isMenu);
            if (_subScreenBackdrop != null) _subScreenBackdrop.SetActive(isSub);

            if (_splashPanel != null) _splashPanel.SetActive(isSplash);
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(isMenu);
            if (_topBar != null) _topBar.SetActive(!isSplash && !isMenu);
            if (_stageRow != null) _stageRow.SetActive(isHud);
            if (_topBarRt != null) _topBarRt.sizeDelta = new Vector2(0f, isHud ? 215f : 115f);
            if (_subScreenArea != null)
            {
                _subScreenArea.SetActive(isSub);
                if (_subScreenArea.transform is RectTransform subRt)
                {
                    subRt.offsetMin = new Vector2(20f, isRebirth ? 32f : 196f);
                    subRt.offsetMax = new Vector2(-20f, -125f);
                }
            }
            if (_rightSideButtons != null) _rightSideButtons.SetActive(isHud);
            if (_bottomNavBar != null) _bottomNavBar.SetActive((isHud || isSub) && !isRebirth);

            if (_subHeader != null) _subHeader.SetActive(isSub && !isRebirth);
            if (_machinesPage != null) _machinesPage.SetActive(state == UiScreenState.Machines);
            if (_workersPage != null) _workersPage.SetActive(state == UiScreenState.Workers);
            if (_ordersPage != null) _ordersPage.SetActive(state == UiScreenState.Orders);
            if (_shopPage != null) _shopPage.SetActive(state == UiScreenState.Shop);
            if (_cityMapPage != null) _cityMapPage.SetActive(state == UiScreenState.CityMap);
            if (_ecoRebirthPage != null) _ecoRebirthPage.SetActive(state == UiScreenState.EcoRebirth);

            if (_subTitleText != null)
            {
                _subTitleText.text = state switch
                {
                    UiScreenState.Machines => "MACHINES",
                    UiScreenState.Workers => "WORKERS & BOTS",
                    UiScreenState.Orders => "BUYER CONTRACTS",
                    UiScreenState.Shop => "SHOP",
                    UiScreenState.CityMap => "CITY MAP",
                    UiScreenState.EcoRebirth => "ECO REBIRTH",
                    _ => ""
                };
            }

            switch (state)
            {
                case UiScreenState.Machines: RebuildMachines(); break;
                case UiScreenState.Workers: RebuildWorkers(); break;
                case UiScreenState.Orders: RebuildOrders(); break;
                case UiScreenState.Shop: RebuildShop(); break;
                case UiScreenState.CityMap: RefreshCityMap(); break;
                case UiScreenState.EcoRebirth: RefreshEcoRebirth(); break;
            }
            RefreshHUD();
        }

        public void OpenModal(string modalName)
        {
            _resetArmed = false;
            if (_settingsResetText != null) _settingsResetText.text = "RESET PROGRESS";
            bool any = !string.IsNullOrEmpty(modalName);
            if (_modalBackdrop != null) _modalBackdrop.SetActive(any);
            if (_dailyLoginModal != null) _dailyLoginModal.SetActive(modalName == "DailyLogin");
            if (_settingsModal != null) _settingsModal.SetActive(modalName == "Settings");
            if (_creditsModal != null) _creditsModal.SetActive(modalName == "Credits");

            if (modalName == "DailyLogin") RebuildDailyLogin();
            if (modalName == "Settings") RefreshSettingsModal();
        }

        private void ToggleSetting(string key)
        {
            UITheme.EmitSound("click");
            if (GameManager.Instance != null) GameManager.Instance.ToggleSetting(key);
            RefreshSettingsModal();
        }

        private void RefreshSettingsModal()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (_sfxToggleText != null) _sfxToggleText.text = $"SOUND FX: {(gm.SfxEnabled ? "ON" : "OFF")}";
            if (_musicToggleText != null) _musicToggleText.text = $"MUSIC: {(gm.MusicEnabled ? "ON" : "OFF")}";
            if (_vibToggleText != null) _vibToggleText.text = $"VIBRATION: {(gm.VibrationEnabled ? "ON" : "OFF")}";
        }

        public void RefreshHUD()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (_coinsText != null) _coinsText.text = GameManager.FormatNumber(gm.Coins);
            if (_gemsText != null) _gemsText.text = gm.Gems.ToString();
            if (_greenText != null) _greenText.text = $"GREEN {Mathf.RoundToInt(gm.GreenScore)}%";
            SetBarFill(_greenFill, gm.GreenScore / 100f);

            if (_stageText != null) _stageText.text = gm.GetCurrentStageName().ToUpperInvariant();
            SetBarFill(_stageFill, gm.GetStageProgress01());

            double nextCost = gm.GetNextStageCost();
            if (_nextStageText != null)
                _nextStageText.text = nextCost > 0 ? $"NEXT\n${GameManager.FormatNumber(nextCost)}" : "MAX\nSTAGE";
            if (_nextStageBtn != null)
            {
                bool canUpgrade = nextCost > 0 && gm.Coins >= nextCost;
                _nextStageBtn.interactable = canUpgrade;
                var img = _nextStageBtn.GetComponent<UnityEngine.UI.Image>();
                if (img != null && _assets != null)
                    img.sprite = canUpgrade ? _assets.BtnGreenGlossy : _assets.BtnGrayGlossy;
            }

            if (_boost2xLabel != null)
            {
                _boost2xLabel.text = gm.SpeedBoostTimer > 0f
                    ? $"{Mathf.CeilToInt(gm.SpeedBoostTimer)}s"
                    : "2X SPEED";
            }
        }

        // --- Dynamic Sub-Screen Rebuilders ---
        private void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);
        }

        private void RebuildMachines()
        {
            ClearContainer(_machinesContent);
            if (_machinesContent == null || Machines == null) return;

            for (int i = 0; i < Machines.Length; i++)
            {
                var m = Machines[i];
                if (m == null) continue;

                Sprite icon = i switch
                {
                    0 => _assets.IconMachineSorter,
                    1 => _assets.IconMachineShredder,
                    2 => _assets.IconMachineMelter,
                    _ => _assets.IconMachinePacker
                };

                double cost = m.GetUpgradeCost();
                bool canAfford = GameManager.Instance != null && GameManager.Instance.Coins >= cost;
                bool maxed = m.Level >= m.MaxLevel;
                string status = m.IsBroken ? "BROKEN!" : (m.HasBottleneck ? "BOTTLENECK" : m.RoleDescription);
                Color barColor = m.IsBroken ? UITheme.RedPrimary : UITheme.GreenPrimary;

                string btnTitle = m.IsBroken ? "REPAIR\nFREE" : (maxed ? "MAXED" : $"UPGRADE\n${GameManager.FormatNumber(cost)}");
                Sprite btnSprite = m.IsBroken
                    ? _assets.BtnRedGlossy
                    : (maxed || !canAfford ? _assets.BtnGrayGlossy : _assets.BtnGreenGlossy);

                CreateUpgradeCard(
                    _machinesContent,
                    icon,
                    m.MachineName,
                    $"{m.Level}/{m.MaxLevel}",
                    (float)m.Level / Mathf.Max(1, m.MaxLevel),
                    barColor,
                    $"{status}  |  x{m.SpeedMultiplier:0.00}",
                    btnTitle,
                    btnSprite,
                    m.IsBroken || (!maxed && canAfford),
                    () =>
                    {
                        if (m.IsBroken) { m.Repair(); UITheme.EmitSound("upgrade"); }
                        else if (m.TryUpgrade()) { UITheme.EmitSound("upgrade"); }
                        RefreshHUD();
                        RebuildMachines();
                    },
                    260f);
            }
            RebuildLayout(_machinesContent);
        }

        private void RebuildWorkers()
        {
            ClearContainer(_workersContent);
            if (_workersContent == null || Bots == null) return;

            foreach (var b in Bots)
            {
                if (b == null) continue;

                Sprite icon = b.RoleType switch
                {
                    BotRoleType.Loader => _assets.IconBotLoader,
                    BotRoleType.Repair => _assets.IconBotRepair,
                    BotRoleType.Seller => _assets.IconBotSeller,
                    _ => _assets.IconBotCollector
                };

                double cost = b.GetActionCost();
                bool canAfford = GameManager.Instance != null && GameManager.Instance.Coins >= cost;
                bool maxed = b.IsUnlocked && b.Level >= b.MaxLevel;
                int shownLv = b.IsUnlocked ? b.Level : 0;

                string btnLabel = !b.IsUnlocked
                    ? $"HIRE\n${GameManager.FormatNumber(cost)}"
                    : (maxed ? "MAXED" : $"UPGRADE\n${GameManager.FormatNumber(cost)}");
                Sprite btnSprite = (!maxed && canAfford)
                    ? (b.IsUnlocked ? _assets.BtnGreenGlossy : _assets.BtnBlueGlossy)
                    : _assets.BtnGrayGlossy;

                CreateUpgradeCard(
                    _workersContent,
                    icon,
                    b.BotName,
                    $"{shownLv}/{b.MaxLevel}",
                    (float)shownLv / Mathf.Max(1, b.MaxLevel),
                    UITheme.BluePrimary,
                    b.Role,
                    btnLabel,
                    btnSprite,
                    !maxed && canAfford,
                    () =>
                    {
                        if (b.TryUnlockOrUpgrade())
                        {
                            UITheme.EmitSound("upgrade");
                            RefreshHUD();
                            RebuildWorkers();
                        }
                    },
                    260f);
            }
            RebuildLayout(_workersContent);
        }

        private void RebuildOrders()
        {
            ClearContainer(_ordersContent);
            if (_ordersContent == null) return;

            foreach (var o in _orders)
            {
                Sprite icon = o.Type switch
                {
                    ScrapType.Paper => _assets.IconProductPaper,
                    ScrapType.Metal => _assets.IconProductMetal,
                    ScrapType.Glass => _assets.IconProductGlass,
                    ScrapType.EWaste => _assets.IconProductEWaste,
                    _ => _assets.IconProductPlastic
                };

                bool ready = o.CurrentCount >= o.TargetCount;
                int mins = Mathf.FloorToInt(o.SecondsLeft / 60f);
                int secs = Mathf.FloorToInt(o.SecondsLeft % 60f);
                string sub = $"Reward: ${GameManager.FormatNumber(o.CoinReward)}  +  {o.GemReward} Gems   ({mins:00}:{secs:00})";

                CreateUpgradeCard(
                    _ordersContent,
                    icon,
                    ScrapCatalog.GetProductName(o.Type),
                    $"{Mathf.Min(o.CurrentCount, o.TargetCount)}/{o.TargetCount}",
                    Mathf.Clamp01((float)o.CurrentCount / Mathf.Max(1, o.TargetCount)),
                    ready ? UITheme.GreenPrimary : UITheme.OrangePrimary,
                    sub,
                    ready ? "COLLECT" : "ACTIVE",
                    ready ? _assets.BtnGreenGlossy : _assets.BtnGrayGlossy,
                    ready,
                    () =>
                    {
                        if (!ready || GameManager.Instance == null) return;
                        UITheme.EmitSound("collect");
                        GameManager.Instance.AddCoins(o.CoinReward, Vector3.zero, true);
                        GameManager.Instance.AddGems(o.GemReward);
                        o.CurrentCount = 0;
                        o.TargetCount = Mathf.RoundToInt(o.TargetCount * 1.35f);
                        o.CoinReward = Math.Round(o.CoinReward * 1.45);
                        o.SecondsLeft = 2400f;
                        RefreshHUD();
                        RebuildOrders();
                    },
                    215f);
            }
            RebuildLayout(_ordersContent);
        }

        private void RebuildShop()
        {
            ClearContainer(_shopContent);
            if (_shopContent == null) return;
            var gm = GameManager.Instance;

            // 1. Remove Ads Banner Card
            bool adsOwned = gm != null && gm.AdsRemoved;
            CreateUpgradeCard(
                _shopContent,
                _assets.IconShopNoAds,
                "Remove Ads",
                adsOwned ? "OWNED" : "2X OFFLINE",
                adsOwned ? 1f : 0f,
                UITheme.PurplePrimary,
                "Removes ads & doubles offline cap to 4h",
                adsOwned ? "OWNED" : "30 GEMS",
                adsOwned ? _assets.BtnGrayGlossy : ((gm != null && gm.Gems >= 30) ? _assets.BtnGreenGlossy : _assets.BtnOrangeGlossy),
                !adsOwned && gm != null && gm.Gems >= 30,
                () =>
                {
                    if (gm != null && !gm.AdsRemoved && gm.SpendGems(30))
                    {
                        gm.AdsRemoved = true;
                        gm.SaveGame();
                        UITheme.EmitSound("collect");
                        RebuildShop();
                        RefreshHUD();
                    }
                },
                220f);

            // 2. Starter Pack + Currency Gems (2-column row)
            RectTransform packRow = CreateRowContainer(_shopContent, 330f, 16f);
            bool starterUsed = gm != null && gm.StarterPackClaimed;
            CreatePackTile(
                packRow,
                _assets.IconShopStarterPack,
                "Starter Pack",
                "+$5K & +20 Gems",
                starterUsed ? "CLAIMED" : "FREE GIFT",
                starterUsed ? _assets.BtnGrayGlossy : _assets.BtnBlueGlossy,
                !starterUsed,
                () =>
                {
                    if (gm != null && !gm.StarterPackClaimed)
                    {
                        gm.StarterPackClaimed = true;
                        gm.AddCoins(5000, Vector3.zero, false);
                        gm.AddGems(20);
                        gm.SaveGame();
                        UITheme.EmitSound("collect");
                        RebuildShop();
                        RefreshHUD();
                    }
                });

            CreatePackTile(
                packRow,
                _assets.IconShopGemsPack,
                "Currency Gems",
                "Exchange $2K -> +10 Gems",
                "+10 GEMS",
                (gm != null && gm.Coins >= 2000) ? _assets.BtnBlueGlossy : _assets.BtnGrayGlossy,
                gm != null && gm.Coins >= 2000,
                () =>
                {
                    if (gm != null && gm.SpendCoins(2000))
                    {
                        gm.AddGems(10);
                        gm.SaveGame();
                        UITheme.EmitSound("collect");
                        RebuildShop();
                        RefreshHUD();
                    }
                });

            // 3. Custom Bot Skin Section
            CreateSectionTitle(_shopContent, "CUSTOM BOT SKIN");
            RectTransform skinRow = CreateRowContainer(_shopContent, 315f, 14f);
            CreateSkinTile(skinRow, _assets.IconSkinGold, "Gold Bot", "Gold", 15);
            CreateSkinTile(skinRow, _assets.IconSkinCyber, "Cyber Bot", "Cyber", 25);
            CreateSkinTile(skinRow, _assets.IconSkinEco, "Eco Bot", "Eco", 20);

            // 4. Turbo Speed Pack
            CreateUpgradeCard(
                _shopContent,
                _assets.IconLightning,
                "Eco Turbo Boost",
                "2X SPEED",
                gm != null && gm.SpeedBoostTimer > 0 ? 1f : 0f,
                UITheme.PurplePrimary,
                "Activates 5 minutes of 2x factory & bot speed",
                "5 GEMS",
                (gm != null && gm.Gems >= 5) ? _assets.BtnPurpleGlossy : _assets.BtnGrayGlossy,
                gm != null && gm.Gems >= 5,
                () =>
                {
                    if (gm != null && gm.SpendGems(5))
                    {
                        gm.ActivateSpeedBoost(300f);
                        UITheme.EmitSound("upgrade");
                        RebuildShop();
                        RefreshHUD();
                    }
                },
                220f);

            RebuildLayout(_shopContent);
        }

        private void CreateSkinTile(Transform parent, Sprite icon, string title, string skinId, int gemCost)
        {
            var gm = GameManager.Instance;
            bool unlocked = gm != null && gm.IsSkinUnlocked(skinId);
            bool equipped = gm != null && gm.EquippedBotSkin == skinId;
            string btnLabel = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{gemCost} GEMS");
            Sprite btnSprite = equipped
                ? _assets.BtnGrayGlossy
                : (unlocked ? _assets.BtnBlueGlossy : ((gm != null && gm.Gems >= gemCost) ? _assets.BtnGreenGlossy : _assets.BtnGrayGlossy));
            bool interactable = !equipped && (unlocked || (gm != null && gm.Gems >= gemCost));

            CreatePackTile(parent, icon, title, unlocked ? "Unlocked" : "Bot Theme", btnLabel, btnSprite, interactable, () =>
            {
                if (gm != null && gm.TryUnlockOrEquipSkin(skinId, gemCost))
                {
                    UITheme.EmitSound("upgrade");
                    RebuildShop();
                    RefreshHUD();
                }
            });
        }

        private void RefreshCityMap()
        {
            float gs = GameManager.Instance != null ? GameManager.Instance.GreenScore : 5f;
            SetBarFill(_cityGreenFill, gs / 100f);
            if (_cityScoreBadgeText != null) _cityScoreBadgeText.text = Mathf.RoundToInt(gs).ToString();

            if (_cityMilestone1Text != null)
            {
                bool m1 = gs >= 25f;
                _cityMilestone1Text.text = m1 ? "25% CLEAN AIR UNLOCKED (+3%)" : "25%: Clean Air (+3% Income)";
                _cityMilestone1Text.color = m1 ? UITheme.GreenText : UITheme.GoldText;
            }
            if (_cityMilestone2Text != null)
            {
                bool m2 = gs >= 100f;
                _cityMilestone2Text.text = m2 ? "100% ECO PARKS ACTIVE (+10%)" : "100%: Eco Parks (+10% Income)";
                _cityMilestone2Text.color = m2 ? UITheme.GreenText : UITheme.GoldText;
            }
            if (_cityEcoBoostBtn != null && GameManager.Instance != null)
            {
                _cityEcoBoostBtn.interactable = gs < 100f && GameManager.Instance.Gems >= 5;
            }
        }

        private void RefreshEcoRebirth()
        {
            var gm = GameManager.Instance;
            int pending = gm != null ? gm.CalculatePendingGreenPoints() : 0;
            int current = gm != null ? gm.GreenPoints : 0;

            if (_rebirthPointsText != null) _rebirthPointsText.text = $"GREEN POINTS: +{pending}";
            if (_rebirthBoostText != null)
            {
                int curPct = current * 3;
                int nextPct = (current + pending) * 3;
                _rebirthBoostText.text = $"PERMANENT INCOME BOOST\n+{curPct}%  ->  +{nextPct}%";
            }
            if (_rebirthHintText != null)
            {
                _rebirthHintText.text = pending > 0
                    ? "Ready to regenerate your factory!"
                    : "Unlocks at Stage 4+ with $1M+ Lifetime Coins";
            }
            if (_rebirthActionBtn != null)
            {
                _rebirthActionBtn.interactable = pending > 0;
                var img = _rebirthActionBtn.GetComponent<UnityEngine.UI.Image>();
                if (img != null && _assets != null)
                    img.sprite = pending > 0 ? _assets.BtnGreenGlossy : _assets.BtnGrayGlossy;
            }
        }

        private void RebuildDailyLogin()
        {
            ClearContainer(_dailyGridContent);
            if (_dailyGridContent == null || GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            int streak = gm.DailyLoginStreak;
            bool canClaim = gm.CanClaimDailyLogin();

            for (int rowIdx = 0; rowIdx < 2; rowIdx++)
            {
                var row = CreateRowContainer(_dailyGridContent, 240f, 16f);
                for (int col = 0; col < 3; col++)
                {
                    int day = rowIdx * 3 + col + 1;
                    bool claimed = day <= streak;
                    bool isToday = canClaim && day == (streak % 7) + 1;

                    var cell = CreatePanel($"Day_{day}", row,
                        claimed ? _assets.BtnGreenGlossy : (isToday ? _assets.BtnOrangeGlossy : _assets.PanelCardDark),
                        Color.white, false);
                    var iconGo = CreateImage("Icon", cell, _assets.IconCoin,
                        new Vector2(0.24f, 0.34f), new Vector2(0.76f, 0.76f));
                    iconGo.preserveAspect = true;

                    CreateTMP("DayLbl", cell, $"DAY {day}", 24, FontStyles.Bold, UITheme.WhiteText,
                        new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.96f), TextAlignmentOptions.Center);

                    CreateTMP("RewardLbl", cell, claimed ? "CLAIMED" : $"+{day * 500}$", 22, FontStyles.Bold,
                        claimed ? UITheme.WhiteText : UITheme.GoldText,
                        new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.34f), TextAlignmentOptions.Center);
                }
            }

            // Wide Day 7 Grand Jackpot card
            bool d7Claimed = 7 <= streak;
            bool d7Today = canClaim && 7 == (streak % 7) + 1;
            var d7 = CreatePanel("Day_7", _dailyGridContent,
                d7Claimed ? _assets.BtnGreenGlossy : (d7Today ? _assets.BtnOrangeGlossy : _assets.PanelCardDark),
                Color.white, false);
            d7.sizeDelta = new Vector2(0f, 195f);
            var d7Le = d7.gameObject.AddComponent<LayoutElement>();
            d7Le.preferredHeight = 195f;
            d7Le.minHeight = 195f;
            CreateImage("Icon", d7, _assets.IconGem, new Vector2(0.06f, 0.16f), new Vector2(0.24f, 0.84f)).preserveAspect = true;
            CreateTMP("DayLbl", d7, "DAY 7 GRAND JACKPOT", 28, FontStyles.Bold, UITheme.WhiteText,
                new Vector2(0.26f, 0.52f), new Vector2(0.95f, 0.90f), TextAlignmentOptions.MidlineLeft);
            CreateTMP("RewardLbl", d7, d7Claimed ? "CLAIMED" : "+$3,500 COINS  +  15 GEMS", 24, FontStyles.Bold,
                d7Claimed ? UITheme.WhiteText : UITheme.CyanText,
                new Vector2(0.26f, 0.12f), new Vector2(0.95f, 0.52f), TextAlignmentOptions.MidlineLeft);

            if (_dailyClaimBtn != null) _dailyClaimBtn.interactable = canClaim;
            if (_dailyClaimText != null) _dailyClaimText.text = canClaim ? "CLAIM REWARD" : "CLAIMED TODAY";
            RebuildLayout(_dailyGridContent);
        }

        // --- Dynamic Card Helpers ---
        private static void SetBarFill(UnityEngine.UI.Image fillImg, float fill01)
        {
            if (fillImg == null) return;
            fill01 = Mathf.Clamp01(fill01);
            fillImg.enabled = fill01 > 0.005f;
            if (!fillImg.enabled) return;
            var rt = fillImg.rectTransform;
            float maxX = Mathf.Lerp(0.06f, 0.985f, fill01);
            rt.anchorMin = new Vector2(0.015f, 0.14f);
            rt.anchorMax = new Vector2(maxX, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void CreateUpgradeCard(Transform parent, Sprite icon, string title, string barLabel, float fill01,
            Color barColor, string subtitle, string btnText, Sprite btnSprite, bool interactable, Action onClick, float cardHeight = 250f)
        {
            var card = CreatePanel("Card_" + title, parent, _assets.PanelCardDark, Color.white, false);
            card.sizeDelta = new Vector2(0f, cardHeight);
            var le = card.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = cardHeight;
            le.minHeight = cardHeight;

            // Left Icon Box
            var iconBg = CreatePanel("IconBg", card, _assets.PanelPillDark, Color.white, false);
            iconBg.anchorMin = new Vector2(0.025f, 0.14f);
            iconBg.anchorMax = new Vector2(0.205f, 0.86f);
            iconBg.offsetMin = Vector2.zero;
            iconBg.offsetMax = Vector2.zero;
            var iconImg = CreateImage("Icon", iconBg, icon, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
            iconImg.preserveAspect = true;

            // Middle Info
            CreateTMP("Title", card, title, 34, FontStyles.Bold, UITheme.WhiteText,
                new Vector2(0.225f, 0.63f), new Vector2(0.68f, 0.92f), TextAlignmentOptions.MidlineLeft);

            // Progress Bar (Sliced + RectMask2D so pill caps never pinch!)
            var track = CreatePanel("BarTrack", card, _assets.BarTrack, Color.white, false);
            track.anchorMin = new Vector2(0.225f, 0.35f);
            track.anchorMax = new Vector2(0.665f, 0.60f);
            track.offsetMin = Vector2.zero;
            track.offsetMax = Vector2.zero;
            track.gameObject.AddComponent<RectMask2D>();

            var fillImg = CreateImage("Fill", track, _assets.BarFill, new Vector2(0.015f, 0.14f), new Vector2(0.985f, 0.86f));
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;
            fillImg.color = barColor;
            SetBarFill(fillImg, fill01);

            CreateTMP("BarTxt", track, barLabel, 22, FontStyles.Bold, UITheme.WhiteText,
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);

            CreateTMP("Subtitle", card, subtitle, 21, FontStyles.Normal, UITheme.MutedText,
                new Vector2(0.225f, 0.08f), new Vector2(0.68f, 0.33f), TextAlignmentOptions.MidlineLeft);

            // Right Action Button
            var btnRt = CreatePanel("ActionBtn", card, btnSprite, Color.white, true);
            btnRt.anchorMin = new Vector2(0.695f, 0.17f);
            btnRt.anchorMax = new Vector2(0.975f, 0.83f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
            var btn = btnRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.interactable = interactable;
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateTMP("BtnTxt", btnRt, btnText, 25, FontStyles.Bold, UITheme.WhiteText,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), TextAlignmentOptions.Center);
        }

        private RectTransform CreateRowContainer(Transform parent, float height, float spacing)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, height);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return rt;
        }

        private void CreatePackTile(Transform parent, Sprite icon, string title, string sub, string btnText,
            Sprite btnSprite, bool interactable, Action onClick)
        {
            var card = CreatePanel("Tile_" + title, parent, _assets.PanelCardDark, Color.white, false);
            CreateTMP("Title", card, title, 26, FontStyles.Bold, UITheme.WhiteText,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.96f), TextAlignmentOptions.Center);

            var iconImg = CreateImage("Icon", card, icon, new Vector2(0.20f, 0.38f), new Vector2(0.80f, 0.78f));
            iconImg.preserveAspect = true;

            CreateTMP("Sub", card, sub, 20, FontStyles.Normal, UITheme.CyanText,
                new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.38f), TextAlignmentOptions.Center);

            var btnRt = CreatePanel("BuyBtn", card, btnSprite, Color.white, true);
            btnRt.anchorMin = new Vector2(0.08f, 0.05f);
            btnRt.anchorMax = new Vector2(0.92f, 0.27f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
            var btn = btnRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.interactable = interactable;
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateTMP("BtnTxt", btnRt, btnText, 23, FontStyles.Bold, UITheme.WhiteText,
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), TextAlignmentOptions.Center);
        }

        private void CreateSectionTitle(Transform parent, string title)
        {
            var go = new GameObject("Header_" + title, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 46f;
            le.minHeight = 46f;
            CreateTMP("Label", go.transform, title, 28, FontStyles.Bold, UITheme.GoldText,
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
        }

        private RectTransform CreatePanel(string name, Transform parent, Sprite sprite, Color color, bool raycastTarget = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero
                ? UnityEngine.UI.Image.Type.Sliced
                : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycastTarget;
            return go.GetComponent<RectTransform>();
        }

        private UnityEngine.UI.Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style,
            Color color, Vector2 aMin, Vector2 aMax, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_assets != null && _assets.Font != null) tmp.font = _assets.Font;
            if (_assets != null && _assets.FontShadowMat != null) tmp.fontSharedMaterial = _assets.FontShadowMat;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(13f, size * 0.62f);
            tmp.fontSizeMax = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void RebuildLayout(Transform t)
        {
            if (t is RectTransform rt) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
    }
}

using System;
using System.Collections.Generic;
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
    /// Screen 4 "Machines Upgrade" panel displaying Sorter, Shredder, Washer, Melter, Packer
    /// cards with live x1/x10/x100/Max bulk buy toggles and 25-level 2x milestone bars.
    /// Keeps TopHudBar and BottomNavDock visible while factory idle simulation continues live.
    /// </summary>
    public class MachinesPanel : ScreenBase
    {
        [Header("Header & Bulk Buy Toggles")]
        [SerializeField] private UnityEngine.UI.Button _backButton;
        [SerializeField] private TMP_Text _summaryRateText;
        [SerializeField] private UnityEngine.UI.Button _buy1Button;
        [SerializeField] private UnityEngine.UI.Button _buy10Button;
        [SerializeField] private UnityEngine.UI.Button _buy100Button;
        [SerializeField] private UnityEngine.UI.Button _buyMaxButton;
        [SerializeField] private UnityEngine.UI.Image _buy1Bg;
        [SerializeField] private UnityEngine.UI.Image _buy10Bg;
        [SerializeField] private UnityEngine.UI.Image _buy100Bg;
        [SerializeField] private UnityEngine.UI.Image _buyMaxBg;

        [Header("Sprites & Prebuilt Machine Cards")]
        [SerializeField] private Sprite _toggleActiveSprite;
        [SerializeField] private Sprite _toggleInactiveSprite;
        [SerializeField] private Sprite _upgradeGreenSprite;
        [SerializeField] private Sprite _unlockGoldSprite;
        [SerializeField] private Sprite _upgradeDisabledSprite;
        [SerializeField] private Sprite[] _machineIcons;
        [SerializeField] private List<MachineCardView> _cards = new List<MachineCardView>();

        private int _buyMode = 1; // 1, 10, 100, or -1 (Max)
        private bool _bound;

        public int CurrentBuyMode => _buyMode;
        public event Action OnCloseRequested;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null) _backButton.onClick.AddListener(RequestClose);
            if (_buy1Button != null) _buy1Button.onClick.AddListener(() => SetBuyMode(1));
            if (_buy10Button != null) _buy10Button.onClick.AddListener(() => SetBuyMode(10));
            if (_buy100Button != null) _buy100Button.onClick.AddListener(() => SetBuyMode(100));
            if (_buyMaxButton != null) _buyMaxButton.onClick.AddListener(() => SetBuyMode(-1));
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnCoinsChanged;
            EventBus.OnMachineUpgraded += OnMachineUpgraded;
            EventBus.OnStageUnlocked += OnStageUnlocked;
            EventBus.OnStateChanged += OnStateChanged;
            EventBus.OnNewGamePlusStarted += OnNgChanged;
            FactoryStarterController.OnStarterProgressionChanged += RefreshAllCards;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnCoinsChanged;
            EventBus.OnMachineUpgraded -= OnMachineUpgraded;
            EventBus.OnStageUnlocked -= OnStageUnlocked;
            EventBus.OnStateChanged -= OnStateChanged;
            EventBus.OnNewGamePlusStarted -= OnNgChanged;
            FactoryStarterController.OnStarterProgressionChanged -= RefreshAllCards;
        }

        protected override void OnShown()
        {
            EnsureBound();
            RefreshAllCards();
        }

        public override bool OnBackPressed()
        {
            RequestClose();
            return true;
        }

        public void SetBuyMode(int mode)
        {
            _buyMode = mode;
            RefreshToggleVisuals();
            RefreshAllCards();
        }

        public void RefreshAllCards()
        {
            EnsureBound();

            var eco = EconomyManager.Instance;
            var gm = GameManager.Instance;
            if (eco == null || gm == null || gm.Data == null) return;

            RefreshToggleVisuals();

            if (_summaryRateText != null)
            {
                bool auto = gm.Data.automationUnlocked && gm.Data.starterBuildStep >= 2;
                double rate = eco.TotalIncomePerSec;
                _summaryRateText.text = auto
                    ? $"Factory Output: <color=#4ADE80>{NumberFormatter.FormatCurrency(rate)}/s</color>"
                    : $"Manual Power: <color=#FFD166>{NumberFormatter.FormatCurrency(rate)}/s</color> (Unlock Auto in Shop)";
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] != null)
                    _cards[i].Refresh(_buyMode, _upgradeGreenSprite, _unlockGoldSprite, _upgradeDisabledSprite);
            }
        }

        private void EnsureBound()
        {
            if (_bound || EconomyManager.Instance == null) return;

            var list = EconomyManager.Instance.Machines;
            for (int i = 0; i < _cards.Count && i < list.Count; i++)
            {
                if (_cards[i] == null || list[i] == null) continue;
                Sprite ic = _machineIcons != null && i < _machineIcons.Length ? _machineIcons[i] : null;
                _cards[i].Bind(list[i], ic, HandleUpgradeRequested);
            }
            _bound = list.Count > 0;
        }

        private void HandleUpgradeRequested(string machineId)
        {
            var eco = EconomyManager.Instance;
            var gm = GameManager.Instance;
            if (eco == null || gm == null || gm.Data == null) return;

            int count = _buyMode < 0 ? eco.GetMaxAffordableLevels(machineId) : _buyMode;
            if (count <= 0) return;

            if (eco.TryUpgradeMachine(machineId, count))
                RefreshAllCards();
        }

        private void RefreshToggleVisuals()
        {
            SetToggleBg(_buy1Bg, _buyMode == 1);
            SetToggleBg(_buy10Bg, _buyMode == 10);
            SetToggleBg(_buy100Bg, _buyMode == 100);
            SetToggleBg(_buyMaxBg, _buyMode < 0);
        }

        private void SetToggleBg(UnityEngine.UI.Image img, bool active)
        {
            if (img == null) return;
            img.sprite = active ? _toggleActiveSprite : _toggleInactiveSprite;
            img.color = active ? Color.white : new Color(0.85f, 0.88f, 0.94f, 0.92f);
        }

        private void RequestClose()
        {
            if (OnCloseRequested != null)
                OnCloseRequested.Invoke();
            else
                Hide();
        }

        private void OnCoinsChanged(double _, double __) { if (IsVisible) RefreshAllCards(); }
        private void OnMachineUpgraded(string _, int __) { if (IsVisible) RefreshAllCards(); }
        private void OnStageUnlocked(int _) { if (IsVisible) RefreshAllCards(); }
        private void OnStateChanged(string _) { if (IsVisible) RefreshAllCards(); }
        private void OnNgChanged(int _) { if (IsVisible) RefreshAllCards(); }
    }
}

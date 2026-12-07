using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// M9/M13 City &amp; India Map drawer panel: defaults to the interactive 36-state India Map
    /// view with quick sub-tab switching to the 4 Eco City Export Districts.
    /// </summary>
    public class CityPanel : ScreenBase
    {
        [Header("Header & Sub-Tab Switcher")]
        [SerializeField] private UnityEngine.UI.Button _backButton;
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private UnityEngine.UI.Button _indiaMapTabButton;
        [SerializeField] private UnityEngine.UI.Image _indiaMapTabImage;
        [SerializeField] private UnityEngine.UI.Button _districtsTabButton;
        [SerializeField] private UnityEngine.UI.Image _districtsTabImage;
        [SerializeField] private Sprite _tabActiveSprite;
        [SerializeField] private Sprite _tabInactiveSprite;

        [Header("Sub-Views")]
        [SerializeField] private GameObject _indiaMapSubView;
        [SerializeField] private GameObject _districtsSubView;
        [SerializeField] private IndiaMapPanel _indiaMapPanel;

        [Header("Sprites & District Cards")]
        [SerializeField] private Sprite _upgradeGreenSprite;
        [SerializeField] private Sprite _unlockGoldSprite;
        [SerializeField] private Sprite _disabledGraySprite;
        [SerializeField] private Sprite[] _districtIcons;
        [SerializeField] private List<DistrictCardView> _cards = new List<DistrictCardView>();

        private bool _showingDistricts;

        public IndiaMapPanel IndiaMapPanel => _indiaMapPanel;

        public event Action OnCloseRequested;
        public event Action<string> OnStatusMessageRequested;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null)
                _backButton.onClick.AddListener(RequestClose);
            if (_indiaMapTabButton != null)
                _indiaMapTabButton.onClick.AddListener(ShowIndiaMapTab);
            if (_districtsTabButton != null)
                _districtsTabButton.onClick.AddListener(ShowDistrictsTab);

            if (_indiaMapPanel != null)
            {
                _indiaMapPanel.OnReturnToFactoryRequested += _ => RequestClose();
                _indiaMapPanel.OnStateActionNotification += msg => OnStatusMessageRequested?.Invoke(msg);
            }
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnAnyEconomyChanged;
            EventBus.OnStageUnlocked += OnIntEvent;
            EventBus.OnDistrictUpgraded += OnIntEvent;
            EventBus.OnShipmentDispatched += OnIntEvent;
            EventBus.OnRebirth += OnRebirthEvent;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnAnyEconomyChanged;
            EventBus.OnStageUnlocked -= OnIntEvent;
            EventBus.OnDistrictUpgraded -= OnIntEvent;
            EventBus.OnShipmentDispatched -= OnIntEvent;
            EventBus.OnRebirth -= OnRebirthEvent;
        }

        protected override void OnShown()
        {
            if (_indiaMapPanel != null)
                _indiaMapPanel.ResetZoomAndPan();
            ApplySubTabVisuals();
            RefreshAll();
        }

        protected override void OnHidden()
        {
            if (_indiaMapPanel != null && _indiaMapPanel.DetailPopup != null)
                _indiaMapPanel.DetailPopup.Hide();
        }

        public override bool OnBackPressed()
        {
            if (_indiaMapPanel != null && _indiaMapPanel.DetailPopup != null && _indiaMapPanel.DetailPopup.IsVisible)
            {
                _indiaMapPanel.DetailPopup.Hide();
                return true;
            }
            RequestClose();
            return true;
        }

        /// <summary>Switches drawer cleanly to the 36-State India Map view.</summary>
        public void ShowIndiaMapTab()
        {
            _showingDistricts = false;
            if (_indiaMapPanel != null && _indiaMapPanel.DetailPopup != null)
                _indiaMapPanel.DetailPopup.Hide();
            ApplySubTabVisuals();
            RefreshAll();
        }

        /// <summary>Switches drawer cleanly to the 4 Eco City Export Districts view.</summary>
        public void ShowDistrictsTab()
        {
            _showingDistricts = true;
            if (_indiaMapPanel != null && _indiaMapPanel.DetailPopup != null)
                _indiaMapPanel.DetailPopup.Hide();
            ApplySubTabVisuals();
            RefreshAll();
        }

        public void RefreshAll()
        {
            var eco = EconomyManager.Instance;
            var gm = GameManager.Instance;
            if (eco == null || gm == null || gm.Data == null) return;

            var districts = eco.GetCityDistricts();
            double cityBonusPct = (eco.GetCityIncomeMultiplier() - 1.0) * 100.0;

            if (_indiaMapPanel != null)
                _indiaMapPanel.RefreshAll();

            if (_summaryText != null && _showingDistricts)
            {
                _summaryText.text =
                    $"Trucks Sent: <color=#7DD3FC>{gm.Data.totalShipments}</color>  •  " +
                    $"City Bonus: <color=#4ADE80>+{cityBonusPct:F0}%</color>  •  " +
                    $"Green: <color=#FFD166>{gm.Data.greenScore:F0}%</color>";
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] == null) continue;
                if (i < districts.Length)
                {
                    _cards[i].gameObject.SetActive(true);
                    Sprite ic = _districtIcons != null && _districtIcons.Length > 0
                        ? _districtIcons[i % _districtIcons.Length]
                        : null;
                    _cards[i].Bind(districts[i], ic, _upgradeGreenSprite, _unlockGoldSprite, _disabledGraySprite, HandleUpgradeClicked);
                }
                else
                {
                    _cards[i].gameObject.SetActive(false);
                }
            }
        }

        private void ApplySubTabVisuals()
        {
            if (_indiaMapSubView != null) _indiaMapSubView.SetActive(!_showingDistricts);
            if (_districtsSubView != null) _districtsSubView.SetActive(_showingDistricts);

            if (_indiaMapTabImage != null && _tabActiveSprite != null && _tabInactiveSprite != null)
                _indiaMapTabImage.sprite = !_showingDistricts ? _tabActiveSprite : _tabInactiveSprite;

            if (_districtsTabImage != null && _tabActiveSprite != null && _tabInactiveSprite != null)
                _districtsTabImage.sprite = _showingDistricts ? _tabActiveSprite : _tabInactiveSprite;
        }

        private void HandleUpgradeClicked(string districtId)
        {
            if (EconomyManager.Instance != null && EconomyManager.Instance.TryUpgradeDistrict(districtId))
                RefreshAll();
        }

        private void RequestClose() => OnCloseRequested?.Invoke();
        private void OnAnyEconomyChanged(double _, double __) { if (IsVisible) RefreshAll(); }
        private void OnIntEvent(int _) { if (IsVisible) RefreshAll(); }
        private void OnRebirthEvent(int _, int __) { if (IsVisible) RefreshAll(); }
    }
}

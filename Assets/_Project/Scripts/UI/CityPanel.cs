using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// M9 City Map & Export Destinations drawer panel: tracks export truck shipments,
    /// Green Score, global City Income Bonus, and lets players fund/upgrade 4 Eco City Districts.
    /// </summary>
    public class CityPanel : ScreenBase
    {
        [Header("Header & Summary")]
        [SerializeField] private UnityEngine.UI.Button _backButton;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Sprites & District Cards")]
        [SerializeField] private Sprite _upgradeGreenSprite;
        [SerializeField] private Sprite _unlockGoldSprite;
        [SerializeField] private Sprite _disabledGraySprite;
        [SerializeField] private Sprite[] _districtIcons;
        [SerializeField] private List<DistrictCardView> _cards = new List<DistrictCardView>();

        public event Action OnCloseRequested;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null)
                _backButton.onClick.AddListener(RequestClose);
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
            RefreshAll();
        }

        public override bool OnBackPressed()
        {
            RequestClose();
            return true;
        }

        public void RefreshAll()
        {
            var eco = EconomyManager.Instance;
            var gm = GameManager.Instance;
            if (eco == null || gm == null || gm.Data == null) return;

            var districts = eco.GetCityDistricts();
            double cityBonusPct = (eco.GetCityIncomeMultiplier() - 1.0) * 100.0;

            if (_summaryText != null)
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

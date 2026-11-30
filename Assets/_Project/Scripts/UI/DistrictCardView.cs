using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Individual Eco City District card displaying delivery destination, level/progress,
    /// global City Income bonus, Green Score contribution, and Fund/Upgrade CTA.
    /// </summary>
    public class DistrictCardView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _levelBadgeText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _stageBadgeText;
        [SerializeField] private TMP_Text _bonusText;
        [SerializeField] private TMP_Text _descText;
        [SerializeField] private RectTransform _progressFillRect;
        [SerializeField] private UnityEngine.UI.Button _actionButton;
        [SerializeField] private Image _actionButtonImage;
        [SerializeField] private TMP_Text _actionTitleText;
        [SerializeField] private TMP_Text _actionCostText;

        private string _districtId;
        private Action<string> _onUpgradeClicked;

        private void Awake()
        {
            if (_actionButton != null)
                _actionButton.onClick.AddListener(HandleClick);
        }

        public void Bind(
            EconomyManager.CityDistrictProfile profile,
            Sprite iconSpr,
            Sprite upgradeGreenSpr,
            Sprite unlockGoldSpr,
            Sprite disabledGraySpr,
            Action<string> onUpgradeClicked)
        {
            _districtId = profile.id;
            _onUpgradeClicked = onUpgradeClicked;

            if (_iconImage != null && iconSpr != null)
                _iconImage.sprite = iconSpr;

            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            int currentStage = gm != null && gm.Data != null ? gm.Data.currentStage : 1;
            double coins = gm != null && gm.Data != null ? gm.Data.coins : 0.0;

            var entry = eco != null ? eco.GetDistrictEntry(profile.id) : null;
            int lvl = entry != null ? entry.level : 0;
            bool unlocked = entry != null && entry.unlocked && lvl > 0;
            bool stageReady = currentStage >= profile.unlockStage;
            bool isMax = lvl >= profile.maxLevel;

            if (_nameText != null)
                _nameText.text = profile.displayName.ToUpperInvariant();

            if (_stageBadgeText != null)
            {
                _stageBadgeText.text = stageReady ? $"STAGE {profile.unlockStage}" : $"LOCKED • S{profile.unlockStage}";
                _stageBadgeText.color = stageReady ? new Color(0.49f, 0.83f, 0.99f) : new Color(1f, 0.65f, 0.30f);
            }

            if (_levelBadgeText != null)
                _levelBadgeText.text = unlocked ? $"LV.{lvl}/{profile.maxLevel}" : "LOCKED";

            if (_bonusText != null)
            {
                double currentBonusPct = lvl * profile.bonusPerLevel * 100.0;
                double nextAddPct = profile.bonusPerLevel * 100.0;
                _bonusText.text = isMax
                    ? $"City Bonus: +{currentBonusPct:F0}% (MAX)"
                    : $"Bonus: +{currentBonusPct:F0}% (<color=#4ADE80>+{nextAddPct:F0}%</color>)";
            }

            if (_descText != null)
                _descText.text = profile.description;

            if (_progressFillRect != null)
            {
                float ratio = profile.maxLevel > 0 ? Mathf.Clamp01((float)lvl / profile.maxLevel) : 0f;
                float maxX = Mathf.Lerp(0.04f, 0.985f, ratio);
                _progressFillRect.anchorMin = new Vector2(0.015f, 0.14f);
                _progressFillRect.anchorMax = new Vector2(maxX, 0.86f);
                _progressFillRect.offsetMin = Vector2.zero;
                _progressFillRect.offsetMax = Vector2.zero;
            }

            double cost = eco != null ? eco.GetDistrictUpgradeCost(profile, lvl) : profile.baseCost;
            bool canAfford = stageReady && !isMax && coins >= cost;

            if (_actionButton != null)
                _actionButton.interactable = canAfford;

            if (_actionButtonImage != null)
            {
                if (!stageReady || isMax || !canAfford)
                    _actionButtonImage.sprite = disabledGraySpr;
                else
                    _actionButtonImage.sprite = unlocked ? upgradeGreenSpr : unlockGoldSpr;
            }

            if (_actionTitleText != null)
            {
                if (!stageReady) _actionTitleText.text = $"STAGE {profile.unlockStage}";
                else if (isMax) _actionTitleText.text = "MAXED";
                else _actionTitleText.text = unlocked ? "UPGRADE" : "FUND HUB";
            }

            if (_actionCostText != null)
            {
                _actionCostText.text = isMax ? "MAX" : NumberFormatter.Format(cost);
            }
        }

        private void HandleClick()
        {
            if (!string.IsNullOrEmpty(_districtId))
                _onUpgradeClicked?.Invoke(_districtId);
        }
    }
}

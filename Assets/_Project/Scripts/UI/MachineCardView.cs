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
    /// Reusable upgrade card displaying one recycling machine's icon, level, 25-level 2x milestone
    /// progress bar, speed bar, live +$/s output preview, and x1/x10/x100/Max upgrade button.
    /// </summary>
    public class MachineCardView : MonoBehaviour
    {
        [Header("Left Identity & Level")]
        [SerializeField] private UnityEngine.UI.Image _iconImage;
        [SerializeField] private TMP_Text _levelBadgeText;
        [SerializeField] private TMP_Text _milestoneCounterText;

        [Header("Center Stats & Progress Bars")]
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _stageBadgeText;
        [SerializeField] private TMP_Text _outputRateText;
        [SerializeField] private RectTransform _milestoneFillRect;
        [SerializeField] private TMP_Text _milestoneTargetText;
        [SerializeField] private TMP_Text _speedText;
        [SerializeField] private RectTransform _speedFillRect;

        [Header("Right Upgrade CTA")]
        [SerializeField] private UnityEngine.UI.Button _upgradeButton;
        [SerializeField] private UnityEngine.UI.Image _upgradeButtonImage;
        [SerializeField] private TMP_Text _upgradeCountText;
        [SerializeField] private TMP_Text _upgradeCostText;
        [SerializeField] private GameObject _costCoinIcon;

        private MachineDataSO _data;
        private Action<string> _onUpgradeClicked;

        public string MachineId => _data != null ? _data.machineId : string.Empty;

        private void Awake()
        {
            if (_upgradeButton != null)
                _upgradeButton.onClick.AddListener(HandleClick);
        }

        public void Bind(MachineDataSO data, Sprite iconSprite, Action<string> onUpgradeClicked)
        {
            _data = data;
            _onUpgradeClicked = onUpgradeClicked;

            if (_iconImage != null && iconSprite != null)
                _iconImage.sprite = iconSprite;
            if (_nameText != null && data != null)
                _nameText.text = data.displayName.ToUpperInvariant();
        }

        public void Refresh(int buyMode, Sprite activeBtnSpr, Sprite goldBtnSpr, Sprite disabledBtnSpr)
        {
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (_data == null || gm == null || gm.Data == null || eco == null)
                return;

            SaveData d = gm.Data;
            int level = eco.GetMachineLevel(_data.machineId);
            int interval = eco.Config != null ? eco.Config.milestoneInterval : 25;
            float mMult = eco.Config != null ? eco.Config.milestoneMultiplier : 2.0f;

            bool stageUnlocked = d.currentStage >= _data.unlockStage;
            bool starterReady = (_data.machineId != "sorter" || d.starterBuildStep >= 2)
                && (_data.machineId != "dock_packer" || d.starterBuildStep >= 1);
            bool isMax = level >= _data.maxLevel;

            if (_iconImage != null)
                _iconImage.color = stageUnlocked && starterReady ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.85f);

            if (_levelBadgeText != null)
                _levelBadgeText.text = level > 0 ? $"LV.{level}" : (stageUnlocked ? "READY" : "LOCKED");

            int nextMilestone = Mathf.Min(_data.maxLevel, ((level / interval) + 1) * interval);
            if (_milestoneCounterText != null)
                _milestoneCounterText.text = isMax ? "MAX" : $"{level}/{nextMilestone}";

            double multNow = _data.GetMilestoneMultiplier(level, interval, mMult);
            if (_stageBadgeText != null)
            {
                if (!stageUnlocked)
                {
                    _stageBadgeText.text = $"STAGE {_data.unlockStage}";
                    _stageBadgeText.color = new Color(1f, 0.52f, 0.36f);
                }
                else
                {
                    _stageBadgeText.text = multNow > 1.0 ? $"ST.{_data.unlockStage} • x{multNow:0}" : $"STAGE {_data.unlockStage}";
                    _stageBadgeText.color = multNow > 1.0 ? new Color(1f, 0.85f, 0.28f) : new Color(0.49f, 0.84f, 0.99f);
                }
            }

            int buyCount = ResolveBuyCount(buyMode, level, eco);
            double cost = buyCount > 0 ? eco.GetBulkUpgradeCost(_data.machineId, buyCount) : 0.0;
            double currOut = _data.GetOutputPerSec(level, interval, mMult);
            double nextOut = buyCount > 0 ? _data.GetOutputPerSec(level + buyCount, interval, mMult) : currOut;
            double deltaOut = Math.Max(0.0, nextOut - currOut);

            if (_outputRateText != null)
            {
                _outputRateText.text = buyCount > 0 && stageUnlocked && starterReady && !isMax
                    ? $"{NumberFormatter.FormatCurrency(currOut)}/s <color=#4ADE80>(+{NumberFormatter.FormatCurrency(deltaOut)})</color>"
                    : $"{NumberFormatter.FormatCurrency(currOut)}/s";
            }

            if (_milestoneFillRect != null)
            {
                float ratio = isMax ? 1f : Mathf.Clamp01(level / (float)Mathf.Max(1, nextMilestone));
                SetBarFill(_milestoneFillRect, ratio);
            }

            if (_milestoneTargetText != null)
                _milestoneTargetText.text = isMax ? "MAX BONUS" : $"x2 @ LV.{nextMilestone}";

            float speed = _data.GetSpeedAtLevel(Mathf.Max(1, level));
            if (_speedText != null)
                _speedText.text = $"Speed: {speed:F2}x";

            if (_speedFillRect != null)
                SetBarFill(_speedFillRect, Mathf.Clamp01((speed - 0.8f) / 4.2f));

            // CTA Button state
            bool canPress = stageUnlocked && starterReady && !isMax && buyCount > 0 && d.coins >= cost;
            if (_upgradeButton != null)
                _upgradeButton.interactable = canPress;

            if (_upgradeButtonImage != null)
            {
                if (!stageUnlocked || !starterReady || isMax || d.coins < cost)
                    _upgradeButtonImage.sprite = disabledBtnSpr;
                else if (level == 0)
                    _upgradeButtonImage.sprite = goldBtnSpr != null ? goldBtnSpr : activeBtnSpr;
                else
                    _upgradeButtonImage.sprite = activeBtnSpr;
            }

            if (!starterReady)
            {
                if (_upgradeCountText != null) _upgradeCountText.text = "YARD FIRST";
                SetCostDisplay(false, "STEP 2", new Color(0.49f, 0.84f, 0.99f));
            }
            else if (!stageUnlocked)
            {
                if (_upgradeCountText != null) _upgradeCountText.text = "LOCKED";
                SetCostDisplay(false, $"STAGE {_data.unlockStage}", new Color(1f, 0.82f, 0.40f));
            }
            else if (isMax)
            {
                if (_upgradeCountText != null) _upgradeCountText.text = "MAXED";
                SetCostDisplay(false, "MAX", new Color(1f, 0.82f, 0.40f));
            }
            else
            {
                int displayCount = Mathf.Max(1, buyCount);
                if (_upgradeCountText != null)
                    _upgradeCountText.text = level == 0 ? $"UNLOCK +{displayCount}" : $"UPGRADE +{displayCount}";
                Color priceCol = d.coins >= cost ? Color.white : new Color(0.95f, 0.95f, 0.98f, 0.85f);
                SetCostDisplay(true, NumberFormatter.Format(cost), priceCol);
            }
        }

        private void SetCostDisplay(bool showCoin, string costText, Color textColor)
        {
            if (_costCoinIcon != null) _costCoinIcon.SetActive(showCoin);
            if (_upgradeCostText == null) return;

            _upgradeCostText.text = costText;
            _upgradeCostText.color = textColor;
            _upgradeCostText.alignment = showCoin ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;

            var rt = _upgradeCostText.rectTransform;
            rt.anchorMin = new Vector2(showCoin ? 0.37f : 0.06f, 0.04f);
            rt.anchorMax = new Vector2(0.95f, 0.96f);
        }

        private int ResolveBuyCount(int buyMode, int currentLevel, EconomyManager eco)
        {
            if (_data == null) return 0;
            int remaining = Mathf.Max(0, _data.maxLevel - currentLevel);
            if (remaining <= 0) return 0;

            if (buyMode < 0)
            {
                int maxAff = eco.GetMaxAffordableLevels(_data.machineId);
                return maxAff > 0 ? maxAff : 1; // Show 1-level cost preview when unaffordable
            }

            return Mathf.Min(buyMode, remaining);
        }

        private void HandleClick()
        {
            if (_data != null)
                _onUpgradeClicked?.Invoke(_data.machineId);
        }

        private static void SetBarFill(RectTransform rt, float ratio)
        {
            float maxX = Mathf.Lerp(0.05f, 0.985f, Mathf.Clamp01(ratio));
            rt.anchorMin = new Vector2(0.015f, 0.14f);
            rt.anchorMax = new Vector2(maxX, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

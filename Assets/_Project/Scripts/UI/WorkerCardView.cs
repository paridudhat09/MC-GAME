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
    /// Individual Worker/Bot card row inside Screen 5 Workers & Bots Panel:
    /// shows portrait, stage/level status, income bonus preview, speed/capacity bar,
    /// and HIRE / UPGRADE CTA button.
    /// </summary>
    public class WorkerCardView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _levelBadgeText;
        [SerializeField] private TMP_Text _capCounterText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _statusBadgeText;
        [SerializeField] private TMP_Text _bonusText;
        [SerializeField] private TMP_Text _descText;
        [SerializeField] private TMP_Text _speedText;
        [SerializeField] private RectTransform _speedFillRect;

        [SerializeField] private UnityEngine.UI.Button _actionButton;
        [SerializeField] private Image _actionButtonImage;
        [SerializeField] private TMP_Text _actionTitleText;
        [SerializeField] private TMP_Text _actionCostText;
        [SerializeField] private GameObject _costCoinIcon;

        private WorkerDataSO _data;
        private Action<string> _onActionClicked;

        public string WorkerId => _data != null ? _data.workerId : string.Empty;

        private void Awake()
        {
            if (_actionButton != null)
                _actionButton.onClick.AddListener(HandleClick);
        }

        public void Bind(WorkerDataSO data, Sprite iconSprite, Action<string> onActionClicked)
        {
            _data = data;
            _onActionClicked = onActionClicked;

            if (_iconImage != null && iconSprite != null)
                _iconImage.sprite = iconSprite;
            if (_nameText != null && _data != null)
                _nameText.text = _data.displayName.ToUpperInvariant();
            if (_descText != null && _data != null)
                _descText.text = _data.roleDescription;
        }

        public void Refresh(Sprite upgradeGreenSpr, Sprite hireGoldSpr, Sprite disabledSpr)
        {
            if (_data == null) return;
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (gm == null || gm.Data == null || eco == null) return;

            SaveData d = gm.Data;
            var entry = eco.GetWorkerEntry(_data.workerId);
            bool unlocked = entry != null && entry.unlocked;
            int level = unlocked ? Mathf.Max(1, entry.level) : 0;

            bool stageUnlocked = d.currentStage >= _data.unlockStage;
            bool starterReady = (_data.workerId != "collector" && _data.workerId != "packer_bot") || d.starterBuildStep >= 2;
            bool isMax = unlocked && level >= _data.maxLevel;

            if (_iconImage != null)
                _iconImage.color = stageUnlocked && starterReady ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.85f);

            if (_levelBadgeText != null)
                _levelBadgeText.text = unlocked ? $"LV.{level}" : (stageUnlocked ? "READY" : "LOCKED");

            if (_capCounterText != null)
                _capCounterText.text = isMax ? "MAX" : $"{level}/{_data.maxLevel}";

            int pctNow = unlocked ? Mathf.RoundToInt(level * _data.incomeBonusPerLevel * 100f) : 0;
            int pctNext = Mathf.RoundToInt((level + 1) * _data.incomeBonusPerLevel * 100f);
            int pctStep = Mathf.RoundToInt(_data.incomeBonusPerLevel * 100f);

            if (_statusBadgeText != null)
            {
                if (!stageUnlocked)
                {
                    _statusBadgeText.text = $"STAGE {_data.unlockStage}";
                    _statusBadgeText.color = new Color(1f, 0.52f, 0.36f);
                }
                else if (unlocked)
                {
                    _statusBadgeText.text = $"ACTIVE • +{pctNow}%";
                    _statusBadgeText.color = new Color(0.29f, 0.87f, 0.50f);
                }
                else
                {
                    _statusBadgeText.text = $"STAGE {_data.unlockStage}";
                    _statusBadgeText.color = new Color(0.49f, 0.84f, 0.99f);
                }
            }

            if (_bonusText != null)
            {
                if (isMax)
                    _bonusText.text = $"Income Boost: <color=#4ADE80>+{pctNow}% MAX</color>";
                else if (unlocked)
                    _bonusText.text = $"Income +{pctNow}% <color=#4ADE80>(+{pctStep}% -> +{pctNext}%)</color>";
                else
                    _bonusText.text = $"Unlock Boost: <color=#FFD166>+{pctStep}% Factory Income</color>";
            }

            float spd = _data.GetSpeed(Mathf.Max(1, level));
            int cap = _data.GetCapacity(Mathf.Max(1, level));
            if (_speedText != null)
                _speedText.text = $"Speed: {spd:F1}x  •  Batch: {cap}";

            if (_speedFillRect != null)
                SetBarFill(_speedFillRect, unlocked ? Mathf.Clamp01((spd - 1.5f) / 14f) : 0.04f);

            double cost = eco.GetWorkerActionCost(_data.workerId);
            bool canAfford = d.coins >= cost;
            bool canPress = stageUnlocked && starterReady && !isMax && canAfford;

            if (_actionButton != null)
                _actionButton.interactable = canPress;

            if (_actionButtonImage != null)
            {
                if (!stageUnlocked || !starterReady || isMax || !canAfford)
                    _actionButtonImage.sprite = disabledSpr;
                else if (!unlocked)
                    _actionButtonImage.sprite = hireGoldSpr != null ? hireGoldSpr : upgradeGreenSpr;
                else
                    _actionButtonImage.sprite = upgradeGreenSpr;
            }

            if (!starterReady)
            {
                if (_actionTitleText != null) _actionTitleText.text = "YARD FIRST";
                SetCostDisplay(false, "STEP 2", new Color(0.49f, 0.84f, 0.99f));
            }
            else if (!stageUnlocked)
            {
                if (_actionTitleText != null) _actionTitleText.text = "LOCKED";
                SetCostDisplay(false, $"STAGE {_data.unlockStage}", new Color(1f, 0.82f, 0.40f));
            }
            else if (isMax)
            {
                if (_actionTitleText != null) _actionTitleText.text = "MAXED";
                SetCostDisplay(false, "MAX", new Color(1f, 0.82f, 0.40f));
            }
            else
            {
                if (_actionTitleText != null)
                    _actionTitleText.text = unlocked ? "UPGRADE +1" : "HIRE BOT";
                Color priceCol = canAfford ? Color.white : new Color(0.95f, 0.95f, 0.98f, 0.85f);
                SetCostDisplay(true, NumberFormatter.Format(cost), priceCol);
            }
        }

        private void SetCostDisplay(bool showCoin, string costText, Color textColor)
        {
            if (_costCoinIcon != null) _costCoinIcon.SetActive(showCoin);
            if (_actionCostText == null) return;

            _actionCostText.text = costText;
            _actionCostText.color = textColor;
            _actionCostText.alignment = showCoin ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;

            var rt = _actionCostText.rectTransform;
            rt.anchorMin = new Vector2(showCoin ? 0.37f : 0.06f, 0.04f);
            rt.anchorMax = new Vector2(0.95f, 0.96f);
        }

        private void HandleClick()
        {
            if (_data != null)
                _onActionClicked?.Invoke(_data.workerId);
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

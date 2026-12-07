using System;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.States;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Modal detail popup shown when tapping a state pin on the India Map or state list.
    /// Displays specialty, difficulty modifiers, stage progress, and Enter/Select actions.
    /// </summary>
    public class StateDetailPopup : ScreenBase
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _rankTierText;
        [SerializeField] private UnityEngine.UI.Image _statusPillImage;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _specialtyTitleText;
        [SerializeField] private TMP_Text _specialtyDescText;
        [SerializeField] private TMP_Text _statsText;
        [SerializeField] private TMP_Text _stageProgressText;
        [SerializeField] private RectTransform _stageFillRect;
        [SerializeField] private UnityEngine.UI.Button _primaryActionButton;
        [SerializeField] private UnityEngine.UI.Image _primaryButtonImage;
        [SerializeField] private TMP_Text _primaryActionLabel;
        [SerializeField] private UnityEngine.UI.Button _closeButton;

        [Header("Button Sprites")]
        [SerializeField] private Sprite _greenBtnSprite;
        [SerializeField] private Sprite _blueBtnSprite;
        [SerializeField] private Sprite _goldBtnSprite;
        [SerializeField] private Sprite _grayBtnSprite;

        private string _stateId;
        private Action<string> _onStateActionClicked;

        protected override void Awake()
        {
            base.Awake();
            if (_closeButton != null)
                _closeButton.onClick.AddListener(Hide);
            if (_primaryActionButton != null)
                _primaryActionButton.onClick.AddListener(HandlePrimaryAction);
        }

        /// <summary>Populates and opens the popup for a specific Indian state.</summary>
        public void BindAndShow(
            IndianStateSO state,
            int highestStage,
            bool unlocked,
            bool completed,
            bool isCurrent,
            Action<string> onStateActionClicked)
        {
            if (state == null) return;

            _stateId = state.stateId;
            _onStateActionClicked = onStateActionClicked;

            if (_titleText != null)
                _titleText.text = state.displayName.ToUpperInvariant();

            if (_rankTierText != null)
                _rankTierText.text = $"STATE #{state.unlockOrder}/36  •  {IndiaMapBuilder.GetTierLabel(state.difficultyTier)}";

            if (_statusPillImage != null)
            {
                _statusPillImage.color = Color.white;
                if (completed) _statusPillImage.sprite = _greenBtnSprite;
                else if (isCurrent) _statusPillImage.sprite = _blueBtnSprite;
                else if (unlocked) _statusPillImage.sprite = _goldBtnSprite;
                else _statusPillImage.sprite = _grayBtnSprite;
            }

            if (_statusText != null)
            {
                if (completed) _statusText.text = "COMPLETED - GREEN";
                else if (isCurrent) _statusText.text = "CURRENTLY ACTIVE";
                else if (unlocked) _statusText.text = "UNLOCKED";
                else _statusText.text = $"LOCKED - FINISH STATE #{Mathf.Max(1, state.unlockOrder - 1)}";
            }

            if (_specialtyTitleText != null)
                _specialtyTitleText.text = $"SPECIALTY: {state.specialtyName.ToUpperInvariant()}";

            if (_specialtyDescText != null)
                _specialtyDescText.text = state.specialtyDescription;

            if (_statsText != null)
            {
                _statsText.text =
                    $"COST: <color=#FFD166>x{state.costMultiplier:0.00}</color>   •   " +
                    $"INCOME: <color=#4ADE80>x{state.incomeMultiplier:0.00}</color>\n" +
                    $"SPECIALTY: <color=#7DD3FC>+{state.specialtyBonusPercent:F0}%</color>   •   " +
                    $"PASSIVE: <color=#4ADE80>+{IndiaMapBuilder.FormatSmallCurrency(state.passiveIncomePerSec)}</color>";
            }

            int stageVal = completed ? 10 : (unlocked ? Mathf.Clamp(highestStage, 1, 10) : 0);
            if (_stageProgressText != null)
                _stageProgressText.text = completed ? "ALL STAGES COMPLETE (10/10)" : $"STAGE PROGRESS: {stageVal}/10";

            if (_stageFillRect != null)
            {
                float ratio = Mathf.Clamp01(stageVal / 10f);
                _stageFillRect.gameObject.SetActive(ratio > 0.001f);
                if (ratio > 0.001f)
                {
                    float maxX = Mathf.Lerp(0.04f, 0.985f, ratio);
                    _stageFillRect.anchorMin = new Vector2(0.015f, 0.14f);
                    _stageFillRect.anchorMax = new Vector2(maxX, 0.86f);
                    _stageFillRect.offsetMin = Vector2.zero;
                    _stageFillRect.offsetMax = Vector2.zero;
                }
            }

            bool actionable = unlocked || completed || isCurrent;
            if (_primaryActionButton != null)
                _primaryActionButton.interactable = actionable;

            if (_primaryButtonImage != null)
            {
                if (!actionable) _primaryButtonImage.sprite = _grayBtnSprite;
                else if (isCurrent) _primaryButtonImage.sprite = _blueBtnSprite;
                else if (completed) _primaryButtonImage.sprite = _greenBtnSprite;
                else _primaryButtonImage.sprite = _goldBtnSprite;
            }

            if (_primaryActionLabel != null)
            {
                if (isCurrent) _primaryActionLabel.text = "PLAYING HERE";
                else if (completed) _primaryActionLabel.text = "VIEW STATE";
                else if (unlocked) _primaryActionLabel.text = "ENTER STATE";
                else _primaryActionLabel.text = $"LOCKED (#{Mathf.Max(1, state.unlockOrder - 1)} FIRST)";
            }

            transform.SetAsLastSibling();
            Show();
        }

        private void HandlePrimaryAction()
        {
            if (string.IsNullOrEmpty(_stateId)) return;
            _onStateActionClicked?.Invoke(_stateId);
        }
    }
}

using System;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.States;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Scrollable list card entry for one Indian state/UT inside IndiaMapPanel's List view.
    /// Lets mobile players inspect or select any of the 36 states without precision map tapping.
    /// </summary>
    public class StateListRowView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _orderBadgeImage;
        [SerializeField] private TMP_Text _orderText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _specialtyText;
        [SerializeField] private TMP_Text _tierText;
        [SerializeField] private RectTransform _progressFillRect;
        [SerializeField] private UnityEngine.UI.Button _actionButton;
        [SerializeField] private UnityEngine.UI.Image _actionButtonImage;
        [SerializeField] private TMP_Text _actionLabelText;

        private string _stateId;
        private Action<string> _onSelected;

        private void Awake()
        {
            if (_actionButton != null)
                _actionButton.onClick.AddListener(HandleClick);
        }

        /// <summary>Binds state info and status visuals onto this list card.</summary>
        public void Bind(
            IndianStateSO state,
            int highestStage,
            bool unlocked,
            bool completed,
            bool isCurrent,
            Sprite greenBtnSpr,
            Sprite blueBtnSpr,
            Sprite goldBtnSpr,
            Sprite grayBtnSpr,
            Action<string> onSelected)
        {
            if (state == null) return;

            _stateId = state.stateId;
            _onSelected = onSelected;

            if (_orderText != null)
                _orderText.text = $"#{state.unlockOrder:D2}";

            if (_orderBadgeImage != null)
            {
                if (completed) _orderBadgeImage.color = IndiaMapBuilder.NodeCompleteColor;
                else if (isCurrent) _orderBadgeImage.color = IndiaMapBuilder.NodeActiveColor;
                else if (unlocked) _orderBadgeImage.color = IndiaMapBuilder.NodeUnlockedColor;
                else _orderBadgeImage.color = IndiaMapBuilder.NodeLockedColor;
            }

            if (_nameText != null)
                _nameText.text = state.displayName.ToUpperInvariant();

            if (_specialtyText != null)
                _specialtyText.text = $"{state.specialtyName}  •  +{state.specialtyBonusPercent:F0}%";

            if (_tierText != null)
            {
                int stageDisplay = completed ? 10 : Mathf.Clamp(highestStage, unlocked ? 1 : 0, 10);
                _tierText.text = unlocked || completed
                    ? $"{IndiaMapBuilder.GetTierLabel(state.difficultyTier)}  •  S{stageDisplay}/10"
                    : IndiaMapBuilder.GetTierLabel(state.difficultyTier);
            }

            if (_progressFillRect != null)
            {
                float ratio = completed ? 1f : (unlocked ? Mathf.Clamp01(Mathf.Max(1, highestStage) / 10f) : 0f);
                _progressFillRect.gameObject.SetActive(ratio > 0.001f);
                if (ratio > 0.001f)
                {
                    float maxX = Mathf.Lerp(0.04f, 0.985f, ratio);
                    _progressFillRect.anchorMin = new Vector2(0.015f, 0.14f);
                    _progressFillRect.anchorMax = new Vector2(maxX, 0.86f);
                    _progressFillRect.offsetMin = Vector2.zero;
                    _progressFillRect.offsetMax = Vector2.zero;
                }
            }

            if (_actionButton != null)
                _actionButton.interactable = true;

            if (_actionButtonImage != null)
            {
                if (completed) _actionButtonImage.sprite = greenBtnSpr;
                else if (isCurrent) _actionButtonImage.sprite = blueBtnSpr;
                else if (unlocked) _actionButtonImage.sprite = goldBtnSpr;
                else _actionButtonImage.sprite = grayBtnSpr;
            }

            if (_actionLabelText != null)
            {
                if (completed) _actionLabelText.text = "GREEN";
                else if (isCurrent) _actionLabelText.text = "ACTIVE";
                else if (unlocked) _actionLabelText.text = "OPEN";
                else _actionLabelText.text = "LOCKED";
            }
        }

        private void HandleClick()
        {
            if (!string.IsNullOrEmpty(_stateId))
                _onSelected?.Invoke(_stateId);
        }
    }
}

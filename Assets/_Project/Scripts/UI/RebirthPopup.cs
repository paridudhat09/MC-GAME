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
    /// Screen 8 "Eco Rebirth" modal matching reference design:
    /// glowing green portal visual, previewed Green Points gain, permanent +10%/GP
    /// income boost comparison, Stage 10 requirement bar, RESTART & REGENERATE CTA,
    /// and < BACK close button.
    /// </summary>
    public class RebirthPopup : ScreenBase
    {
        [Header("Portal & Labels")]
        [SerializeField] private RectTransform _portalIconRect;
        [SerializeField] private TMP_Text _greenPointsGainText;
        [SerializeField] private TMP_Text _boostComparisonText;
        [SerializeField] private TMP_Text _requirementText;
        [SerializeField] private RectTransform _requirementFillRect;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button _rebirthButton;
        [SerializeField] private UnityEngine.UI.Image _rebirthButtonImage;
        [SerializeField] private TMP_Text _rebirthButtonLabel;
        [SerializeField] private UnityEngine.UI.Button _backButton;

        [Header("Button Sprites & Scene Links")]
        [SerializeField] private Sprite _readyGreenSprite;
        [SerializeField] private Sprite _disabledGraySprite;
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private FactoryStarterController _starterController;
        [SerializeField] private StageManager _stageManager;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null)
                _backButton.onClick.AddListener(ClosePopup);
            if (_rebirthButton != null)
                _rebirthButton.onClick.AddListener(OnRebirthClicked);
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnCoinsChanged;
            EventBus.OnStageUnlocked += OnStageChanged;
            EventBus.OnGreenPointsChanged += OnGpChanged;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnCoinsChanged;
            EventBus.OnStageUnlocked -= OnStageChanged;
            EventBus.OnGreenPointsChanged -= OnGpChanged;
        }

        private void Update()
        {
            if (IsVisible && _portalIconRect != null)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.045f;
                _portalIconRect.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        protected override void OnShown()
        {
            RefreshUI();
        }

        public void RefreshUI()
        {
            var gm = GameManager.Instance;
            var eco = EconomyManager.Instance;
            if (gm == null || gm.Data == null || eco == null) return;

            SaveData d = gm.Data;
            int minStage = eco.Config != null ? eco.Config.rebirthMinStage : 10;
            int perPointPct = Mathf.RoundToInt((eco.Config != null ? eco.Config.greenPointBonusPerPoint : 0.10f) * 100f);

            int currentGp = Mathf.Max(0, d.greenPoints);
            int previewGp = eco.PreviewRebirthGreenPoints();
            int currentBoostPct = currentGp * perPointPct;
            int nextBoostPct = (currentGp + previewGp) * perPointPct;

            bool canRebirth = eco.CanRebirth();

            if (_greenPointsGainText != null)
            {
                _greenPointsGainText.text = previewGp > 0
                    ? $"GREEN POINTS: +{previewGp}"
                    : $"GREEN POINTS: +0 (Owned: {currentGp})";
            }

            if (_boostComparisonText != null)
            {
                _boostComparisonText.text =
                    $"PERMANENT INCOME BOOST\n<color=#4ADE80>+{currentBoostPct}%  ->  +{nextBoostPct}%  (+{previewGp * perPointPct}%)</color>";
            }

            if (_requirementText != null)
            {
                if (canRebirth)
                    _requirementText.text = $"Stage {d.currentStage}/{minStage} Ready! Rebirths Completed: {d.rebirthCount}";
                else if (d.currentStage < minStage)
                    _requirementText.text = $"Unlock Stage {minStage} to Rebirth (Now: Stage {d.currentStage}/{minStage})";
                else
                    _requirementText.text = $"Earn more Lifetime Coins ($1B+) to forge +1 Green Point!";
            }

            if (_requirementFillRect != null)
            {
                float ratio = Mathf.Clamp01(d.currentStage / (float)Mathf.Max(1, minStage));
                float maxX = Mathf.Lerp(0.05f, 0.985f, ratio);
                _requirementFillRect.anchorMin = new Vector2(0.015f, 0.14f);
                _requirementFillRect.anchorMax = new Vector2(maxX, 0.86f);
                _requirementFillRect.offsetMin = Vector2.zero;
                _requirementFillRect.offsetMax = Vector2.zero;
            }

            if (_rebirthButton != null)
                _rebirthButton.interactable = canRebirth;

            if (_rebirthButtonImage != null)
                _rebirthButtonImage.sprite = canRebirth ? _readyGreenSprite : _disabledGraySprite;

            if (_rebirthButtonLabel != null)
            {
                _rebirthButtonLabel.text = canRebirth
                    ? "RESTART &\nREGENERATE"
                    : (d.currentStage < minStage ? $"REACH STAGE {minStage}" : "NEED MORE COINS");
            }
        }

        private void OnRebirthClicked()
        {
            var eco = EconomyManager.Instance;
            if (eco == null || !eco.TryPerformRebirth())
            {
                RefreshUI();
                return;
            }

            _conveyor?.ClearAllItems();
            _starterController?.ApplyProgressionState(false);
            _starterController?.PlayTruckArrival();
            _stageManager?.RefreshStageVisuals(false);

            ClosePopup();
            var hud = FindAnyObjectByType<HUDController>();
            hud?.RefreshAll();
            hud?.ShowToast($"Rebirth Complete! +{GameManager.Instance?.Data?.greenPoints * 10}% Permanent Income!");
        }

        private void ClosePopup()
        {
            if (UIManager.Instance != null && UIManager.Instance.PopupCount > 0)
                UIManager.Instance.PopPopup();
            else
                Hide();
        }

        private void OnCoinsChanged(double _, double __) { if (IsVisible) RefreshUI(); }
        private void OnStageChanged(int _) { if (IsVisible) RefreshUI(); }
        private void OnGpChanged(int _) { if (IsVisible) RefreshUI(); }
    }
}

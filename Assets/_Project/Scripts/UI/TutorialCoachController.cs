using System;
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
    /// Renders an animated pointing-finger hand + pulsing tap ring + dynamic callout card
    /// over live HUD / Shop / Drawer targets to guide new players through building & automation,
    /// and supports an on-demand 5-step interactive feature tour launched from Settings -> How To Play.
    /// </summary>
    public class TutorialCoachController : MonoBehaviour
    {
        public static bool RequestTourOnSceneLoad { get; set; }

        [Header("Tutorial Visuals (Non-Blocking Pointer)")]
        [SerializeField] private GameObject _visualRoot;
        [SerializeField] private RectTransform _canvasBoundsRect;
        [SerializeField] private RectTransform _fingerRect;
        [SerializeField] private RectTransform _tapRingRect;
        [SerializeField] private UnityEngine.UI.Image _tapRingImage;
        [SerializeField] private RectTransform _calloutRect;
        [SerializeField] private TMP_Text _calloutTitleText;
        [SerializeField] private TMP_Text _calloutBodyText;
        [SerializeField] private UnityEngine.UI.Button _nextButton;
        [SerializeField] private TMP_Text _nextButtonLabel;
        [SerializeField] private UnityEngine.UI.Button _skipButton;

        [Header("Scene Targets")]
        [SerializeField] private RectTransform _buildActionTarget;
        [SerializeField] private RectTransform _autoCollectTarget;
        [SerializeField] private RectTransform _shopTabTarget;
        [SerializeField] private RectTransform _shopBuyAutoBotTarget;
        [SerializeField] private RectTransform _shopCloseTarget;
        [SerializeField] private RectTransform _machinesTabTarget;
        [SerializeField] private RectTransform _workersTabTarget;
        [SerializeField] private RectTransform _nextStageTarget;
        [SerializeField] private RectTransform _stateSelectorTarget;

        [Header("Controllers & Popups")]
        [SerializeField] private HUDController _hudController;
        [SerializeField] private AutomationShopPopup _shopPopup;
        [SerializeField] private SettingsPopup _settingsPopup;
        [SerializeField] private OfflineEarningsPopup _offlinePopup;
        [SerializeField] private RebirthPopup _rebirthPopup;
        [SerializeField] private MachinesPanel _machinesPanel;
        [SerializeField] private WorkersPanel _workersPanel;
        [SerializeField] private OrdersPanel _ordersPanel;
        [SerializeField] private CityPanel _cityPanel;

        private readonly Vector3[] _corners = new Vector3[4];
        private bool _tourActive;
        private int _tourStepIndex;
        private bool _sawMachineTabStep;
        private float _animTime;
        private float _tourCooldown;

        public bool IsShowing => _visualRoot != null && _visualRoot.activeSelf;
        public bool IsTourActive => _tourActive;

        private void Awake()
        {
            if (_nextButton != null)
                _nextButton.onClick.AddListener(OnNextClicked);
            if (_skipButton != null)
                _skipButton.onClick.AddListener(OnSkipClicked);

            WireButtonAdvance(_autoCollectTarget, 0);
            WireButtonAdvance(_machinesTabTarget, 1);
            WireButtonAdvance(_workersTabTarget, 2);
            WireButtonAdvance(_nextStageTarget, 3);
            WireButtonAdvance(_stateSelectorTarget, 4);

            if (_visualRoot != null)
                _visualRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.OnMachineUpgraded += OnMachineUpgradedHandler;
        }

        private void OnDisable()
        {
            EventBus.OnMachineUpgraded -= OnMachineUpgradedHandler;
        }

        private void Start()
        {
            if (RequestTourOnSceneLoad)
            {
                RequestTourOnSceneLoad = false;
                StartInteractiveTour();
            }
        }

        private void LateUpdate()
        {
            if (_tourCooldown > 0f)
                _tourCooldown = Mathf.Max(0f, _tourCooldown - Time.unscaledDeltaTime);

            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null)
            {
                SetVisualActive(false);
                return;
            }

            if (IsBlockingOverlayOpen())
            {
                SetVisualActive(false);
                return;
            }

            if (_tourActive)
            {
                UpdateInteractiveTourVisuals();
                AnimatePointerAndRing();
                return;
            }

            var d = gm.Data;
            if (d.tutorialCompleted)
            {
                SetVisualActive(false);
                return;
            }

            UpdateOnboardingVisuals(d);
            if (_visualRoot != null && _visualRoot.activeSelf)
                AnimatePointerAndRing();
        }

        /// <summary>
        /// Launches the animated pointing-finger interactive guide on demand from Settings -> How To Play.
        /// If the player is still early in starter build/automation, resumes live onboarding; otherwise
        /// runs a 5-stop interactive tour across HUD, Machines, Workers, Stage, and India Map.
        /// </summary>
        public void StartInteractiveTour()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return;

            if (_settingsPopup != null && _settingsPopup.IsVisible)
            {
                if (UIManager.Instance != null) UIManager.Instance.CloseAllPopups();
                else _settingsPopup.Hide();
            }

            CloseOpenDrawers();

            if (!gm.Data.automationUnlocked)
            {
                gm.Data.tutorialCompleted = false;
                _tourActive = false;
                _sawMachineTabStep = false;
                SetVisualActive(true);
                return;
            }

            _tourActive = true;
            _tourStepIndex = 0;
            _tourCooldown = 0.25f;
            SetVisualActive(true);
        }

        private void UpdateOnboardingVisuals(SaveData d)
        {
            if (d.starterBuildStep == 0 && _buildActionTarget != null)
            {
                if (IsAnyDrawerOpen()) CloseOpenDrawers();
                PositionGuideAt(_buildActionTarget,
                    "STEP 1/5 • BUILD CONVEYOR",
                    $"Tap BUILD ${FactoryStarterController.ConveyorBuildCost:F0} to build your Conveyor Track!",
                    showNext: false, nextLabel: "NEXT");
                return;
            }

            if (d.starterBuildStep == 1 && _buildActionTarget != null)
            {
                if (IsAnyDrawerOpen()) CloseOpenDrawers();
                PositionGuideAt(_buildActionTarget,
                    "STEP 2/5 • PLACE SORTER",
                    $"Tap BUILD ${FactoryStarterController.SorterBuildCost:F0} to install the Blue Sorter Machine!",
                    showNext: false, nextLabel: "NEXT");
                return;
            }

            if (!d.automationUnlocked)
            {
                bool shopOpen = _shopPopup != null && _shopPopup.IsVisible;
                if (d.coins < FactoryStarterController.AutomationBotCost)
                {
                    if (shopOpen && _shopCloseTarget != null)
                    {
                        PositionGuideAt(_shopCloseTarget,
                            "STEP 3/5 • EARN MORE COINS",
                            $"Close Shop and tap COLLECT until you reach ${FactoryStarterController.AutomationBotCost:F0} Coins.",
                            showNext: false, nextLabel: "NEXT");
                    }
                    else if (_autoCollectTarget != null)
                    {
                        PositionGuideAt(_autoCollectTarget,
                            "STEP 3/5 • COLLECT SCRAP",
                            $"Tap COLLECT (or the Truck) to earn Coins! ({NumberFormatter.FormatCurrency(d.coins)} / ${FactoryStarterController.AutomationBotCost:F0})",
                            showNext: false, nextLabel: "NEXT");
                    }
                    return;
                }

                if (!shopOpen && _shopTabTarget != null)
                {
                    PositionGuideAt(_shopTabTarget,
                        "STEP 4/5 • OPEN SHOP",
                        $"You have ${FactoryStarterController.AutomationBotCost:F0}+ Coins! Tap SHOP below to hire your Collector Bot.",
                        showNext: false, nextLabel: "NEXT");
                }
                else if (shopOpen && _shopBuyAutoBotTarget != null)
                {
                    PositionGuideAt(_shopBuyAutoBotTarget,
                        "STEP 5/5 • HIRE AUTO-BOT",
                        $"Tap BUY ${FactoryStarterController.AutomationBotCost:F0} to automate your factory 24/7!",
                        showNext: false, nextLabel: "NEXT");
                }
                return;
            }

            // Automation unlocked: one closing step introducing Machines & 36-State Map
            if (_shopPopup != null && _shopPopup.IsVisible && _shopCloseTarget != null)
            {
                PositionGuideAt(_shopCloseTarget,
                    "AUTO-BOT ACTIVE!",
                    "Collector Bot hired! Close Shop to check your running factory.",
                    showNext: false, nextLabel: "NEXT");
                return;
            }

            bool machinesOpen = _machinesPanel != null && _machinesPanel.IsVisible;
            if (!machinesOpen && !_sawMachineTabStep && _machinesTabTarget != null)
            {
                PositionGuideAt(_machinesTabTarget,
                    "FINAL TIP • UPGRADES",
                    "Tap MACHINES to upgrade speed & earnings, then reach Stage 10 for India Map!",
                    showNext: true, nextLabel: "GOT IT!");
                return;
            }

            CompleteOnboarding("Tutorial Complete! Reach Stage 10 & explore all 36 Indian States!");
        }

        private void UpdateInteractiveTourVisuals()
        {
            switch (_tourStepIndex)
            {
                case 0:
                    PositionGuideAt(_autoCollectTarget,
                        "GUIDE 1/5 • COLLECT SCRAP",
                        "Tap COLLECT anytime (or the Scrap Truck) to drop extra scrap onto your belt!",
                        showNext: true, nextLabel: "NEXT ->");
                    break;
                case 1:
                    PositionGuideAt(_machinesTabTarget,
                        "GUIDE 2/5 • MACHINES",
                        "Open MACHINES to unlock & level up all 6 recycling machines in your factory.",
                        showNext: true, nextLabel: "NEXT ->");
                    break;
                case 2:
                    PositionGuideAt(_workersTabTarget,
                        "GUIDE 3/5 • ECO BOTS",
                        "Open WORKERS to hire & upgrade 5 automated bots for 24/7 idle income.",
                        showNext: true, nextLabel: "NEXT ->");
                    break;
                case 3:
                    PositionGuideAt(_nextStageTarget,
                        "GUIDE 4/5 • ADVANCE STAGES",
                        "Tap here to upgrade Stage 1 -> 10, then unlock & travel to the next Indian State!",
                        showNext: true, nextLabel: "NEXT ->");
                    break;
                default:
                    PositionGuideAt(_stateSelectorTarget,
                        "GUIDE 5/5 • 36 INDIAN STATES",
                        "Tap the State badge or INDIA MAP tab to view all 36 States, Trophies & New Game+!",
                        showNext: true, nextLabel: "DONE!");
                    break;
            }
        }

        private void PositionGuideAt(RectTransform target, string title, string body, bool showNext, string nextLabel)
        {
            if (target == null || _canvasBoundsRect == null)
            {
                SetVisualActive(false);
                return;
            }

            SetVisualActive(true);
            target.GetWorldCorners(_corners);
            Vector3 worldCenter = (_corners[0] + _corners[2]) * 0.5f;
            Vector2 localCenter = _canvasBoundsRect.InverseTransformPoint(worldCenter);

            Rect bounds = _canvasBoundsRect.rect;
            float clampedX = Mathf.Clamp(localCenter.x, bounds.xMin + 56f, bounds.xMax - 56f);
            float clampedY = Mathf.Clamp(localCenter.y, bounds.yMin + 56f, bounds.yMax - 56f);
            Vector2 targetPos = new Vector2(clampedX, clampedY);

            if (_tapRingRect != null)
                _tapRingRect.anchoredPosition = targetPos;

            if (_fingerRect != null)
            {
                // Upright right-hand pointer (pivot at fingertip 0.606, 0.926): place fingertip on lower-center of target while wrist stays in-bounds
                float fingerX = Mathf.Clamp(targetPos.x + 6f, bounds.xMin + 86f, bounds.xMax - 56f);
                float fingerY = Mathf.Clamp(targetPos.y - 12f, bounds.yMin + 132f, bounds.yMax - 24f);
                _fingerRect.anchoredPosition = new Vector2(fingerX, fingerY);
            }

            if (_calloutRect != null)
            {
                float cardHalfW = _calloutRect.rect.width > 10f ? _calloutRect.rect.width * 0.5f : 330f;
                float cardHalfH = _calloutRect.rect.height > 10f ? _calloutRect.rect.height * 0.5f : 80f;

                float cardX;
                float cardY;
                bool isRightSideColumn = targetPos.x > bounds.width * 0.34f && targetPos.y > -240f && targetPos.y < 320f;
                if (isRightSideColumn)
                {
                    // Place card cleanly to the left of SideFloatingActions so GIFT! and 2x SPEED stay unobstructed
                    cardX = Mathf.Clamp(targetPos.x - 135f - cardHalfW, bounds.xMin + cardHalfW + 24f, bounds.xMax - cardHalfW - 24f);
                    cardY = Mathf.Clamp(targetPos.y, bounds.yMin + cardHalfH + 170f, bounds.yMax - cardHalfH - 190f);
                }
                else
                {
                    bool shopOpen = _shopPopup != null && _shopPopup.IsVisible;
                    cardX = shopOpen ? 0f : Mathf.Clamp(targetPos.x * 0.45f, bounds.xMin + cardHalfW + 24f, bounds.xMax - cardHalfW - 24f);
                    bool placeAbove = targetPos.y < 0f;
                    // Jump cleanly above BuildStepBanner for bottom-dock tabs, and clear AutoBotCard when inside Shop
                    float offsetY = placeAbove ? (targetPos.y < bounds.yMin + 280f ? 380f : 195f) : (shopOpen ? -255f : -205f);
                    cardY = Mathf.Clamp(targetPos.y + offsetY, bounds.yMin + cardHalfH + 170f, bounds.yMax - cardHalfH - 190f);
                }

                _calloutRect.anchoredPosition = new Vector2(cardX, cardY);
            }

            if (_calloutTitleText != null) _calloutTitleText.text = title;
            if (_calloutBodyText != null) _calloutBodyText.text = body;

            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(showNext);
                if (_nextButtonLabel != null) _nextButtonLabel.text = nextLabel;
            }
        }

        private void AnimatePointerAndRing()
        {
            _animTime += Time.unscaledDeltaTime * 4.8f;
            float wave = Mathf.Sin(_animTime);
            // Tap press wave: 0 -> 1 smoothly
            float press = (wave + 1f) * 0.5f;

            if (_fingerRect != null)
            {
                // Upright tap: ease slightly down when lifting, push crisp & straight up into target on press
                Vector3 offset = new Vector3((1f - press) * 4f, -(1f - press) * 22f, 0f);
                _fingerRect.localScale = Vector3.one * Mathf.Lerp(1.06f, 0.90f, press);
                _fingerRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, 2f, press));
                if (_fingerRect.childCount > 0)
                    _fingerRect.GetChild(0).localPosition = offset;
            }

            if (_tapRingRect != null && _tapRingImage != null)
            {
                float ringT = Mathf.Repeat(Time.unscaledTime * 1.15f, 1f);
                float ringScale = Mathf.Lerp(0.55f, 1.55f, ringT);
                _tapRingRect.localScale = Vector3.one * ringScale;
                Color c = _tapRingImage.color;
                c.a = (1f - ringT) * 0.85f;
                _tapRingImage.color = c;
            }
        }

        private void OnNextClicked()
        {
            if (_tourActive)
            {
                AdvanceTourStep();
                return;
            }

            CompleteOnboarding("Tutorial Complete! Reach Stage 10 & explore all 36 Indian States!");
        }

        private void OnSkipClicked()
        {
            if (_tourActive)
            {
                _tourActive = false;
                SetVisualActive(false);
                _hudController?.ShowToast("Interactive Guide closed.");
                return;
            }

            CompleteOnboarding("Guide skipped. Open Settings -> HOW TO PLAY anytime!");
        }

        private void CompleteOnboarding(string toastMsg)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Data != null && !gm.Data.tutorialCompleted)
            {
                gm.Data.tutorialCompleted = true;
                gm.SaveNow();
            }
            _sawMachineTabStep = true;
            SetVisualActive(false);
            if (!string.IsNullOrEmpty(toastMsg))
                _hudController?.ShowToast(toastMsg, 2.8f);
        }

        private void WireButtonAdvance(RectTransform targetRect, int stepIdx)
        {
            if (targetRect == null) return;
            var btn = targetRect.GetComponent<UnityEngine.UI.Button>();
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                if (_tourActive && _tourStepIndex == stepIdx && _tourCooldown <= 0f)
                {
                    AdvanceTourStep();
                    return;
                }

                if (!_tourActive && stepIdx == 1 && GameManager.Instance?.Data != null && GameManager.Instance.Data.automationUnlocked)
                {
                    _sawMachineTabStep = true;
                }
            });
        }

        private void AdvanceTourStep()
        {
            _tourCooldown = 0.25f;
            _tourStepIndex++;
            if (_tourStepIndex >= 5)
            {
                _tourActive = false;
                SetVisualActive(false);
                _hudController?.ShowToast("Interactive Guide Complete! Have fun recycling!", 2.8f);
            }
        }

        private void OnMachineUpgradedHandler(string _, int __)
        {
            var gm = GameManager.Instance;
            if (!_tourActive && gm != null && gm.Data != null && gm.Data.automationUnlocked && !gm.Data.tutorialCompleted)
                CompleteOnboarding("Great Upgrade! Reach Stage 10 & unlock all 36 Indian States!");
        }

        private bool IsBlockingOverlayOpen()
        {
            if (_settingsPopup != null && _settingsPopup.IsVisible) return true;
            if (_offlinePopup != null && _offlinePopup.IsVisible) return true;
            if (_rebirthPopup != null && _rebirthPopup.IsVisible) return true;
            if (StateTransitionDirector.Instance != null && StateTransitionDirector.Instance.IsOverlayVisible) return true;
            if (GreenIndiaCelebration.Instance != null && GreenIndiaCelebration.Instance.IsVisible) return true;
            return false;
        }

        private bool IsAnyDrawerOpen()
        {
            return (_machinesPanel != null && _machinesPanel.IsVisible) ||
                   (_workersPanel != null && _workersPanel.IsVisible) ||
                   (_ordersPanel != null && _ordersPanel.IsVisible) ||
                   (_cityPanel != null && _cityPanel.IsVisible);
        }

        private void CloseOpenDrawers()
        {
            if (_machinesPanel != null && _machinesPanel.IsVisible) _machinesPanel.Hide();
            if (_workersPanel != null && _workersPanel.IsVisible) _workersPanel.Hide();
            if (_ordersPanel != null && _ordersPanel.IsVisible) _ordersPanel.Hide();
            if (_cityPanel != null && _cityPanel.IsVisible) _cityPanel.Hide();
            if (_shopPopup != null && _shopPopup.IsVisible)
            {
                if (UIManager.Instance != null) UIManager.Instance.CloseAllPopups();
                else _shopPopup.Hide();
            }
        }

        private void SetVisualActive(bool active)
        {
            if (_visualRoot != null && _visualRoot.activeSelf != active)
                _visualRoot.SetActive(active);
        }
    }
}

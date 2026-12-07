using System.Collections;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;
using ScrapRecyclingFactoryTycoon.States;
using ScrapRecyclingFactoryTycoon.Workers;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Coordinates M14 State Complete celebrations, 2.2s cinematic map travel transitions,
    /// full 3D factory scene reset/restore when switching Indian states, and state ambient tints.
    /// Lives on an always-active GameObject while controlling an initially hidden overlay root.
    /// </summary>
    public class StateTransitionDirector : MonoBehaviour
    {
        public static StateTransitionDirector Instance { get; private set; }

        [Header("Overlay UI")]
        [SerializeField] private GameObject _overlayRoot;
        [SerializeField] private CanvasGroup _overlayGroup;
        [SerializeField] private TMP_Text _headerTitleText;
        [SerializeField] private TMP_Text _subtitleText;
        [SerializeField] private RectTransform _fromPinRect;
        [SerializeField] private UnityEngine.UI.Image _fromPinDot;
        [SerializeField] private TMP_Text _fromPinLabel;
        [SerializeField] private RectTransform _toPinRect;
        [SerializeField] private UnityEngine.UI.Image _toPinDot;
        [SerializeField] private TMP_Text _toPinLabel;
        [SerializeField] private RectTransform _progressFillRect;
        [SerializeField] private TMP_Text _rewardsBodyText;
        [SerializeField] private GameObject _buttonsRow;
        [SerializeField] private UnityEngine.UI.Button _travelButton;
        [SerializeField] private TMP_Text _travelButtonLabel;
        [SerializeField] private UnityEngine.UI.Button _stayButton;

        [Header("Scene World Sync")]
        [SerializeField] private CameraController _cameraController;
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private StageManager _stageManager;
        [SerializeField] private FactoryStarterController _starterController;
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private BotFleetController _botFleet;
        [SerializeField] private IncomingTruckController _incomingTruck;
        [SerializeField] private ExportDeliveryTruck _exportTruck;
        [SerializeField] private HUDController _hud;
        [SerializeField] private CityPanel _cityPanel;

        private string _pendingTargetStateId;
        private bool _isTransitioning;
        private Color _baseCamBgColor;
        private bool _capturedCamBg;
        private Coroutine _transitionCoroutine;

        public bool IsTransitioning => _isTransitioning;
        public bool IsOverlayVisible => _overlayRoot != null && _overlayRoot.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_worldCamera != null)
            {
                _baseCamBgColor = _worldCamera.backgroundColor;
                _capturedCamBg = true;
            }

            if (_travelButton != null) _travelButton.onClick.AddListener(HandleTravelClicked);
            if (_stayButton != null) _stayButton.onClick.AddListener(CloseOverlay);
            if (_overlayRoot != null) _overlayRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.OnStateCompleted += HandleStateCompleted;
            EventBus.OnStateChanged += HandleStateChanged;
            EventBus.OnNewGamePlusStarted += HandleNewGamePlusStarted;
        }

        private void OnDisable()
        {
            EventBus.OnStateCompleted -= HandleStateCompleted;
            EventBus.OnStateChanged -= HandleStateChanged;
            EventBus.OnNewGamePlusStarted -= HandleNewGamePlusStarted;
        }

        private void Start()
        {
            ApplyStateVisualAccent(StateProgressionManager.Instance?.GetCurrentState());
        }

        /// <summary>
        /// Opens the State Complete celebration modal prompting travel to the newly unlocked state.
        /// </summary>
        public void ShowCompletionCelebration(string completedStateId, string unlockedNextStateId)
        {
            var spm = StateProgressionManager.Instance;
            if (spm == null || _overlayRoot == null) return;

            var compState = spm.GetState(completedStateId);
            var nextState = !string.IsNullOrEmpty(unlockedNextStateId) ? spm.GetState(unlockedNextStateId) : spm.GetNextAvailableState();
            _pendingTargetStateId = nextState != null ? nextState.stateId : null;

            _hud?.CloseAllDrawersForTransition();
            UIManager.Instance?.CloseAllPopups();

            if (_overlayGroup != null)
            {
                _overlayGroup.alpha = 1f;
                _overlayGroup.blocksRaycasts = true;
                _overlayGroup.interactable = true;
            }
            if (_buttonsRow != null) _buttonsRow.SetActive(true);

            string compName = compState != null ? compState.displayName.ToUpperInvariant() : "STATE";
            if (_headerTitleText != null) _headerTitleText.text = $"{compName} COMPLETE!";
            if (_subtitleText != null) _subtitleText.text = "STATE TURNED GREEN - MASTERY EARNED!";

            PlacePin(_fromPinRect, _fromPinDot, _fromPinLabel, compState, IndiaMapBuilder.NodeCompleteColor);
            PlacePin(_toPinRect, _toPinDot, _toPinLabel, nextState, IndiaMapBuilder.NodeActiveColor);
            SetProgressFill(1f);

            string passiveStr = compState != null ? IndiaMapBuilder.FormatSmallCurrency(compState.passiveIncomePerSec) : "$0.50/s";
            if (_rewardsBodyText != null)
            {
                if (nextState != null)
                {
                    _rewardsBodyText.text =
                        $"<color=#4ADE80>+1 State Mastery (+5% All Income)</color>  •  " +
                        $"<color=#7DD3FC>Passive +{passiveStr}</color>\n" +
                        $"UNLOCKED: <color=#FFD166>{nextState.displayName.ToUpperInvariant()}</color> ({nextState.specialtyName})";
                }
                else
                {
                    _rewardsBodyText.text =
                        $"<color=#4ADE80>+1 State Mastery (+5% All Income)</color>  •  " +
                        $"<color=#4ADE80>ALL 36 STATES COMPLETE!</color>";
                }
            }

            if (_travelButton != null)
                _travelButton.gameObject.SetActive(nextState != null);
            if (_travelButtonLabel != null && nextState != null)
                _travelButtonLabel.text = $"TRAVEL TO {nextState.displayName.ToUpperInvariant()}";

            _overlayRoot.SetActive(true);

            if (FactoryVfxController.Instance != null && _worldCamera != null)
                FactoryVfxController.Instance.PlayStageCelebration(Vector3.zero);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("stage_unlock");
        }

        /// <summary>
        /// Plays the animated transition overlay and switches gameplay/3D factory cleanly into targetStateId.
        /// Set instant=true in automated tests to skip animation delay deterministically.
        /// </summary>
        public bool BeginTransitionToState(string targetStateId, bool instant = false)
        {
            var spm = StateProgressionManager.Instance;
            if (_isTransitioning || spm == null || string.IsNullOrEmpty(targetStateId))
                return false;

            var target = spm.GetState(targetStateId);
            if (target == null) return false;
            var current = spm.GetCurrentState();
            if (current != null && current.stateId == targetStateId)
            {
                CloseOverlay();
                return true;
            }

            if (instant || _overlayRoot == null)
                return ExecuteImmediateTransition(targetStateId);

            if (_transitionCoroutine != null)
                StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = StartCoroutine(TransitionRoutine(current, target));
            return true;
        }

        /// <summary>
        /// Executes the state switch and full 3D factory sync immediately on the current frame.
        /// </summary>
        public bool ExecuteImmediateTransition(string targetStateId)
        {
            var spm = StateProgressionManager.Instance;
            if (spm == null || !spm.TryTransitionToState(targetStateId))
                return false;

            var active = spm.GetCurrentState();
            SyncFactorySceneForState(active);
            CloseOverlay();

            if (active != null && _hud != null)
                _hud.ShowToast($"Now in {active.displayName} ({active.specialtyName})!", 2.5f);
            return true;
        }

        /// <summary>Rebuilds &amp; resyncs every 3D factory system, truck, bot fleet, and camera for the active SaveData state.</summary>
        public void SyncFactorySceneForState(IndianStateSO activeState)
        {
            ResolveSceneRefs();

            var gm = GameManager.Instance;
            int stage = gm != null && gm.Data != null ? gm.Data.currentStage : 1;
            int buildStep = gm != null && gm.Data != null ? gm.Data.starterBuildStep : 0;

            EconomyManager.Instance?.SyncFromSaveData();
            _conveyor?.ClearAllItems();
            _stageManager?.RefreshStageVisuals(false);
            _stageManager?.SyncAllStageMachines();
            _starterController?.ApplyProgressionState(false);

            if (buildStep == 0 && _starterController != null)
                _starterController.PlayTruckArrival();
            else
                _incomingTruck?.ResetFullLoad(false);

            _exportTruck?.ResetEmptyDocked(false);
            _botFleet?.RefreshFleet(null);

            if (_cameraController != null)
            {
                _cameraController.ApplyStageBounds(stage);
                _cameraController.ResetView(stage <= 2 ? 8.8f : (stage <= 5 ? 10.6f : 12.2f));
            }

            ApplyStateVisualAccent(activeState);
            _hud?.RefreshAll();
            _cityPanel?.RefreshAll();
        }

        public void CloseOverlay()
        {
            if (_overlayGroup != null)
            {
                _overlayGroup.blocksRaycasts = false;
                _overlayGroup.interactable = false;
            }
            if (_overlayRoot != null)
                _overlayRoot.SetActive(false);
            _isTransitioning = false;
        }

        private IEnumerator TransitionRoutine(IndianStateSO fromState, IndianStateSO toState)
        {
            _isTransitioning = true;
            _hud?.CloseAllDrawersForTransition();
            UIManager.Instance?.CloseAllPopups();
            ResolveSceneRefs();

            if (_buttonsRow != null) _buttonsRow.SetActive(false);
            if (_headerTitleText != null) _headerTitleText.text = $"TRAVELING TO {toState.displayName.ToUpperInvariant()}";
            if (_subtitleText != null) _subtitleText.text = $"{toState.specialtyName.ToUpperInvariant()}  •  {IndiaMapBuilder.GetTierLabel(toState.difficultyTier)}";
            if (_rewardsBodyText != null)
            {
                _rewardsBodyText.text =
                    $"COST: x{toState.costMultiplier:0.00}  •  INCOME: x{toState.incomeMultiplier:0.00}\n" +
                    $"SPECIALTY BONUS: +{toState.specialtyBonusPercent:F0}% EXPORT & ORDERS";
            }

            Color fromColor = fromState != null && StateProgressionManager.Instance.IsStateCompleted(fromState.stateId)
                ? IndiaMapBuilder.NodeCompleteColor
                : IndiaMapBuilder.NodeUnlockedColor;
            PlacePin(_fromPinRect, _fromPinDot, _fromPinLabel, fromState, fromColor);
            PlacePin(_toPinRect, _toPinDot, _toPinLabel, toState, IndiaMapBuilder.NodeActiveColor);
            SetProgressFill(0.05f);

            if (_overlayGroup != null)
            {
                _overlayGroup.alpha = 0f;
                _overlayGroup.blocksRaycasts = true;
                _overlayGroup.interactable = true;
            }
            _overlayRoot.SetActive(true);

            if (_cameraController != null)
                _cameraController.SetZoomImmediate(_cameraController.TargetOrthoSize + 2.2f);

            // Fade curtain in cleanly (0.45s)
            float t = 0f;
            const float fadeIn = 0.45f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / fadeIn);
                if (_overlayGroup != null) _overlayGroup.alpha = n;
                SetProgressFill(Mathf.Lerp(0.05f, 0.45f, n));
                yield return null;
            }

            // Switch SaveData & factory state behind curtain
            StateProgressionManager.Instance.TryTransitionToState(toState.stateId);
            SyncFactorySceneForState(toState);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("stage_unlock");

            // Travel progress hold (0.85s)
            t = 0f;
            const float travelHold = 0.85f;
            while (t < travelHold)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / travelHold);
                SetProgressFill(Mathf.Lerp(0.45f, 1.0f, n));
                yield return null;
            }

            if (FactoryVfxController.Instance != null)
                FactoryVfxController.Instance.PlayStageCelebration(Vector3.zero);

            // Fade curtain out into new factory (0.45s)
            t = 0f;
            const float fadeOut = 0.45f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                if (_overlayGroup != null) _overlayGroup.alpha = 1f - Mathf.Clamp01(t / fadeOut);
                yield return null;
            }

            CloseOverlay();
            _transitionCoroutine = null;
            if (_hud != null)
                _hud.ShowToast($"Welcome to {toState.displayName} - {toState.specialtyName}!", 2.5f);
        }

        private void HandleTravelClicked()
        {
            if (string.IsNullOrEmpty(_pendingTargetStateId))
            {
                CloseOverlay();
                return;
            }
            BeginTransitionToState(_pendingTargetStateId, false);
        }

        private void HandleStateCompleted(string completedId, string unlockedNextId)
        {
            var spm = StateProgressionManager.Instance;
            if (spm != null && spm.IsAllIndiaGreen())
                return;

            ShowCompletionCelebration(completedId, unlockedNextId);
        }

        private void HandleStateChanged(string newStateId)
        {
            if (!_isTransitioning)
                ApplyStateVisualAccent(StateProgressionManager.Instance?.GetState(newStateId));
        }

        private void HandleNewGamePlusStarted(int ngPlusLevel)
        {
            var active = StateProgressionManager.Instance?.GetCurrentState();
            SyncFactorySceneForState(active);
            CloseOverlay();
            if (_hud != null)
                _hud.ShowToast($"NEW GAME+ {ngPlusLevel} STARTED! 2x Difficulty & +{(int)(ngPlusLevel * 150)}% Rewards!", 3.0f);
        }

        private void ApplyStateVisualAccent(IndianStateSO state)
        {
            if (state == null) return;
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_worldCamera != null)
            {
                if (!_capturedCamBg)
                {
                    _baseCamBgColor = _worldCamera.backgroundColor;
                    _capturedCamBg = true;
                }
                _worldCamera.backgroundColor = Color.Lerp(_baseCamBgColor, state.stateColor, 0.14f);
            }
        }

        private void ResolveSceneRefs()
        {
            if (_cameraController == null) _cameraController = Object.FindAnyObjectByType<CameraController>(FindObjectsInactive.Include);
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_stageManager == null) _stageManager = Object.FindAnyObjectByType<StageManager>(FindObjectsInactive.Include);
            if (_starterController == null) _starterController = Object.FindAnyObjectByType<FactoryStarterController>(FindObjectsInactive.Include);
            if (_conveyor == null) _conveyor = Object.FindAnyObjectByType<ConveyorSystem>(FindObjectsInactive.Include);
            if (_botFleet == null) _botFleet = Object.FindAnyObjectByType<BotFleetController>(FindObjectsInactive.Include);
            if (_incomingTruck == null) _incomingTruck = Object.FindAnyObjectByType<IncomingTruckController>(FindObjectsInactive.Include);
            if (_exportTruck == null) _exportTruck = Object.FindAnyObjectByType<ExportDeliveryTruck>(FindObjectsInactive.Include);
            if (_hud == null) _hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (_cityPanel == null) _cityPanel = Object.FindAnyObjectByType<CityPanel>(FindObjectsInactive.Include);
        }

        private static void PlacePin(RectTransform pinRt, UnityEngine.UI.Image dot, TMP_Text lbl, IndianStateSO state, Color color)
        {
            if (pinRt == null) return;
            if (state == null)
            {
                pinRt.gameObject.SetActive(false);
                return;
            }

            pinRt.gameObject.SetActive(true);
            pinRt.anchorMin = state.mapPosition;
            pinRt.anchorMax = state.mapPosition;
            pinRt.anchoredPosition = Vector2.zero;
            if (dot != null) dot.color = color;
            if (lbl != null) lbl.text = IndiaMapBuilder.GetShortCode(state.stateId);
        }

        private void SetProgressFill(float ratio)
        {
            if (_progressFillRect == null) return;
            float maxX = Mathf.Lerp(0.04f, 0.985f, Mathf.Clamp01(ratio));
            _progressFillRect.anchorMin = new Vector2(0.015f, 0.14f);
            _progressFillRect.anchorMax = new Vector2(maxX, 0.86f);
            _progressFillRect.offsetMin = Vector2.zero;
            _progressFillRect.offsetMax = Vector2.zero;
        }
    }
}

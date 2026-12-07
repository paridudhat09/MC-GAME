using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.States;
using ScrapRecyclingFactoryTycoon.Utils;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Interactive 36-state India Map view with drag pan, pinch/scroll zoom,
    /// progressive green overlay, state list switcher, and StateDetailPopup integration.
    /// </summary>
    public class IndiaMapPanel : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        [Header("Summary & Controls")]
        [SerializeField] private TMP_Text _progressSummaryText;
        [SerializeField] private UnityEngine.UI.Button _mapModeButton;
        [SerializeField] private UnityEngine.UI.Image _mapModeBtnImage;
        [SerializeField] private UnityEngine.UI.Button _listModeButton;
        [SerializeField] private UnityEngine.UI.Image _listModeBtnImage;
        [SerializeField] private UnityEngine.UI.Button _zoomInButton;
        [SerializeField] private UnityEngine.UI.Button _zoomOutButton;
        [SerializeField] private UnityEngine.UI.Button _zoomResetButton;
        [SerializeField] private TMP_Text _zoomLabelText;
        [SerializeField] private UnityEngine.UI.Button _locateActiveButton;

        [Header("Map Viewport & Canvas")]
        [SerializeField] private GameObject _mapViewRoot;
        [SerializeField] private RectTransform _mapViewport;
        [SerializeField] private RectTransform _mapContent;
        [SerializeField] private UnityEngine.UI.Image _mapBaseImage;
        [SerializeField] private UnityEngine.UI.Image _mapGreenOverlayImage;
        [SerializeField] private Transform _nodesContainer;

        [Header("List View")]
        [SerializeField] private GameObject _listViewRoot;
        [SerializeField] private Transform _listContent;

        [Header("Detail Popup & Prefab Templates")]
        [SerializeField] private StateDetailPopup _detailPopup;
        [SerializeField] private StateMapNode _nodeTemplate;
        [SerializeField] private StateListRowView _listRowTemplate;

        [Header("Mode & Button Sprites")]
        [SerializeField] private Sprite _activeTabSprite;
        [SerializeField] private Sprite _inactiveTabSprite;
        [SerializeField] private Sprite _greenBtnSprite;
        [SerializeField] private Sprite _blueBtnSprite;
        [SerializeField] private Sprite _goldBtnSprite;
        [SerializeField] private Sprite _grayBtnSprite;

        [Header("M15 Trophies & Green India Finale")]
        [SerializeField] private TMP_Text _trophySummaryText;
        [SerializeField] private UnityEngine.UI.Image[] _trophyIcons;
        [SerializeField] private UnityEngine.UI.Image[] _trophySlotBgs;
        [SerializeField] private TMP_Text[] _trophySlotLabels;
        [SerializeField] private UnityEngine.UI.Button _finaleButton;
        [SerializeField] private GameObject _finaleLockedBadge;

        private const float MinZoom = 1.0f;
        private const float MaxZoom = 3.0f;

        private readonly List<StateMapNode> _nodes = new List<StateMapNode>();
        private readonly List<StateListRowView> _rows = new List<StateListRowView>();
        private float _currentZoom = 1.0f;
        private string _selectedStateId;
        private bool _isListView;
        private bool _built;
        private float _prevPinchDist = -1f;

        public event Action<string> OnReturnToFactoryRequested;
        public event Action<string> OnStateActionNotification;

        public int NodeCount => _nodes.Count;
        public int RowCount => _rows.Count;
        public float CurrentZoom => _currentZoom;
        public StateDetailPopup DetailPopup => _detailPopup;

        private void Awake()
        {
            if (_mapModeButton != null) _mapModeButton.onClick.AddListener(() => SetViewMode(false));
            if (_listModeButton != null) _listModeButton.onClick.AddListener(() => SetViewMode(true));
            if (_zoomInButton != null) _zoomInButton.onClick.AddListener(() => AdjustZoom(0.35f));
            if (_zoomOutButton != null) _zoomOutButton.onClick.AddListener(() => AdjustZoom(-0.35f));
            if (_zoomResetButton != null) _zoomResetButton.onClick.AddListener(ResetZoomAndPan);
            if (_locateActiveButton != null) _locateActiveButton.onClick.AddListener(FocusOnActiveState);
            if (_finaleButton != null)
                _finaleButton.onClick.AddListener(() => GreenIndiaCelebration.Instance?.ShowCelebration());
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            EventBus.OnTrophyEarned += OnTrophyChanged;
            EventBus.OnGreenIndiaCompleted += RefreshAll;
            EventBus.OnNewGamePlusStarted += OnNgPlusStarted;
            RefreshAll();
        }

        private void OnDisable()
        {
            _prevPinchDist = -1f;
            EventBus.OnTrophyEarned -= OnTrophyChanged;
            EventBus.OnGreenIndiaCompleted -= RefreshAll;
            EventBus.OnNewGamePlusStarted -= OnNgPlusStarted;
        }

        private void OnTrophyChanged(int _, string __) => RefreshAll();
        private void OnNgPlusStarted(int _) => RefreshAll();

        private void Update()
        {
            if (_isListView || _mapViewRoot == null || !_mapViewRoot.activeInHierarchy)
            {
                _prevPinchDist = -1f;
                return;
            }

            // Full Green India Finale glowing aura when all 36 states are complete (M15)
            if (_mapGreenOverlayImage != null && StateProgressionManager.Instance != null && StateProgressionManager.Instance.IsAllIndiaGreen())
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.8f);
                _mapGreenOverlayImage.color = Color.Lerp(
                    new Color(0.85f, 1.00f, 0.90f, 0.90f),
                    new Color(0.58f, 1.00f, 0.72f, 1.00f),
                    pulse);
            }

            // Pinch-to-zoom using Input System EnhancedTouch (no legacy Input API)
            var touches = Touch.activeTouches;
            if (touches.Count == 2)
            {
                float dist = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (_prevPinchDist > 0f && dist > 1f)
                {
                    float delta = (dist - _prevPinchDist) * 0.0045f;
                    SetZoom(_currentZoom + delta);
                }
                _prevPinchDist = dist;
            }
            else
            {
                _prevPinchDist = -1f;
            }
        }

        /// <summary>Rebuilds map pins/rows if needed and syncs visual status from StateProgressionManager.</summary>
        public void RefreshAll()
        {
            var spm = StateProgressionManager.Instance;
            if (spm == null) return;

            EnsurePopulated(spm.AllStates);

            int completed = spm.GetCompletedStateCount();
            int total = spm.TotalStateCount;
            double masteryBonus = (spm.GetStateMasteryMultiplier() - 1.0) * 100.0;
            double passive = spm.GetCompletedStatesPassiveIncome();
            var currentState = spm.GetCurrentState();
            string currentId = currentState != null ? currentState.stateId : StateProgressionManager.StarterStateId;

            if (_progressSummaryText != null)
            {
                _progressSummaryText.text =
                    $"STATES: <color=#4ADE80>{completed}/{total}</color>  •  " +
                    $"MASTERY: <color=#FFD166>+{masteryBonus:F0}%</color>  •  " +
                    $"PASSIVE: <color=#7DD3FC>+{IndiaMapBuilder.FormatSmallCurrency(passive)}</color>";
            }

            if (_mapGreenOverlayImage != null && total > 0)
            {
                float alpha = Mathf.Clamp01((float)completed / total);
                Color c = _mapGreenOverlayImage.color;
                c.a = alpha;
                _mapGreenOverlayImage.color = c;
            }

            var states = spm.AllStates;
            for (int i = 0; i < states.Count; i++)
            {
                var st = states[i];
                if (st == null) continue;

                var entry = spm.GetStateEntry(st.stateId);
                bool unlocked = spm.IsStateUnlocked(st.stateId) || st.stateId == currentId;
                bool isComp = spm.IsStateCompleted(st.stateId);
                bool isCurr = st.stateId == currentId;
                bool isSel = st.stateId == _selectedStateId;
                int highestStage = entry != null ? entry.highestStage : (unlocked ? 1 : 0);

                if (i < _nodes.Count && _nodes[i] != null)
                {
                    _nodes[i].gameObject.SetActive(true);
                    _nodes[i].Bind(st, unlocked, isComp, isCurr, isSel, HandleStateTapped);
                    _nodes[i].SetZoomCompensation(_currentZoom);
                }

                if (i < _rows.Count && _rows[i] != null)
                {
                    _rows[i].gameObject.SetActive(true);
                    _rows[i].Bind(st, highestStage, unlocked, isComp, isCurr,
                        _greenBtnSprite, _blueBtnSprite, _goldBtnSprite, _grayBtnSprite, HandleStateTapped);
                }
            }

            SetViewMode(_isListView);
            UpdateZoomLabel();
            RefreshTrophyBar(spm);
        }

        private void RefreshTrophyBar(StateProgressionManager spm)
        {
            var tm = TrophyManager.Instance;
            int[] reqs = { TrophyManager.BronzeThreshold, TrophyManager.SilverThreshold, TrophyManager.GoldThreshold, TrophyManager.DiamondThreshold };

            if (_trophyIcons != null)
            {
                for (int i = 0; i < _trophyIcons.Length && i < 4; i++)
                {
                    int tier = i + 1;
                    bool earned = tm != null ? tm.HasTrophy(tier) : (spm != null && spm.GetCompletedStateCount() >= reqs[i]);
                    if (_trophyIcons[i] != null)
                    {
                        Color col = TrophyManager.GetTrophyColor(tier);
                        _trophyIcons[i].color = earned ? col : new Color(0.32f, 0.37f, 0.44f, 0.55f);
                    }
                    if (_trophySlotBgs != null && i < _trophySlotBgs.Length && _trophySlotBgs[i] != null)
                    {
                        _trophySlotBgs[i].color = earned
                            ? new Color(0.14f, 0.32f, 0.24f, 0.96f)
                            : new Color(0.10f, 0.14f, 0.22f, 0.90f);
                    }
                    if (_trophySlotLabels != null && i < _trophySlotLabels.Length && _trophySlotLabels[i] != null)
                    {
                        _trophySlotLabels[i].text = $"{reqs[i]}\n{TrophyManager.GetTrophyShortBadge(tier)}";
                        _trophySlotLabels[i].color = earned ? Color.white : new Color(0.62f, 0.68f, 0.78f, 0.85f);
                    }
                }
            }

            if (_trophySummaryText != null)
            {
                int ng = spm != null ? spm.GetNewGamePlusLevel() : 0;
                string prefix = ng > 0 ? $"<color=#FFD166>NG+{ng}</color>  •  " : "";
                string milestone = tm != null ? tm.GetNextMilestoneText() : $"STATES: {spm?.GetCompletedStateCount() ?? 0}/36";
                _trophySummaryText.text = prefix + milestone;
            }

            bool allGreen = spm != null && spm.IsAllIndiaGreen();
            if (_finaleButton != null)
                _finaleButton.gameObject.SetActive(allGreen);
            if (_finaleLockedBadge != null)
                _finaleLockedBadge.SetActive(!allGreen);
        }

        /// <summary>Switches between interactive India Map mode and scrollable 36-State List mode.</summary>
        public void SetViewMode(bool listView)
        {
            if (_isListView != listView && _detailPopup != null)
                _detailPopup.Hide();

            _isListView = listView;
            if (_mapViewRoot != null) _mapViewRoot.SetActive(!listView);
            if (_listViewRoot != null) _listViewRoot.SetActive(listView);

            if (_mapModeBtnImage != null)
                _mapModeBtnImage.sprite = !listView ? _activeTabSprite : _inactiveTabSprite;
            if (_listModeBtnImage != null)
                _listModeBtnImage.sprite = listView ? _activeTabSprite : _inactiveTabSprite;

            if (_zoomInButton != null) _zoomInButton.gameObject.SetActive(!listView);
            if (_zoomOutButton != null) _zoomOutButton.gameObject.SetActive(!listView);
            if (_zoomResetButton != null) _zoomResetButton.gameObject.SetActive(!listView);
        }

        /// <summary>Centers map pan smoothly on the player's currently active state.</summary>
        public void FocusOnActiveState()
        {
            SetViewMode(false);
            var current = StateProgressionManager.Instance != null ? StateProgressionManager.Instance.GetCurrentState() : null;
            if (current == null || _mapContent == null || _mapViewport == null)
            {
                ResetZoomAndPan();
                return;
            }

            SetZoom(1.65f);
            Vector2 mapSize = _mapContent.rect.size;
            Vector2 offsetNorm = current.mapPosition - new Vector2(0.5f, 0.5f);
            _mapContent.anchoredPosition = -Vector2.Scale(offsetNorm, mapSize) * _currentZoom;
            ClampPanPosition();
            HandleStateTapped(current.stateId);
        }

        /// <summary>Resets map zoom to 1.0x centered cleanly inside the viewport.</summary>
        public void ResetZoomAndPan()
        {
            SetZoom(1.0f);
            if (_mapContent != null)
                _mapContent.anchoredPosition = Vector2.zero;
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isListView || _mapContent == null) return;
            if (Touch.activeTouches.Count >= 2) return;

            _mapContent.anchoredPosition += eventData.delta;
            ClampPanPosition();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_isListView || Mathf.Abs(eventData.scrollDelta.y) < 0.01f) return;
            AdjustZoom(eventData.scrollDelta.y * 0.15f);
        }

        /// <summary>Opens the detail popup for a state ID programmatically (used by UI and tests).</summary>
        public void HandleStateTapped(string stateId)
        {
            var spm = StateProgressionManager.Instance;
            if (spm == null) return;
            var state = spm.GetState(stateId);
            if (state == null) return;

            _selectedStateId = stateId;
            RefreshSelectionHighlights(spm);

            if (_detailPopup != null)
            {
                var entry = spm.GetStateEntry(stateId);
                var current = spm.GetCurrentState();
                bool isCurrent = current != null && current.stateId == stateId;
                bool unlocked = spm.IsStateUnlocked(stateId) || isCurrent;
                bool completed = spm.IsStateCompleted(stateId);
                int highestStage = entry != null ? entry.highestStage : (unlocked ? 1 : 0);

                _detailPopup.BindAndShow(state, highestStage, unlocked, completed, isCurrent, HandleDetailActionClicked);
            }
        }

        private void HandleDetailActionClicked(string stateId)
        {
            var spm = StateProgressionManager.Instance;
            if (spm == null) return;
            var state = spm.GetState(stateId);
            if (state == null) return;

            var current = spm.GetCurrentState();
            if (current != null && current.stateId == stateId)
            {
                _detailPopup?.Hide();
                OnReturnToFactoryRequested?.Invoke(stateId);
                return;
            }

            if (spm.IsStateUnlocked(stateId) || spm.IsStateCompleted(stateId))
            {
                _detailPopup?.Hide();
                OnReturnToFactoryRequested?.Invoke(stateId);
                if (StateTransitionDirector.Instance != null)
                    StateTransitionDirector.Instance.BeginTransitionToState(stateId);
                else
                    spm.TryTransitionToState(stateId);
                return;
            }

            OnStateActionNotification?.Invoke($"Finish State #{Mathf.Max(1, state.unlockOrder - 1)} first to unlock {state.displayName}!");
        }

        private void EnsurePopulated(IReadOnlyList<IndianStateSO> states)
        {
            if (_built && _nodes.Count == states.Count) return;

            // Clear any runtime duplicates before spawning
            if (_nodeTemplate != null && _nodesContainer != null)
            {
                _nodeTemplate.gameObject.SetActive(false);
                for (int i = _nodesContainer.childCount - 1; i >= 0; i--)
                {
                    Transform ch = _nodesContainer.GetChild(i);
                    if (ch != _nodeTemplate.transform)
                        Destroy(ch.gameObject);
                }
                _nodes.Clear();

                for (int i = 0; i < states.Count; i++)
                {
                    var node = Instantiate(_nodeTemplate, _nodesContainer);
                    node.name = $"Node_{states[i].stateId}";
                    node.gameObject.SetActive(true);
                    _nodes.Add(node);
                }
            }

            if (_listRowTemplate != null && _listContent != null)
            {
                _listRowTemplate.gameObject.SetActive(false);
                for (int i = _listContent.childCount - 1; i >= 0; i--)
                {
                    Transform ch = _listContent.GetChild(i);
                    if (ch != _listRowTemplate.transform)
                        Destroy(ch.gameObject);
                }
                _rows.Clear();

                for (int i = 0; i < states.Count; i++)
                {
                    var row = Instantiate(_listRowTemplate, _listContent);
                    row.name = $"Row_{states[i].unlockOrder:D2}_{states[i].stateId}";
                    row.gameObject.SetActive(true);
                    _rows.Add(row);
                }
            }

            _built = true;
        }

        private void RefreshSelectionHighlights(StateProgressionManager spm)
        {
            var current = spm.GetCurrentState();
            string currentId = current != null ? current.stateId : StateProgressionManager.StarterStateId;
            var states = spm.AllStates;

            for (int i = 0; i < _nodes.Count && i < states.Count; i++)
            {
                var st = states[i];
                if (_nodes[i] == null || st == null) continue;
                bool isCurr = st.stateId == currentId;
                _nodes[i].Bind(st, spm.IsStateUnlocked(st.stateId) || isCurr, spm.IsStateCompleted(st.stateId), isCurr, st.stateId == _selectedStateId, HandleStateTapped);
                _nodes[i].SetZoomCompensation(_currentZoom);
            }
        }

        private void AdjustZoom(float delta) => SetZoom(_currentZoom + delta);

        private void SetZoom(float target)
        {
            _currentZoom = Mathf.Clamp(target, MinZoom, MaxZoom);
            if (_mapContent != null)
                _mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);

            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i] != null)
                    _nodes[i].SetZoomCompensation(_currentZoom);
            }

            ClampPanPosition();
            UpdateZoomLabel();
        }

        private void ClampPanPosition()
        {
            if (_mapContent == null || _mapViewport == null) return;
            if (_currentZoom <= 1.02f)
            {
                _mapContent.anchoredPosition = Vector2.zero;
                return;
            }
            Vector2 vpSize = _mapViewport.rect.size;
            Vector2 mapSize = _mapContent.rect.size * _currentZoom;

            float maxX = Mathf.Max(0f, (mapSize.x - vpSize.x) * 0.5f + 48f);
            float maxY = Mathf.Max(0f, (mapSize.y - vpSize.y) * 0.5f + 48f);

            Vector2 pos = _mapContent.anchoredPosition;
            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, -maxY, maxY);
            _mapContent.anchoredPosition = pos;
        }

        private void UpdateZoomLabel()
        {
            if (_zoomLabelText != null)
                _zoomLabelText.text = $"{_currentZoom:0.0}x";
        }
    }
}

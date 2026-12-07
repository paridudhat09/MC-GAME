using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Screen 5 "Workers & Bots" drawer panel displaying Collector Bot, Loader Bot,
    /// Repair Drone, and Seller AI with live hire/upgrade reactivity and fleet summary.
    /// Keeps TopHudBar and BottomNavDock visible while GameState.Playing stays live.
    /// </summary>
    public class WorkersPanel : ScreenBase
    {
        [Header("Header & Summary")]
        [SerializeField] private UnityEngine.UI.Button _backButton;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Sprites & Prebuilt Worker Cards")]
        [SerializeField] private Sprite _upgradeGreenSprite;
        [SerializeField] private Sprite _hireGoldSprite;
        [SerializeField] private Sprite _actionDisabledSprite;
        [SerializeField] private Sprite[] _workerIcons;
        [SerializeField] private List<WorkerCardView> _cards = new List<WorkerCardView>();

        private bool _bound;

        public event Action OnCloseRequested;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null)
                _backButton.onClick.AddListener(RequestClose);
        }

        private void OnEnable()
        {
            EventBus.OnCoinsChanged += OnCoinsChanged;
            EventBus.OnWorkerUpgraded += OnWorkerUpgraded;
            EventBus.OnStageUnlocked += OnStageUnlocked;
            EventBus.OnStateChanged += OnStateChanged;
            EventBus.OnNewGamePlusStarted += OnNgChanged;
            FactoryStarterController.OnStarterProgressionChanged += RefreshAllCards;
        }

        private void OnDisable()
        {
            EventBus.OnCoinsChanged -= OnCoinsChanged;
            EventBus.OnWorkerUpgraded -= OnWorkerUpgraded;
            EventBus.OnStageUnlocked -= OnStageUnlocked;
            EventBus.OnStateChanged -= OnStateChanged;
            EventBus.OnNewGamePlusStarted -= OnNgChanged;
            FactoryStarterController.OnStarterProgressionChanged -= RefreshAllCards;
        }

        protected override void OnShown()
        {
            EnsureBound();
            RefreshAllCards();
        }

        public override bool OnBackPressed()
        {
            RequestClose();
            return true;
        }

        public void RefreshAllCards()
        {
            EnsureBound();

            var eco = EconomyManager.Instance;
            var gm = GameManager.Instance;
            if (eco == null || gm == null || gm.Data == null) return;

            int activeCount = 0;
            var workers = eco.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i] == null) continue;
                var entry = eco.GetWorkerEntry(workers[i].workerId);
                if (entry != null && entry.unlocked) activeCount++;
            }

            if (_summaryText != null)
            {
                double bonusPct = (eco.GetWorkerBonusMultiplier() - 1.0) * 100.0;
                _summaryText.text =
                    $"Active Bots: <color=#7DD3FC>{activeCount}/{workers.Count}</color>   •   Bot Income Bonus: <color=#4ADE80>+{bonusPct:F0}%</color>";
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] != null)
                    _cards[i].Refresh(_upgradeGreenSprite, _hireGoldSprite, _actionDisabledSprite);
            }
        }

        private void EnsureBound()
        {
            if (_bound || EconomyManager.Instance == null) return;

            var list = EconomyManager.Instance.Workers;
            for (int i = 0; i < _cards.Count && i < list.Count; i++)
            {
                if (_cards[i] == null || list[i] == null) continue;
                Sprite ic = _workerIcons != null && i < _workerIcons.Length ? _workerIcons[i] : null;
                _cards[i].Bind(list[i], ic, HandleWorkerActionRequested);
            }
            _bound = list.Count > 0;
        }

        private void HandleWorkerActionRequested(string workerId)
        {
            var eco = EconomyManager.Instance;
            if (eco == null) return;

            if (eco.TryHireOrUpgradeWorker(workerId))
                RefreshAllCards();
        }

        private void RequestClose()
        {
            if (OnCloseRequested != null)
                OnCloseRequested.Invoke();
            else
                Hide();
        }

        private void OnCoinsChanged(double _, double __) { if (IsVisible) RefreshAllCards(); }
        private void OnWorkerUpgraded(string _, int __) { if (IsVisible) RefreshAllCards(); }
        private void OnStageUnlocked(int _) { if (IsVisible) RefreshAllCards(); }
        private void OnStateChanged(string _) { if (IsVisible) RefreshAllCards(); }
        private void OnNgChanged(int _) { if (IsVisible) RefreshAllCards(); }
    }
}

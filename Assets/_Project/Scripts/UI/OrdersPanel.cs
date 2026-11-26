using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Screen 6 "Buyer Orders" drawer panel displaying 3 live timed buyer contracts with
    /// Coins + Gems rewards and reactive updates while GameState.Playing continues live.
    /// </summary>
    public class OrdersPanel : ScreenBase
    {
        [Header("Header & Summary")]
        [SerializeField] private UnityEngine.UI.Button _backButton;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Sprites & Prebuilt Order Cards")]
        [SerializeField] private Sprite _readyGoldSprite;
        [SerializeField] private Sprite _disabledSprite;
        [SerializeField] private Sprite _greenFillSprite;
        [SerializeField] private Sprite _blueFillSprite;

        [SerializeField] private Sprite _iconRaw;
        [SerializeField] private Sprite _iconSorted;
        [SerializeField] private Sprite _iconCrates;
        [SerializeField] private Sprite _iconIngots;
        [SerializeField] private Sprite _iconPellets;
        [SerializeField] private Sprite _iconEco;
        [SerializeField] private List<OrderCardView> _cards = new List<OrderCardView>();

        public event Action OnCloseRequested;

        protected override void Awake()
        {
            base.Awake();
            if (_backButton != null)
                _backButton.onClick.AddListener(RequestClose);
        }

        private void OnEnable()
        {
            OrderManager.OnOrdersUpdated += HandleOrdersUpdated;
            EventBus.OnOrderCompleted += OnOrderCompletedHandler;
        }

        private void OnDisable()
        {
            OrderManager.OnOrdersUpdated -= HandleOrdersUpdated;
            EventBus.OnOrderCompleted -= OnOrderCompletedHandler;
        }

        protected override void OnShown()
        {
            RefreshAllOrders();
        }

        public override bool OnBackPressed()
        {
            RequestClose();
            return true;
        }

        public void RefreshAllOrders()
        {
            var om = OrderManager.Instance;
            var gm = GameManager.Instance;
            if (om == null || gm == null || gm.Data == null) return;

            om.EnsureActiveOrders();
            var orders = om.ActiveOrders;
            if (orders == null) return;

            if (_summaryText != null)
            {
                _summaryText.text =
                    $"Contracts: <color=#7DD3FC>{orders.Count}</color>   •   Completed: <color=#4ADE80>{gm.Data.totalOrdersCompleted}</color>   •   Streak: <color=#FFD166>{gm.Data.orderStreak}</color>";
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] == null) continue;
                if (i < orders.Count && orders[i] != null)
                {
                    _cards[i].gameObject.SetActive(true);
                    Sprite ic = ResolveResourceIcon(orders[i].resourceType);
                    _cards[i].BindAndRefresh(orders[i], ic, _readyGoldSprite, _disabledSprite,
                        _greenFillSprite, _blueFillSprite, HandleCollectClicked);
                }
                else
                {
                    _cards[i].gameObject.SetActive(false);
                }
            }
        }

        private Sprite ResolveResourceIcon(string typeKey)
        {
            return typeKey switch
            {
                "raw" => _iconRaw,
                "sorted" => _iconPellets,
                "crates" => _iconCrates,
                "ingots" => _iconIngots,
                "pellets" => _iconPellets,
                "eco" => _iconEco,
                _ => _iconPellets
            };
        }

        private void HandleCollectClicked(string orderId)
        {
            if (OrderManager.Instance != null && OrderManager.Instance.TryCollectOrder(orderId))
                RefreshAllOrders();
        }

        private void RequestClose()
        {
            if (OnCloseRequested != null)
                OnCloseRequested.Invoke();
            else
                Hide();
        }

        private void HandleOrdersUpdated() { if (IsVisible) RefreshAllOrders(); }
        private void OnOrderCompletedHandler(string _, double __, int ___) { if (IsVisible) RefreshAllOrders(); }
    }
}

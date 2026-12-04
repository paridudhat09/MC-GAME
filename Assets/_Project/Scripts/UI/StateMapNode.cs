using System;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.States;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Clickable Indian state pin displayed on the interactive India Map.
    /// Reflects Locked / Unlocked / Active / Completed visual states, selection ring,
    /// subtle active pulse, and zoom compensation.
    /// </summary>
    public class StateMapNode : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private UnityEngine.UI.Image _ringImage;
        [SerializeField] private UnityEngine.UI.Image _fillImage;
        [SerializeField] private TMP_Text _codeText;
        [SerializeField] private TMP_Text _nameTagText;
        [SerializeField] private UnityEngine.UI.Image _checkBadge;

        private string _stateId;
        private Action<string> _onSelected;
        private bool _shouldPulse;
        private bool _isCurrent;
        private float _zoomScale = 1f;

        public string StateId => _stateId;

        private void Awake()
        {
            if (_button != null)
                _button.onClick.AddListener(HandleClick);
        }

        private void Update()
        {
            if (!_shouldPulse) return;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.12f;
            if (_ringImage != null)
                _ringImage.transform.localScale = new Vector3(pulse, pulse, 1f);
        }

        /// <summary>
        /// Binds state metadata, status flags, and tap callback to this map pin.
        /// </summary>
        public void Bind(IndianStateSO state, bool unlocked, bool completed, bool isCurrent, bool isSelected, Action<string> onSelected)
        {
            if (state == null) return;

            _stateId = state.stateId;
            _onSelected = onSelected;
            _isCurrent = isCurrent;
            _shouldPulse = isCurrent || isSelected;

            var rt = transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = state.mapPosition;
                rt.anchorMax = state.mapPosition;
                rt.anchoredPosition = Vector2.zero;
            }

            if (_codeText != null)
                _codeText.text = IndiaMapBuilder.GetShortCode(state.stateId);

            if (_nameTagText != null)
                _nameTagText.text = state.displayName.ToUpperInvariant();

            Color pinColor = ResolveStatusColor(unlocked, completed, isCurrent);
            if (_fillImage != null)
                _fillImage.color = pinColor;

            if (_ringImage != null)
            {
                _ringImage.gameObject.SetActive(isCurrent || isSelected || completed);
                _ringImage.transform.localScale = Vector3.one;
                if (isSelected)
                    _ringImage.color = Color.white;
                else if (isCurrent)
                    _ringImage.color = new Color(0.50f, 0.90f, 1f, 0.95f);
                else
                    _ringImage.color = new Color(0.55f, 1f, 0.70f, 0.75f);
            }

            if (_checkBadge != null)
                _checkBadge.gameObject.SetActive(completed);

            if (_codeText != null)
                _codeText.color = unlocked || completed || isCurrent ? Color.white : new Color(0.85f, 0.90f, 0.96f, 0.85f);

            ApplyZoomVisuals();
        }

        /// <summary>
        /// Adjusts pin scale and compact state name visibility based on map zoom factor.
        /// </summary>
        public void SetZoomCompensation(float currentZoom)
        {
            _zoomScale = Mathf.Lerp(1f, 0.58f, Mathf.Clamp01((currentZoom - 1f) / 2f));
            ApplyZoomVisuals();
        }

        private void ApplyZoomVisuals()
        {
            transform.localScale = new Vector3(_zoomScale, _zoomScale, 1f);
            if (_nameTagText != null)
                _nameTagText.gameObject.SetActive(_isCurrent || _zoomScale <= 0.82f);
        }

        private static Color ResolveStatusColor(bool unlocked, bool completed, bool isCurrent)
        {
            if (completed) return IndiaMapBuilder.NodeCompleteColor;
            if (isCurrent) return IndiaMapBuilder.NodeActiveColor;
            if (unlocked) return IndiaMapBuilder.NodeUnlockedColor;
            return IndiaMapBuilder.NodeLockedColor;
        }

        private void HandleClick()
        {
            if (!string.IsNullOrEmpty(_stateId))
                _onSelected?.Invoke(_stateId);
        }
    }
}

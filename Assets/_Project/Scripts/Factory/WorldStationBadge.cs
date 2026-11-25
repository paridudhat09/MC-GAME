using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Interactive world-space station pill badge displaying station label, queue count,
    /// and live cooldown/processing progress bar above Truck, Machines, and Sell Dock.
    /// </summary>
    public class WorldStationBadge : MonoBehaviour
    {
        [SerializeField] private TMP_Text _labelText;
        [SerializeField] private RectTransform _fillRect;
        [SerializeField] private Image _fillImage;
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private GameObject _barTrackObj;

        private Action _onClicked;

        private void Awake()
        {
            if (_button != null)
                _button.onClick.AddListener(HandleClicked);
        }

        public void SetClickHandler(Action onClicked)
        {
            _onClicked = onClicked;
        }

        public void SetDisplay(string text, float progress01, bool showBar, Color barColor)
        {
            if (_labelText != null)
                _labelText.text = text;

            if (_barTrackObj != null && _barTrackObj.activeSelf != showBar)
                _barTrackObj.SetActive(showBar);

            if (showBar && _fillRect != null)
            {
                float clamped = Mathf.Clamp01(progress01);
                float maxX = Mathf.Lerp(0.03f, 0.97f, clamped);
                _fillRect.anchorMin = new Vector2(0.02f, 0.14f);
                _fillRect.anchorMax = new Vector2(maxX, 0.86f);
                _fillRect.offsetMin = Vector2.zero;
                _fillRect.offsetMax = Vector2.zero;

                if (_fillImage != null)
                    _fillImage.color = barColor;
            }
        }

        private void HandleClicked()
        {
            _onClicked?.Invoke();
        }
    }
}

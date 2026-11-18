using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Controls the Splash screen loading bar with smooth lerp animation,
    /// crisp 9-sliced fill scaling, percentage label, and rotating eco tips.
    /// </summary>
    public class LoadingBarUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UnityEngine.UI.Image _fillImage;
        [SerializeField] private TMP_Text _percentText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _tipText;

        [Header("Behavior")]
        [SerializeField] private float _fillLerpSpeed = 6f;
        [SerializeField] private float _tipCycleSeconds = 1.6f;

        private static readonly string[] Tips =
        {
            "TIP: Recycle more scrap to earn more coins!",
            "TIP: Upgrade machines to clear belt bottlenecks!",
            "TIP: Complete Buyer Orders for bonus Gems!",
            "TIP: Higher Green Score transforms the city!",
            "TIP: Eco Rebirth grants permanent Green Points!"
        };

        private float _targetProgress;
        private float _displayedProgress;
        private float _tipTimer;
        private int _tipIndex;

        public float DisplayedProgress => _displayedProgress;

        private void OnEnable()
        {
            _tipIndex = Random.Range(0, Tips.Length);
            ApplyTip();
            SetProgressImmediate(0f, "LOADING...");
        }

        private void Update()
        {
            if (!Mathf.Approximately(_displayedProgress, _targetProgress))
            {
                _displayedProgress = Mathf.MoveTowards(_displayedProgress, _targetProgress, Time.unscaledDeltaTime * (_fillLerpSpeed * 0.25f));
                ApplyVisual(_displayedProgress);
            }

            _tipTimer += Time.unscaledDeltaTime;
            if (_tipTimer >= _tipCycleSeconds)
            {
                _tipTimer = 0f;
                _tipIndex = (_tipIndex + 1) % Tips.Length;
                ApplyTip();
            }
        }

        /// <summary>
        /// Sets the target loading progress (0..1) and optional status message.
        /// </summary>
        public void SetProgress(float normalizedProgress, string statusMessage = null)
        {
            _targetProgress = Mathf.Clamp01(normalizedProgress);
            if (!string.IsNullOrEmpty(statusMessage) && _statusText != null)
                _statusText.text = statusMessage;
        }

        /// <summary>
        /// Immediately snaps the loading bar to a given progress value (useful for tests/previews).
        /// </summary>
        public void SetProgressImmediate(float normalizedProgress, string statusMessage = null)
        {
            _targetProgress = Mathf.Clamp01(normalizedProgress);
            _displayedProgress = _targetProgress;
            ApplyVisual(_displayedProgress);
            if (!string.IsNullOrEmpty(statusMessage) && _statusText != null)
                _statusText.text = statusMessage;
        }

        private void ApplyVisual(float p01)
        {
            if (_fillImage != null)
            {
                _fillImage.enabled = p01 > 0.005f;
                var rt = _fillImage.rectTransform;
                float maxX = Mathf.Lerp(0.05f, 0.985f, p01);
                rt.anchorMin = new Vector2(0.015f, 0.14f);
                rt.anchorMax = new Vector2(maxX, 0.86f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            if (_percentText != null)
                _percentText.text = $"{Mathf.RoundToInt(p01 * 100f)}%";
        }

        private void ApplyTip()
        {
            if (_tipText != null)
                _tipText.text = Tips[_tipIndex];
        }
    }
}

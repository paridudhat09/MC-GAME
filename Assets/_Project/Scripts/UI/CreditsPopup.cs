using UnityEngine;
using UnityEngine.UI;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Scrollable Credits popup displaying studio, design, and tech attributions.
    /// </summary>
    public class CreditsPopup : ScreenBase
    {
        [SerializeField] private UnityEngine.UI.Button _closeButton;
        [SerializeField] private ScrollRect _scrollRect;

        protected override void Awake()
        {
            base.Awake();
            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => UIManager.Instance?.PopPopup());
        }

        protected override void OnShown()
        {
            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = 1f;
        }
    }
}

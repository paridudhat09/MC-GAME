using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Base class for all UI screens and stackable modal popups.
    /// </summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        [Header("Screen Base")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private bool _closeOnBackButton = true;

        /// <summary>
        /// True while the screen or popup is currently visible.
        /// </summary>
        public bool IsVisible => gameObject.activeSelf;

        /// <summary>
        /// Whether Android Back / Escape closes this popup automatically.
        /// </summary>
        public bool CloseOnBackButton => _closeOnBackButton;

        protected virtual void Awake()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// Opens the screen or popup and invokes lifecycle hooks.
        /// </summary>
        public virtual void Show()
        {
            gameObject.SetActive(true);
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }
            OnShown();
        }

        /// <summary>
        /// Hides the screen or popup and invokes lifecycle hooks.
        /// </summary>
        public virtual void Hide()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
            OnHidden();
        }

        /// <summary>
        /// Called when Android Back / Escape is pressed while this screen is on top.
        /// Return true if handled internally.
        /// </summary>
        public virtual bool OnBackPressed()
        {
            if (!_closeOnBackButton) return false;
            Hide();
            return true;
        }

        protected virtual void OnShown() { }
        protected virtual void OnHidden() { }
    }
}

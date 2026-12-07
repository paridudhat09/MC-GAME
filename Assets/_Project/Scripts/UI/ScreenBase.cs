using System.Collections;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Base class for all UI screens and stackable modal popups with smooth ease-out transitions.
    /// </summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        [Header("Screen Base")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private bool _closeOnBackButton = true;
        [SerializeField] private bool _animateOnShow = true;

        private Coroutine _openAnimCoroutine;
        private Transform _animTarget;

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
            var win = transform.Find("Window");
            _animTarget = win != null ? win : transform;
        }

        /// <summary>
        /// Opens the screen or popup cleanly and plays a smooth subtle pop-in animation.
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
            if (_animTarget != null)
                _animTarget.localScale = Vector3.one;

            if (_openAnimCoroutine != null)
            {
                StopCoroutine(_openAnimCoroutine);
                _openAnimCoroutine = null;
            }

            if (Application.isPlaying && _animateOnShow && !(this is HUDController) && !(this is MainMenuUI))
                _openAnimCoroutine = StartCoroutine(AnimateOpenRoutine());

            OnShown();
        }

        /// <summary>
        /// Hides the screen or popup and invokes lifecycle hooks.
        /// </summary>
        public virtual void Hide()
        {
            if (_openAnimCoroutine != null)
            {
                StopCoroutine(_openAnimCoroutine);
                _openAnimCoroutine = null;
            }
            if (_animTarget != null)
                _animTarget.localScale = Vector3.one;
            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
            OnHidden();
        }

        private IEnumerator AnimateOpenRoutine()
        {
            bool isModalWindow = _animTarget != transform;
            float startScale = isModalWindow ? 0.94f : 0.982f;
            float elapsed = 0f;
            const float duration = 0.15f;

            while (elapsed < duration && gameObject.activeInHierarchy)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                if (_canvasGroup != null)
                    _canvasGroup.alpha = Mathf.Lerp(0.92f, 1f, ease);
                if (_animTarget != null)
                {
                    float s = Mathf.Lerp(startScale, 1f, ease);
                    _animTarget.localScale = new Vector3(s, s, 1f);
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_animTarget != null) _animTarget.localScale = Vector3.one;
            _openAnimCoroutine = null;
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

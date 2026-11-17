using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Persistent stack-based UI navigation and popup manager with Android Back button handling.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private ScreenBase _activePrimaryScreen;
        private readonly Stack<ScreenBase> _popupStack = new Stack<ScreenBase>();

        /// <summary>
        /// Number of modal popups currently open on the stack.
        /// </summary>
        public int PopupCount => _popupStack.Count;

        /// <summary>
        /// Currently active full-screen panel (if any).
        /// </summary>
        public ScreenBase ActivePrimaryScreen => _activePrimaryScreen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackNavigation();
            }
        }

        /// <summary>
        /// Replaces the active primary screen and closes any stacked popups.
        /// </summary>
        public void ShowPrimaryScreen(ScreenBase screen)
        {
            if (screen == null) return;
            CloseAllPopups();

            if (_activePrimaryScreen != null && _activePrimaryScreen != screen)
                _activePrimaryScreen.Hide();

            _activePrimaryScreen = screen;
            _activePrimaryScreen.Show();
        }

        /// <summary>
        /// Pushes a modal popup onto the UI stack and updates GameState if playing.
        /// </summary>
        public void PushPopup(ScreenBase popup)
        {
            if (popup == null) return;
            if (_popupStack.Contains(popup)) return;

            _popupStack.Push(popup);
            popup.Show();

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                GameManager.Instance.SetState(GameState.Popup);
        }

        /// <summary>
        /// Closes and removes the top popup from the stack.
        /// </summary>
        public bool PopPopup()
        {
            while (_popupStack.Count > 0)
            {
                ScreenBase top = _popupStack.Pop();
                if (top != null)
                {
                    top.Hide();
                    RestorePlayStateIfEmpty();
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Closes every open popup on the stack.
        /// </summary>
        public void CloseAllPopups()
        {
            while (_popupStack.Count > 0)
            {
                ScreenBase top = _popupStack.Pop();
                if (top != null) top.Hide();
            }
            RestorePlayStateIfEmpty();
        }

        /// <summary>
        /// Processes Android Back / Escape navigation against the popup stack or primary screen.
        /// </summary>
        public void HandleBackNavigation()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayClick();

            if (_popupStack.Count > 0)
            {
                ScreenBase top = _popupStack.Peek();
                if (top != null && top.CloseOnBackButton)
                {
                    _popupStack.Pop();
                    top.OnBackPressed();
                    RestorePlayStateIfEmpty();
                }
                return;
            }

            if (_activePrimaryScreen != null && _activePrimaryScreen.OnBackPressed())
                return;

            EventBus.RaiseQuitRequested();
        }

        /// <summary>
        /// Clears scene-bound screen references when transitioning scenes.
        /// </summary>
        public void ClearSceneReferences()
        {
            _popupStack.Clear();
            _activePrimaryScreen = null;
        }

        private void RestorePlayStateIfEmpty()
        {
            if (_popupStack.Count == 0 && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Popup)
                GameManager.Instance.SetState(GameState.Playing);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Confirmation popup shown when pressing Android Back on the Main Menu.
    /// </summary>
    public class QuitConfirmPopup : ScreenBase
    {
        [SerializeField] private UnityEngine.UI.Button _yesQuitButton;
        [SerializeField] private UnityEngine.UI.Button _noStayButton;

        protected override void Awake()
        {
            base.Awake();
            if (_yesQuitButton != null)
                _yesQuitButton.onClick.AddListener(ConfirmQuit);

            if (_noStayButton != null)
                _noStayButton.onClick.AddListener(() => UIManager.Instance?.PopPopup());
        }

        private void ConfirmQuit()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.SaveNow();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

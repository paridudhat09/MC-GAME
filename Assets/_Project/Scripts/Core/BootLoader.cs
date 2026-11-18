using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ScrapRecyclingFactoryTycoon.UI;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Handles Boot scene startup sequence: Localization -> Save verification -> non-blocking SDK init ->
    /// asset preload -> minimum 2s splash display -> fade transition into MainMenu.
    /// </summary>
    public class BootLoader : MonoBehaviour
    {
        [Header("Splash UI")]
        [SerializeField] private LoadingBarUI _loadingBar;
        [SerializeField] private string _nextSceneName = "MainMenu";
        [SerializeField] private float _minimumDisplaySeconds = 2.0f;
        [SerializeField] private float _sdkInitTimeoutSeconds = 5.0f;
        [SerializeField] private bool _autoStartOnStart = true;

        private bool _hasStarted;

        private void Start()
        {
            if (_autoStartOnStart)
                BeginBootSequence();
        }

        /// <summary>
        /// Starts the asynchronous boot initialization sequence.
        /// </summary>
        public void BeginBootSequence()
        {
            if (_hasStarted) return;
            _hasStarted = true;
            StartCoroutine(BootRoutine());
        }

        private IEnumerator BootRoutine()
        {
            float startTime = Time.unscaledTime;

            if (GameManager.Instance != null)
                GameManager.Instance.SetState(GameState.Boot);

            // Step 1 (0 - 20%): Localization & Device Settings
            SetStep(0.10f, "LOADING SETTINGS...");
            yield return null;
            if (GameManager.Instance != null)
                GameManager.Instance.ApplyDeviceSettings();
            SetStep(0.20f, "LOADING LANGUAGE...");
            yield return new WaitForSecondsRealtime(0.20f);

            // Step 2 (20 - 50%): SaveSystem Load & Backup Check
            SetStep(0.35f, "LOADING SAVE DATA...");
            if (GameManager.Instance != null && GameManager.Instance.Data == null)
                SaveSystem.Load();
            yield return new WaitForSecondsRealtime(0.25f);
            SetStep(0.50f, SaveSystem.ClockTamperDetected ? "TIME CHECK COMPLETE" : "LOADING FACTORY...");

            // Step 3 (50 - 80%): Non-blocking Services / SDK Init (Analytics, Ads, Remote Config, Auth)
            SetStep(0.65f, "CONNECTING SERVICES...");
            float sdkWait = 0f;
            while (sdkWait < Mathf.Min(0.45f, _sdkInitTimeoutSeconds))
            {
                sdkWait += Time.unscaledDeltaTime;
                if (Application.internetReachability == NetworkReachability.NotReachable)
                    break; // Offline mode immediately allowed
                yield return null;
            }
            SetStep(0.80f, "PREPARING ASSETS...");

            // Step 4 (80 - 100%): Preload & Ensure minimum 2.0s splash visibility
            float elapsed = Time.unscaledTime - startTime;
            while (elapsed < _minimumDisplaySeconds)
            {
                elapsed = Time.unscaledTime - startTime;
                float t = Mathf.Clamp01(elapsed / _minimumDisplaySeconds);
                SetStep(Mathf.Lerp(0.80f, 0.98f, t), "LOADING...");
                yield return null;
            }

            SetStep(1.0f, "READY!");
            yield return new WaitForSecondsRealtime(0.15f);

            if (SceneFader.Instance != null)
                SceneFader.Instance.TransitionToScene(_nextSceneName, 0.35f);
            else
                SceneManager.LoadSceneAsync(_nextSceneName);
        }

        private void SetStep(float progress, string label)
        {
            if (_loadingBar != null)
                _loadingBar.SetProgress(progress, label);
        }
    }
}

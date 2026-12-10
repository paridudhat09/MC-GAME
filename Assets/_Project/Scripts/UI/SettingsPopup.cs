using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Full Settings popup persisting audio sliders/toggles, vibration, language,
    /// graphics quality, target FPS, notifications, cloud save, and policy actions.
    /// </summary>
    public class SettingsPopup : ScreenBase
    {
        [Header("Audio & Haptics")]
        [SerializeField] private UnityEngine.UI.Slider _musicSlider;
        [SerializeField] private UnityEngine.UI.Button _musicToggleBtn;
        [SerializeField] private TMP_Text _musicToggleLabel;
        [SerializeField] private UnityEngine.UI.Slider _sfxSlider;
        [SerializeField] private UnityEngine.UI.Button _sfxToggleBtn;
        [SerializeField] private TMP_Text _sfxToggleLabel;
        [SerializeField] private UnityEngine.UI.Button _vibrationBtn;
        [SerializeField] private TMP_Text _vibrationLabel;

        [Header("Gameplay & Graphics")]
        [SerializeField] private UnityEngine.UI.Button _languageBtn;
        [SerializeField] private TMP_Text _languageLabel;
        [SerializeField] private UnityEngine.UI.Button _qualityBtn;
        [SerializeField] private TMP_Text _qualityLabel;
        [SerializeField] private UnityEngine.UI.Button _fpsBtn;
        [SerializeField] private TMP_Text _fpsLabel;
        [SerializeField] private UnityEngine.UI.Button _notificationsBtn;
        [SerializeField] private TMP_Text _notificationsLabel;

        [Header("Account & Support")]
        [SerializeField] private UnityEngine.UI.Button _cloudSaveBtn;
        [SerializeField] private TMP_Text _cloudStatusText;
        [SerializeField] private UnityEngine.UI.Button _restoreBtn;
        [SerializeField] private UnityEngine.UI.Button _developerBtn;
        [SerializeField] private UnityEngine.UI.Button _mainMenuBtn;
        [SerializeField] private UnityEngine.UI.Button _privacyBtn;
        [SerializeField] private UnityEngine.UI.Button _termsBtn;
        [SerializeField] private UnityEngine.UI.Button _closeBtn;
        [SerializeField] private TMP_Text _versionLabel;

        [Header("Sub-Overlays (How To Play & Developer)")]
        [SerializeField] private GameObject _howToPlayOverlay;
        [SerializeField] private UnityEngine.UI.Button _howToPlayCloseBtn;
        [SerializeField] private UnityEngine.UI.Button _howToPlayTourBtn;
        [SerializeField] private GameObject _developerOverlay;
        [SerializeField] private UnityEngine.UI.Button _developerCloseBtn;

        [SerializeField] private string _privacyUrl = "https://docs.google.com/document/d/1IYYbt4n2Xg1VN_yli_MUY_VrlpPH7Qzqsz7wo040Jns/edit?usp=sharing";
        [SerializeField] private string _termsUrl = "https://docs.google.com/document/d/1bteVHe3ejpTtKnA-sN7rn8sLnGur5Msw_ZTshmbN7SA/edit?usp=sharing";

        private static readonly string[] QualityNames = { "LOW", "MED", "HIGH" };

        protected override void Awake()
        {
            base.Awake();

            if (_musicSlider != null) _musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

            if (_musicToggleBtn != null) _musicToggleBtn.onClick.AddListener(ToggleMusic);
            if (_sfxToggleBtn != null) _sfxToggleBtn.onClick.AddListener(ToggleSfx);
            if (_vibrationBtn != null) _vibrationBtn.onClick.AddListener(ToggleVibration);
            if (_languageBtn != null) _languageBtn.onClick.AddListener(CycleLanguage);
            if (_qualityBtn != null) _qualityBtn.onClick.AddListener(CycleQuality);
            if (_fpsBtn != null) _fpsBtn.onClick.AddListener(ToggleFps);
            if (_notificationsBtn != null) _notificationsBtn.onClick.AddListener(ToggleNotifications);

            if (_cloudSaveBtn != null) _cloudSaveBtn.onClick.AddListener(TriggerCloudSync);
            if (_restoreBtn != null) _restoreBtn.onClick.AddListener(OpenHowToPlay);
            if (_developerBtn != null) _developerBtn.onClick.AddListener(OpenDeveloperInfo);
            if (_mainMenuBtn != null) _mainMenuBtn.onClick.AddListener(ReturnToMainMenu);
            if (_howToPlayCloseBtn != null) _howToPlayCloseBtn.onClick.AddListener(CloseSubOverlays);
            if (_howToPlayTourBtn != null) _howToPlayTourBtn.onClick.AddListener(StartInteractiveGuide);
            if (_developerCloseBtn != null) _developerCloseBtn.onClick.AddListener(CloseSubOverlays);
            if (_privacyBtn != null) _privacyBtn.onClick.AddListener(() => OpenUrl(_privacyUrl));
            if (_termsBtn != null) _termsBtn.onClick.AddListener(() => OpenUrl(_termsUrl));
            if (_closeBtn != null) _closeBtn.onClick.AddListener(() => UIManager.Instance?.PopPopup());
        }

        protected override void OnShown()
        {
            CloseSubOverlays();
            RefreshUI();
        }

        protected override void OnHidden()
        {
            CloseSubOverlays();
        }

        public override bool OnBackPressed()
        {
            if ((_howToPlayOverlay != null && _howToPlayOverlay.activeSelf) ||
                (_developerOverlay != null && _developerOverlay.activeSelf))
            {
                CloseSubOverlays();
                return true;
            }
            return base.OnBackPressed();
        }

        /// <summary>
        /// Refreshes every toggle, slider, and label from SaveData.
        /// </summary>
        public void RefreshUI()
        {
            var s = GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.settings
                : null;
            if (s == null) return;

            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(s.musicVolume);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(s.sfxVolume);

            if (_musicToggleLabel != null) _musicToggleLabel.text = s.musicEnabled ? "MUSIC: ON" : "MUSIC: OFF";
            if (_sfxToggleLabel != null) _sfxToggleLabel.text = s.sfxEnabled ? "SFX: ON" : "SFX: OFF";
            if (_vibrationLabel != null) _vibrationLabel.text = s.vibrationEnabled ? "VIBRATION: ON" : "VIBRATION: OFF";
            if (_languageLabel != null) _languageLabel.text = s.languageCode == "hi" ? "LANGUAGE: HINDI" : "LANGUAGE: ENGLISH";
            if (_qualityLabel != null) _qualityLabel.text = $"QUALITY: {QualityNames[Mathf.Clamp(s.qualityLevel, 0, QualityNames.Length - 1)]}";
            if (_fpsLabel != null) _fpsLabel.text = $"FPS LIMIT: {(s.targetFps == 30 ? 30 : 60)}";
            if (_notificationsLabel != null) _notificationsLabel.text = s.notificationsEnabled ? "ALERTS: ON" : "ALERTS: OFF";
            if (_versionLabel != null) _versionLabel.text = $"v{Application.version}";
            if (_mainMenuBtn != null)
            {
                bool inMainMenu = SceneManager.GetActiveScene().name == "MainMenu";
                _mainMenuBtn.gameObject.SetActive(!inMainMenu);
            }
        }

        private void OnMusicVolumeChanged(float value)
        {
            var s = GetSettings();
            if (s == null) return;
            s.musicVolume = Mathf.Clamp01(value);
            ApplyAndSave();
        }

        private void OnSfxVolumeChanged(float value)
        {
            var s = GetSettings();
            if (s == null) return;
            s.sfxVolume = Mathf.Clamp01(value);
            ApplyAndSave();
        }

        private void ToggleMusic()
        {
            var s = GetSettings();
            if (s == null) return;
            s.musicEnabled = !s.musicEnabled;
            ApplyAndSave();
        }

        private void ToggleSfx()
        {
            var s = GetSettings();
            if (s == null) return;
            s.sfxEnabled = !s.sfxEnabled;
            ApplyAndSave();
        }

        private void ToggleVibration()
        {
            var s = GetSettings();
            if (s == null) return;
            s.vibrationEnabled = !s.vibrationEnabled;
            ApplyAndSave();
        }

        private void CycleLanguage()
        {
            var s = GetSettings();
            if (s == null) return;
            s.languageCode = s.languageCode == "en" ? "hi" : "en";
            ApplyAndSave();
        }

        private void CycleQuality()
        {
            var s = GetSettings();
            if (s == null) return;
            s.qualityLevel = (s.qualityLevel + 1) % QualityNames.Length;
            ApplyAndSave();
        }

        private void ToggleFps()
        {
            var s = GetSettings();
            if (s == null) return;
            s.targetFps = s.targetFps == 60 ? 30 : 60;
            ApplyAndSave();
        }

        private void ToggleNotifications()
        {
            var s = GetSettings();
            if (s == null) return;
            s.notificationsEnabled = !s.notificationsEnabled;
            ApplyAndSave();
        }

        private async void TriggerCloudSync()
        {
            if (_cloudStatusText != null) _cloudStatusText.text = "Syncing cloud save...";
            if (GameManager.Instance != null && GameManager.Instance.Data != null)
            {
                bool ok = await PlayerSave.SaveAsync(GameManager.Instance.Data);
                if (_cloudStatusText != null)
                    _cloudStatusText.text = ok ? "Cloud save synced!" : "Offline mode: local save active.";
            }
        }

        public void OpenHowToPlay()
        {
            CloseSubOverlays();
            if (_howToPlayOverlay != null)
            {
                _howToPlayOverlay.SetActive(true);
                _howToPlayOverlay.transform.SetAsLastSibling();
            }
            else if (_cloudStatusText != null)
            {
                _cloudStatusText.text = "Guide: Tap Truck & Bots -> Machines process -> Export Crate pays Coins!";
            }
        }

        public void OpenDeveloperInfo()
        {
            CloseSubOverlays();
            if (_developerOverlay != null)
            {
                _developerOverlay.SetActive(true);
                _developerOverlay.transform.SetAsLastSibling();
            }
            else if (_cloudStatusText != null)
            {
                _cloudStatusText.text = "Developer: ScrapTycoonStudio (Unity 6 LTS)";
            }
        }

        public void CloseSubOverlays()
        {
            if (_howToPlayOverlay != null) _howToPlayOverlay.SetActive(false);
            if (_developerOverlay != null) _developerOverlay.SetActive(false);
        }

        public void StartInteractiveGuide()
        {
            CloseSubOverlays();
            if (UIManager.Instance != null && UIManager.Instance.PopupCount > 0)
                UIManager.Instance.CloseAllPopups();
            else
                Hide();

            var coach = Object.FindAnyObjectByType<TutorialCoachController>(FindObjectsInactive.Include);
            if (coach != null)
            {
                coach.StartInteractiveTour();
                return;
            }

            TutorialCoachController.RequestTourOnSceneLoad = true;
            if (SceneFader.Instance != null)
                SceneFader.Instance.TransitionToScene("Game", 0.30f);
            else
                SceneManager.LoadScene("Game");
        }

        public void ReturnToMainMenu()
        {
            CloseSubOverlays();
            GameManager.Instance?.SaveNow();
            Time.timeScale = 1f;
            if (UIManager.Instance != null && UIManager.Instance.PopupCount > 0)
                UIManager.Instance.CloseAllPopups();
            else
                Hide();

            if (SceneFader.Instance != null)
                SceneFader.Instance.TransitionToScene("MainMenu", 0.30f);
            else
                SceneManager.LoadScene("MainMenu");
        }

        private void OpenUrl(string url)
        {
            if (!string.IsNullOrEmpty(url))
                Application.OpenURL(url);
        }

        private static GameSettingsData GetSettings()
        {
            return GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.settings
                : null;
        }

        private void ApplyAndSave()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ApplyDeviceSettings();
                GameManager.Instance.SaveNow();
            }
            RefreshUI();
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Controls the Main Menu screen: background parallax, 3-line comic title,
    /// pulsing PLAY CTA, Daily Login badge, Settings, Credits, and Quit dialog.
    /// </summary>
    public class MainMenuUI : ScreenBase
    {
        [Header("Background Parallax")]
        [SerializeField] private RectTransform _backgroundArtRect;
        [SerializeField] private float _panSpeed = 0.4f;
        [SerializeField] private float _panAmountX = 18f;
        [SerializeField] private float _panAmountY = 8f;

        [Header("Buttons & Badges")]
        [SerializeField] private UnityEngine.UI.Button _playButton;
        [SerializeField] private UnityEngine.UI.Button _dailyLoginButton;
        [SerializeField] private GameObject _dailyNotificationDot;
        [SerializeField] private UnityEngine.UI.Button _settingsButton;
        [SerializeField] private UnityEngine.UI.Button _creditsButton;
        [SerializeField] private TMP_Text _playerStatsText;

        [Header("Popups")]
        [SerializeField] private DailyLoginPopup _dailyLoginPopup;
        [SerializeField] private SettingsPopup _settingsPopup;
        [SerializeField] private CreditsPopup _creditsPopup;
        [SerializeField] private QuitConfirmPopup _quitConfirmPopup;

        [Header("Scene Flow")]
        [SerializeField] private string _gameSceneName = "Game";

        private Vector2 _bgBasePos;

        protected override void Awake()
        {
            base.Awake();
            if (_backgroundArtRect != null)
                _bgBasePos = _backgroundArtRect.anchoredPosition;

            if (_playButton != null) _playButton.onClick.AddListener(OnPlayClicked);
            if (_dailyLoginButton != null) _dailyLoginButton.onClick.AddListener(() => OpenPopup(_dailyLoginPopup));
            if (_settingsButton != null) _settingsButton.onClick.AddListener(() => OpenPopup(_settingsPopup));
            if (_creditsButton != null) _creditsButton.onClick.AddListener(() => OpenPopup(_creditsPopup));
        }

        private void OnEnable()
        {
            EventBus.OnDailyLoginClaimed += OnDailyChanged;
            EventBus.OnCoinsChanged += OnCoinsChanged;
            EventBus.OnQuitRequested += HandleQuitRequest;
        }

        private void OnDisable()
        {
            EventBus.OnDailyLoginClaimed -= OnDailyChanged;
            EventBus.OnCoinsChanged -= OnCoinsChanged;
            EventBus.OnQuitRequested -= HandleQuitRequest;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.SetState(GameState.MainMenu);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowPrimaryScreen(this);
            else
                Show();

            HideInitialPopups();
            RefreshBadgesAndStats();
        }

        private void Update()
        {
            if (_backgroundArtRect != null)
            {
                float t = Time.unscaledTime * _panSpeed;
                float ox = Mathf.Sin(t) * _panAmountX;
                float oy = Mathf.Cos(t * 0.7f) * _panAmountY;
                _backgroundArtRect.anchoredPosition = _bgBasePos + new Vector2(ox, oy);
            }
        }

        public override bool OnBackPressed()
        {
            HandleQuitRequest();
            return true;
        }

        /// <summary>
        /// Refreshes the Daily Login red notification dot and optional coin/stage summary bar.
        /// </summary>
        public void RefreshBadgesAndStats()
        {
            if (_dailyNotificationDot != null)
                _dailyNotificationDot.SetActive(DailyLoginPopup.IsRewardAvailableToday());

            if (_playerStatsText != null && GameManager.Instance != null && GameManager.Instance.Data != null)
            {
                var d = GameManager.Instance.Data;
                _playerStatsText.text = $"STAGE {d.currentStage}  |  ${NumberFormatter.Format(d.coins)}  |  {d.gems} GEMS";

                if (_playButton != null)
                {
                    var playLbl = _playButton.GetComponentInChildren<TMP_Text>();
                    if (playLbl != null)
                        playLbl.text = (d.starterBuildStep > 0 || d.currentStage > 1 || d.automationUnlocked) ? "CONTINUE" : "PLAY";
                }
            }
        }

        private void OnPlayClicked()
        {
            if (SceneFader.Instance != null)
                SceneFader.Instance.TransitionToScene(_gameSceneName, 0.35f);
            else
                SceneManager.LoadSceneAsync(_gameSceneName);
        }

        private void OpenPopup(ScreenBase popup)
        {
            if (popup == null) return;
            if (UIManager.Instance != null)
                UIManager.Instance.PushPopup(popup);
            else
                popup.Show();
        }

        private void HandleQuitRequest()
        {
            if (_quitConfirmPopup != null)
                OpenPopup(_quitConfirmPopup);
        }

        private void OnDailyChanged(int _) => RefreshBadgesAndStats();
        private void OnCoinsChanged(double _, double __) => RefreshBadgesAndStats();

        private void HideInitialPopups()
        {
            if (_dailyLoginPopup != null) _dailyLoginPopup.gameObject.SetActive(false);
            if (_settingsPopup != null) _settingsPopup.gameObject.SetActive(false);
            if (_creditsPopup != null) _creditsPopup.gameObject.SetActive(false);
            if (_quitConfirmPopup != null) _quitConfirmPopup.gameObject.SetActive(false);
        }
    }
}

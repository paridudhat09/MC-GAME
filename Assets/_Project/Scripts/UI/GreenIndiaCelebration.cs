using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Factory;
using ScrapRecyclingFactoryTycoon.States;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Full-screen M15 finale overlay triggered when all 36 Indian states turn Green:
    /// shows glowing Green India map, Hindi/English environmental pledge, Master Recycler trophy,
    /// tricolor UI + 3D confetti bursts, Victory BGM switch, Share action, Continue, and New Game+ (2x).
    /// Lives on an always-active GameObject while toggling an initially inactive overlay root.
    /// </summary>
    public class GreenIndiaCelebration : MonoBehaviour
    {
        public static GreenIndiaCelebration Instance { get; private set; }

        [Header("Overlay & Animation")]
        [SerializeField] private GameObject _overlayRoot;
        [SerializeField] private CanvasGroup _overlayGroup;
        [SerializeField] private RectTransform _modalCard;
        [SerializeField] private UnityEngine.UI.Image _mapGlowImage;
        [SerializeField] private RectTransform _confettiContainer;
        [SerializeField] private Sprite _confettiSprite;

        [Header("Text & Trophy Display")]
        [SerializeField] private TMP_Text _headerTitleText;
        [SerializeField] private TMP_Text _messageBodyText;
        [SerializeField] private UnityEngine.UI.Image _trophyIconImage;
        [SerializeField] private TMP_Text _trophyTitleText;
        [SerializeField] private TMP_Text _statsSummaryText;

        [Header("Actions")]
        [SerializeField] private UnityEngine.UI.Button _shareButton;
        [SerializeField] private UnityEngine.UI.Button _newGamePlusButton;
        [SerializeField] private TMP_Text _newGamePlusLabel;
        [SerializeField] private UnityEngine.UI.Button _continueButton;

        [Header("Coordinators")]
        [SerializeField] private HUDController _hud;
        [SerializeField] private CityPanel _cityPanel;

        private struct ConfettiPiece
        {
            public RectTransform rt;
            public UnityEngine.UI.Image img;
            public float speedY;
            public float swayAmp;
            public float swayFreq;
            public float spinSpeed;
            public float phase;
            public float xNorm;
            public float yNorm;
        }

        private static readonly Color SaffronColor = new Color(1.00f, 0.60f, 0.20f, 0.95f);
        private static readonly Color PureWhiteColor = new Color(0.98f, 0.99f, 1.00f, 0.95f);
        private static readonly Color IndiaGreenColor = new Color(0.08f, 0.68f, 0.22f, 0.95f);
        private static readonly Color GoldSparkColor = new Color(1.00f, 0.84f, 0.24f, 0.95f);

        private readonly List<ConfettiPiece> _confetti = new List<ConfettiPiece>();
        private float _animTime;
        private float _vfxBurstTimer;
        private bool _awaitingNgConfirm;
        private float _ngConfirmTimer;
        private bool _confettiInitialized;

        public bool IsVisible => _overlayRoot != null && _overlayRoot.activeSelf;
        public bool IsAwaitingNewGamePlusConfirm => _awaitingNgConfirm;
        public int ConfettiCount => _confetti.Count;
        public string LastSharedMessage { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_shareButton != null) _shareButton.onClick.AddListener(TriggerShare);
            if (_newGamePlusButton != null) _newGamePlusButton.onClick.AddListener(HandleNewGamePlusClicked);
            if (_continueButton != null) _continueButton.onClick.AddListener(CloseCelebration);

            if (_overlayRoot != null)
                _overlayRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.OnGreenIndiaCompleted += HandleGreenIndiaCompleted;
        }

        private void OnDisable()
        {
            EventBus.OnGreenIndiaCompleted -= HandleGreenIndiaCompleted;
        }

        private void Update()
        {
            if (!IsVisible) return;

            float dt = Time.unscaledDeltaTime;
            _animTime += dt;

            if (_awaitingNgConfirm)
            {
                _ngConfirmTimer -= dt;
                if (_ngConfirmTimer <= 0f)
                    ResetNewGamePlusConfirmLabel();
            }

            // Smooth pop-in card scale during first 0.28s
            if (_modalCard != null)
            {
                float t = Mathf.Clamp01(_animTime / 0.28f);
                float scale = Mathf.Lerp(0.88f, 1.0f, 1f - (1f - t) * (1f - t));
                _modalCard.localScale = new Vector3(scale, scale, 1f);
            }

            // Emerald shimmer around Full Green India map
            if (_mapGlowImage != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(_animTime * 3.0f);
                Color c = _mapGlowImage.color;
                c.a = Mathf.Lerp(0.32f, 0.78f, pulse);
                _mapGlowImage.color = c;
            }

            // Animate tricolor confetti ribbons
            for (int i = 0; i < _confetti.Count; i++)
            {
                var p = _confetti[i];
                if (p.rt == null) continue;
                p.yNorm -= p.speedY * dt;
                if (p.yNorm < -0.06f)
                    p.yNorm = 1.06f;

                float swayX = Mathf.Sin(_animTime * p.swayFreq + p.phase) * p.swayAmp;
                float x = Mathf.Clamp01(p.xNorm + swayX);
                p.rt.anchorMin = new Vector2(x, p.yNorm);
                p.rt.anchorMax = new Vector2(x, p.yNorm);
                p.rt.Rotate(0f, 0f, p.spinSpeed * dt);
                _confetti[i] = p;
            }

            // Periodic celebratory 3D tricolor burst
            _vfxBurstTimer -= dt;
            if (_vfxBurstTimer <= 0f)
            {
                _vfxBurstTimer = 2.6f;
                if (FactoryVfxController.Instance != null)
                    FactoryVfxController.Instance.PlayTricolorConfettiBurst(Vector3.zero);
            }
        }

        /// <summary>Opens the celebratory full-screen Green India Finale overlay.</summary>
        public void ShowCelebration()
        {
            if (_overlayRoot == null) return;

            ResolveRefs();
            _hud?.CloseAllDrawersForTransition();
            UIManager.Instance?.CloseAllPopups();

            _animTime = 0f;
            _vfxBurstTimer = 2.2f;
            ResetNewGamePlusConfirmLabel();
            EnsureConfettiCreated();
            PopulateStatsAndCopy();

            if (_overlayGroup != null)
            {
                _overlayGroup.alpha = 1f;
                _overlayGroup.blocksRaycasts = true;
                _overlayGroup.interactable = true;
            }

            _overlayRoot.SetActive(true);

            if (FactoryVfxController.Instance != null)
                FactoryVfxController.Instance.PlayTricolorConfettiBurst(Vector3.zero);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayVictoryMusic();
        }

        /// <summary>Closes celebration overlay and lets player continue exploring all 36 green states.</summary>
        public void CloseCelebration()
        {
            if (_overlayRoot != null)
                _overlayRoot.SetActive(false);
            if (_overlayGroup != null)
            {
                _overlayGroup.blocksRaycasts = false;
                _overlayGroup.interactable = false;
            }

            ResetNewGamePlusConfirmLabel();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayClick();
                AudioManager.Instance.PlayDefaultMusic();
            }

            _hud?.RefreshAll();
            _cityPanel?.RefreshAll();
        }

        /// <summary>Copies the India Green achievement message cleanly and fires Share feedback.</summary>
        public void TriggerShare()
        {
            var spm = StateProgressionManager.Instance;
            int done = spm != null ? spm.GetCompletedStateCount() : 36;
            int total = spm != null && spm.TotalStateCount > 0 ? spm.TotalStateCount : 36;
            double passive = spm != null ? spm.GetCompletedStatesPassiveIncome() : 0.0;
            string trophy = TrophyManager.Instance != null ? TrophyManager.Instance.GetHighestTrophyName() : "MASTER RECYCLER OF INDIA";

            LastSharedMessage =
                $"I turned {done}/{total} Indian states GREEN in Scrap Recycling Factory Tycoon! " +
                $"Trophy: {trophy} | 100% Green Score | Passive: +{IndiaMapBuilder.FormatSmallCurrency(passive)} — " +
                "\"Aapne puri India ko green bana diya! Scrap ko recycle karna hamari zimmedari hai.\"";

            GUIUtility.systemCopyBuffer = LastSharedMessage;
            AudioManager.Instance?.PlayClick();
            _hud?.ShowToast("Green India certificate copied to Share!", 2.5f);
        }

        /// <summary>
        /// Triggers New Game+ restart (requires second confirmation click during UI interaction unless bypassed in tests).
        /// </summary>
        public bool TriggerNewGamePlus(bool bypassConfirmForTests = false)
        {
            if (!bypassConfirmForTests && !_awaitingNgConfirm)
            {
                _awaitingNgConfirm = true;
                _ngConfirmTimer = 3.5f;
                if (_newGamePlusLabel != null)
                    _newGamePlusLabel.text = "CONFIRM NG+?";
                AudioManager.Instance?.PlayClick();
                return false;
            }

            var spm = StateProgressionManager.Instance;
            if (spm == null || !spm.StartNewGamePlus())
                return false;

            if (_overlayRoot != null)
                _overlayRoot.SetActive(false);
            ResetNewGamePlusConfirmLabel();
            _hud?.RefreshAll();
            _cityPanel?.RefreshAll();
            return true;
        }

        private void HandleNewGamePlusClicked() => TriggerNewGamePlus(false);
        private void HandleGreenIndiaCompleted() => ShowCelebration();

        private void PopulateStatsAndCopy()
        {
            var spm = StateProgressionManager.Instance;
            var tm = TrophyManager.Instance;
            var gm = GameManager.Instance;

            int done = spm != null ? spm.GetCompletedStateCount() : 36;
            int total = spm != null && spm.TotalStateCount > 0 ? spm.TotalStateCount : 36;
            double passive = spm != null ? spm.GetCompletedStatesPassiveIncome() : 0.0;
            double masteryPct = spm != null ? (spm.GetStateMasteryMultiplier() - 1.0) * 100.0 : 180.0;
            float greenScore = gm != null && gm.Data != null ? gm.Data.greenScore : 100f;
            int ngLevel = spm != null ? spm.GetNewGamePlusLevel() : 0;

            if (_headerTitleText != null)
                _headerTitleText.text = ngLevel > 0 ? $"INDIA IS GREEN! (NG+{ngLevel})" : "INDIA IS GREEN!";

            if (_messageBodyText != null)
            {
                _messageBodyText.text =
                    "<color=#FFD166>\"Aapne puri India ko green bana diya!\n" +
                    "Scrap ko recycle karna hamari zimmedari hai. Dhanya hai aap!\"</color>\n" +
                    "<color=#BAE6FD>You made all of India green! Recycling scrap is our responsibility.</color>";
            }

            int tier = tm != null ? tm.GetHighestTier() : TrophyManager.TierDiamond;
            string trophyName = tm != null ? tm.GetHighestTrophyName() : "MASTER RECYCLER OF INDIA";
            if (_trophyTitleText != null)
                _trophyTitleText.text = $"TROPHY: {trophyName}";
            if (_trophyIconImage != null)
                _trophyIconImage.color = TrophyManager.GetTrophyColor(tier > 0 ? tier : TrophyManager.TierDiamond);

            if (_statsSummaryText != null)
            {
                _statsSummaryText.text =
                    $"<color=#4ADE80>{done}/{total} STATES COMPLETE</color>  •  " +
                    $"<color=#4ADE80>{greenScore:F0}% GREEN SCORE</color>\n" +
                    $"MASTERY: <color=#FFD166>+{masteryPct:F0}%</color>  •  " +
                    $"ALL-INDIA PASSIVE: <color=#7DD3FC>+{IndiaMapBuilder.FormatSmallCurrency(passive)}</color>";
            }
        }

        private void EnsureConfettiCreated()
        {
            if (_confettiInitialized || _confettiContainer == null) return;
            _confettiInitialized = true;

            Color[] palette = { SaffronColor, PureWhiteColor, IndiaGreenColor, GoldSparkColor };
            const int pieceCount = 32;
            for (int i = 0; i < pieceCount; i++)
            {
                var go = new GameObject($"Confetti_{i:D2}", typeof(RectTransform));
                go.transform.SetParent(_confettiContainer, false);
                var rt = go.GetComponent<RectTransform>();
                float x = ((i * 37 + 13) % 96 + 2) / 100f;
                float y = ((i * 53 + 7) % 100) / 100f;
                rt.anchorMin = new Vector2(x, y);
                rt.anchorMax = new Vector2(x, y);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = (i % 3 == 0) ? new Vector2(18f, 9f) : new Vector2(12f, 12f);

                var img = go.AddComponent<UnityEngine.UI.Image>();
                if (_confettiSprite != null && i % 4 != 0)
                    img.sprite = _confettiSprite;
                img.color = palette[i % palette.Length];
                img.raycastTarget = false;

                _confetti.Add(new ConfettiPiece
                {
                    rt = rt,
                    img = img,
                    speedY = 0.14f + (i % 5) * 0.045f,
                    swayAmp = 0.015f + (i % 3) * 0.008f,
                    swayFreq = 2.0f + (i % 4) * 0.7f,
                    spinSpeed = (i % 2 == 0 ? 1f : -1f) * (95f + (i % 5) * 28f),
                    phase = i * 0.65f,
                    xNorm = x,
                    yNorm = y
                });
            }
        }

        private void ResetNewGamePlusConfirmLabel()
        {
            _awaitingNgConfirm = false;
            _ngConfirmTimer = 0f;
            if (_newGamePlusLabel != null)
            {
                int nextNg = (StateProgressionManager.Instance != null ? StateProgressionManager.Instance.GetNewGamePlusLevel() : 0) + 1;
                _newGamePlusLabel.text = nextNg > 1 ? $"NG+{nextNg} ({Mathf.Pow(2f, nextNg):0}X)" : "NEW GAME+ (2X)";
            }
        }

        private void ResolveRefs()
        {
            if (_hud == null) _hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (_cityPanel == null) _cityPanel = Object.FindAnyObjectByType<CityPanel>(FindObjectsInactive.Include);
        }
    }
}

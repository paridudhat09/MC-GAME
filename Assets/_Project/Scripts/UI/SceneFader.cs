using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Persistent full-screen fade controller for smooth transitions between Boot, MainMenu, and Game scenes.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        public static SceneFader Instance { get; private set; }

        [SerializeField] private CanvasGroup _fadeGroup;
        [SerializeField] private float _defaultFadeDuration = 0.35f;

        private bool _isTransitioning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureOverlay();
        }

        /// <summary>
        /// Fades out, asynchronously loads the target scene, and fades back in.
        /// </summary>
        public void TransitionToScene(string sceneName, float duration = -1f)
        {
            if (_isTransitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, duration > 0f ? duration : _defaultFadeDuration));
        }

        /// <summary>
        /// Fades the screen overlay from current alpha to target alpha over duration seconds.
        /// </summary>
        public IEnumerator FadeRoutine(float targetAlpha, float duration)
        {
            EnsureOverlay();
            _fadeGroup.blocksRaycasts = true;
            float startAlpha = _fadeGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                _fadeGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            _fadeGroup.alpha = targetAlpha;
            _fadeGroup.blocksRaycasts = targetAlpha > 0.01f;
        }

        private IEnumerator TransitionRoutine(string sceneName, float duration)
        {
            _isTransitioning = true;
            yield return FadeRoutine(1f, duration);

            if (UIManager.Instance != null)
                UIManager.Instance.ClearSceneReferences();

            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone)
                yield return null;

            yield return FadeRoutine(0f, duration);
            _isTransitioning = false;
        }

        private void EnsureOverlay()
        {
            if (_fadeGroup != null) return;

            var canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var imgGo = new GameObject("FadeOverlay", typeof(RectTransform));
            imgGo.transform.SetParent(transform, false);
            var rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = imgGo.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.05f, 0.08f, 0.14f, 1f);
            img.raycastTarget = true;

            _fadeGroup = imgGo.AddComponent<CanvasGroup>();
            _fadeGroup.alpha = 0f;
            _fadeGroup.blocksRaycasts = false;
        }
    }
}

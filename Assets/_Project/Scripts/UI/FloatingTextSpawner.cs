using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Object-pooled spawner displaying "+$..." coin popups over 3D world sell points.
    /// </summary>
    public class FloatingTextSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform _container;
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Material _textMaterial;
        [SerializeField] private int _prewarmCount = 16;

        private ObjectPool<FloatingTextItem> _pool;
        private readonly List<FloatingTextItem> _active = new List<FloatingTextItem>();
        private int _staggerIdx;

        private void Awake()
        {
            if (_container == null) _container = GetComponent<RectTransform>();
            if (_worldCamera == null) _worldCamera = Camera.main;
            EnsurePool();
        }

        public void SpawnCoinPopup(Vector3 worldPos, double amount)
        {
            SpawnText(worldPos, "+" + NumberFormatter.FormatCurrency(amount), new Color(1f, 0.85f, 0.25f, 1f));
        }

        public void SpawnText(Vector3 worldPos, string text, Color color)
        {
            EnsurePool();
            if (_container == null || _pool == null) return;

            if (_worldCamera == null) _worldCamera = Camera.main;
            Vector2 localPoint = Vector2.zero;
            if (_worldCamera != null)
            {
                Vector3 screenPos = _worldCamera.WorldToScreenPoint(worldPos);
                if (screenPos.z < 0f) return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, null, out localPoint);
            }

            // Stagger rapid popups in X & Y so simultaneous coin bursts stay legible
            int idx = _staggerIdx++;
            localPoint.x += ((idx % 3) - 1) * 42f;
            localPoint.y += 28f + (idx % 4) * 34f;

            var item = _pool.Get();
            _active.Add(item);
            item.Play(localPoint, text, color, ReleaseItem);
        }

        private void ReleaseItem(FloatingTextItem item)
        {
            _active.Remove(item);
            _pool?.Release(item);
        }

        private void EnsurePool()
        {
            if (_pool != null || _container == null) return;
            _pool = new ObjectPool<FloatingTextItem>(CreateItem, _container, _prewarmCount);
        }

        private FloatingTextItem CreateItem()
        {
            var go = new GameObject("FloatingCoinTxt", typeof(RectTransform));
            go.transform.SetParent(_container, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 64f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            if (_textMaterial != null) tmp.fontSharedMaterial = _textMaterial;
            tmp.fontSize = 34f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;

            var item = go.AddComponent<FloatingTextItem>();
            item.Initialize(tmp);
            return item;
        }
    }
}

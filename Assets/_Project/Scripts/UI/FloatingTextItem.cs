using System;
using TMPro;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Individual pooled TMP floating text label animating upward with smooth alpha fade.
    /// </summary>
    public class FloatingTextItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private float _riseSpeed = 115f;
        [SerializeField] private float _lifetime = 0.95f;

        private float _elapsed;
        private Color _baseColor = new Color(1f, 0.85f, 0.25f, 1f);
        private RectTransform _rt;
        private Action<FloatingTextItem> _onExpired;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (_label == null) _label = GetComponent<TMP_Text>();
        }

        public void Initialize(TMP_Text label)
        {
            _label = label;
            _rt = GetComponent<RectTransform>();
        }

        public void Play(Vector2 anchoredPos, string text, Color color, Action<FloatingTextItem> onExpired)
        {
            _elapsed = 0f;
            _baseColor = color;
            _onExpired = onExpired;

            if (_rt == null) _rt = GetComponent<RectTransform>();
            _rt.anchoredPosition = anchoredPos;
            _rt.localScale = Vector3.one * 1.15f;

            if (_label != null)
            {
                _label.text = text;
                _label.color = color;
            }
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = _lifetime > 0f ? Mathf.Clamp01(_elapsed / _lifetime) : 1f;

            if (_rt != null)
            {
                Vector2 pos = _rt.anchoredPosition;
                pos.y += _riseSpeed * Time.unscaledDeltaTime;
                _rt.anchoredPosition = pos;
                float s = Mathf.Lerp(1.18f, 0.95f, t);
                _rt.localScale = new Vector3(s, s, 1f);
            }

            if (_label != null)
            {
                Color c = _baseColor;
                c.a = t < 0.65f ? 1f : 1f - Mathf.Pow((t - 0.65f) / 0.35f, 1.4f);
                _label.color = c;
            }

            if (_elapsed >= _lifetime)
            {
                var cb = _onExpired;
                _onExpired = null;
                cb?.Invoke(this);
            }
        }
    }
}

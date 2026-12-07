using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.UI
{
    /// <summary>
    /// Adds snappy press scale tween, subtle hover scale, optional idle pulse animation, and click SFX/haptic feedback.
    /// </summary>
    public class UIButtonTween : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Scale Tween")]
        [SerializeField] private float _pressedScale = 0.92f;
        [SerializeField] private float _hoverScale = 1.03f;
        [SerializeField] private float _tweenSpeed = 20f;
        [SerializeField] private bool _idlePulse = false;
        [SerializeField] private float _pulseAmplitude = 0.035f;
        [SerializeField] private float _pulseFrequency = 2.6f;

        [Header("Feedback")]
        [SerializeField] private bool _playClickSfx = true;
        [SerializeField] private bool _triggerHaptic = false;

        private Vector3 _baseScale = Vector3.one;
        private bool _isPressed;
        private bool _isHovered;
        private Coroutine _bounceRoutine;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _isPressed = false;
            _isHovered = false;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            if (_idlePulse && !_isPressed && _bounceRoutine == null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * _pulseFrequency) * _pulseAmplitude;
                transform.localScale = _baseScale * s;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            if (!_isPressed && gameObject.activeInHierarchy)
                StartTweenTo(_baseScale * _hoverScale);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            if (!_isPressed && gameObject.activeInHierarchy)
                StartTweenTo(_baseScale);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            StartTweenTo(_baseScale * _pressedScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            StartTweenTo(_isHovered ? _baseScale * _hoverScale : _baseScale);
        }

        private void StartTweenTo(Vector3 target)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
            _bounceRoutine = StartCoroutine(AnimateToScale(target));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_playClickSfx && AudioManager.Instance != null)
                AudioManager.Instance.PlayClick();

            if (_triggerHaptic && AudioManager.Instance != null)
                AudioManager.Instance.TriggerHaptic();
        }

        private IEnumerator AnimateToScale(Vector3 target)
        {
            while (Vector3.Distance(transform.localScale, target) > 0.002f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * _tweenSpeed);
                yield return null;
            }
            transform.localScale = target;
            _bounceRoutine = null;
        }
    }
}

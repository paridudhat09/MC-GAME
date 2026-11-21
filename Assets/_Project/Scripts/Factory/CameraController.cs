using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Isometric portrait camera controller supporting mouse/touch drag panning,
    /// scroll/pinch orthographic zoom, StageDataSO bounds clamping, and gentle framing focus.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("Pan & Zoom")]
        [SerializeField] private float _dragSensitivity = 0.016f;
        [SerializeField] private float _scrollZoomSpeed = 1.2f;
        [SerializeField] private float _pinchZoomSpeed = 0.015f;
        [SerializeField] private float _smoothSpeed = 12f;

        [Header("Default Bounds (overridden by StageDataSO)")]
        [SerializeField] private Vector2 _panMin = new Vector2(-8f, -8f);
        [SerializeField] private Vector2 _panMax = new Vector2(8f, 8f);
        [SerializeField] private float _minZoom = 5.5f;
        [SerializeField] private float _maxZoom = 14.0f;

        private Camera _cam;
        private Vector3 _homePosition;
        private Vector3 _targetPosition;
        private float _targetOrthoSize;
        private bool _isDragging;
        private Vector2 _lastPointerPos;
        private float _prevPinchDist;

        public Camera AttachedCamera => _cam;
        public Vector3 HomePosition => _homePosition;
        public Vector3 TargetPosition => _targetPosition;
        public Vector2 CurrentPanOffset => new Vector2(_targetPosition.x - _homePosition.x, _targetPosition.z - _homePosition.z);
        public float TargetOrthoSize => _targetOrthoSize;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _homePosition = transform.position;
            _targetPosition = _homePosition;
            _targetOrthoSize = _cam != null ? _cam.orthographicSize : 8.8f;
        }

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += ApplyStageBounds;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= ApplyStageBounds;
        }

        private void Start()
        {
            int stage = GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.currentStage
                : 1;
            ApplyStageBounds(stage);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                _isDragging = false;
                _prevPinchDist = 0f;
                return;
            }

            HandleTouchInput();
            HandleMouseInput();

            _targetOrthoSize = Mathf.Clamp(_targetOrthoSize, _minZoom, _maxZoom);
            ClampTargetPosition();

            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.unscaledDeltaTime * _smoothSpeed);
            if (_cam != null && _cam.orthographic)
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetOrthoSize, Time.unscaledDeltaTime * _smoothSpeed);
        }

        /// <summary>
        /// Updates pan and zoom bounds from StageDataSO when a new stage unlocks.
        /// </summary>
        public void ApplyStageBounds(int stageNumber)
        {
            if (EconomyManager.Instance == null) return;
            StageDataSO data = EconomyManager.Instance.GetStageData(stageNumber);
            if (data == null) return;

            _panMin = data.panMin;
            _panMax = data.panMax;
            _minZoom = Mathf.Max(3f, data.minOrthoZoom);
            _maxZoom = Mathf.Max(_minZoom + 1f, data.maxOrthoZoom);
            _targetOrthoSize = Mathf.Clamp(_targetOrthoSize, _minZoom, _maxZoom);
            ClampTargetPosition();
        }

        /// <summary>
        /// Programmatically pans and zooms within clamped StageDataSO bounds (also used by verification tests).
        /// </summary>
        public void PanByWorldDelta(Vector2 deltaXZ)
        {
            _targetPosition.x += deltaXZ.x;
            _targetPosition.z += deltaXZ.y;
            ClampTargetPosition();
        }

        public void SetZoomImmediate(float orthoSize)
        {
            _targetOrthoSize = Mathf.Clamp(orthoSize, _minZoom, _maxZoom);
            if (_cam != null && _cam.orthographic)
                _cam.orthographicSize = _targetOrthoSize;
        }

        public void FocusOnPoint(Vector3 worldFocus, float orthoSize = -1f)
        {
            Vector3 fwd = transform.forward;
            float rayLen = (_homePosition.y - worldFocus.y) / Mathf.Max(0.01f, -fwd.y);
            _targetPosition = worldFocus - fwd * rayLen;
            if (orthoSize > 0f)
                _targetOrthoSize = Mathf.Clamp(orthoSize, _minZoom, _maxZoom);
            ClampTargetPosition();
        }

        public void ResetView(float orthoSize = -1f)
        {
            _targetPosition = _homePosition;
            transform.position = _homePosition;
            if (orthoSize > 0f)
                SetZoomImmediate(orthoSize);
        }

        private void HandleTouchInput()
        {
            var ts = Touchscreen.current;
            if (ts == null) return;

            int activeCount = 0;
            Vector2 p0 = Vector2.zero;
            Vector2 p1 = Vector2.zero;

            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (!touches[i].press.isPressed) continue;
                if (activeCount == 0) p0 = touches[i].position.ReadValue();
                else if (activeCount == 1) p1 = touches[i].position.ReadValue();
                activeCount++;
                if (activeCount >= 2) break;
            }

            if (activeCount >= 2)
            {
                _isDragging = false;
                float dist = Vector2.Distance(p0, p1);
                if (_prevPinchDist > 0.01f)
                {
                    float diff = dist - _prevPinchDist;
                    _targetOrthoSize -= diff * _pinchZoomSpeed;
                }
                _prevPinchDist = dist;
                return;
            }

            _prevPinchDist = 0f;
            if (activeCount == 1)
            {
                if (IsPointerOverUI()) { _isDragging = false; return; }
                if (!_isDragging)
                {
                    _isDragging = true;
                    _lastPointerPos = p0;
                }
                else
                {
                    ApplyScreenDrag(p0 - _lastPointerPos);
                    _lastPointerPos = p0;
                }
            }
            else if (Mouse.current == null || !Mouse.current.leftButton.isPressed)
            {
                _isDragging = false;
            }
        }

        private void HandleMouseInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsPointerOverUI())
            {
                _targetOrthoSize -= Mathf.Sign(scroll) * _scrollZoomSpeed;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!IsPointerOverUI())
                {
                    _isDragging = true;
                    _lastPointerPos = mouse.position.ReadValue();
                }
            }
            else if (mouse.leftButton.isPressed && _isDragging)
            {
                Vector2 curr = mouse.position.ReadValue();
                ApplyScreenDrag(curr - _lastPointerPos);
                _lastPointerPos = curr;
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }
        }

        private void ApplyScreenDrag(Vector2 screenDelta)
        {
            float zoomScale = (_targetOrthoSize / 9.5f) * _dragSensitivity;
            Vector3 right = transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            _targetPosition -= (right * screenDelta.x + forward * screenDelta.y) * zoomScale;
        }

        private void ClampTargetPosition()
        {
            _targetPosition.x = Mathf.Clamp(_targetPosition.x, _homePosition.x + _panMin.x, _homePosition.x + _panMax.x);
            _targetPosition.z = Mathf.Clamp(_targetPosition.z, _homePosition.z + _panMin.y, _homePosition.z + _panMax.y);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}

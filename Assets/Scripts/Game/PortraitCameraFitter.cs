using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Keeps the isometric factory framed properly across mobile portrait aspect ratios
    /// and supports smooth drag panning within yard bounds.
    /// </summary>
    public class PortraitCameraFitter : MonoBehaviour
    {
        [Header("Framing")]
        public float TargetHalfWidth = 7.4f;
        public float MinOrthoSize = 6.5f;
        public float MaxOrthoSize = 15.0f;
        public Vector3 BaseLookTarget = new Vector3(0.4f, 0.9f, -0.3f);
        public Vector3 CameraOffset = new Vector3(-9.5f, 9.7f, -8.7f);

        [Header("Pan Limits")]
        public float MaxPanOffset = 4.0f;

        private Camera _cam;
        private Vector3 _panOffset;
        private int _lastW;
        private int _lastH;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            ApplyFraming(true);
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                ApplyFraming(false);
            }
        }

        public void AddPan(Vector2 screenDelta)
        {
            if (_cam == null || Screen.height <= 0) return;
            float worldPerPixel = (_cam.orthographicSize * 2f) / Screen.height;
            Vector3 right = transform.right;
            right.y = 0f;
            right.Normalize();

            _panOffset -= right * (screenDelta.x * worldPerPixel);
            _panOffset = Vector3.ClampMagnitude(_panOffset, MaxPanOffset);
            ApplyPosition();
        }

        public void ResetPan()
        {
            _panOffset = Vector3.zero;
            ApplyPosition();
        }

        private void ApplyFraming(bool resetPos)
        {
            if (_cam == null) return;
            _lastW = Screen.width;
            _lastH = Screen.height;

            float aspect = Mathf.Max(0.35f, (float)_lastW / Mathf.Max(1, _lastH));
            _cam.orthographic = true;
            _cam.orthographicSize = Mathf.Clamp(TargetHalfWidth / aspect, MinOrthoSize, MaxOrthoSize);
            if (resetPos) _panOffset = Vector3.zero;
            ApplyPosition();
        }

        private void ApplyPosition()
        {
            Vector3 target = BaseLookTarget + _panOffset;
            transform.position = target + CameraOffset;
            transform.LookAt(target);
        }
    }
}

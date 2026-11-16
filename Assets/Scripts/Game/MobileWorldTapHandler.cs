using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Handles mobile touch and mouse taps/drags via the New Input System,
    /// firing Truck/Machine taps without being blocked by legacy input settings
    /// and ignoring interactions over UI elements.
    /// </summary>
    public class MobileWorldTapHandler : MonoBehaviour
    {
        public PortraitCameraFitter CameraFitter;

        private Vector2 _pressStartPos;
        private Vector2 _lastPointerPos;
        private bool _pointerActive;
        private bool _wasDragged;

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            bool pressed = pointer.press.isPressed;
            bool wasJustPressed = pointer.press.wasPressedThisFrame;
            bool wasJustReleased = pointer.press.wasReleasedThisFrame;
            Vector2 pos = pointer.position.ReadValue();

            if (wasJustPressed)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    _pointerActive = false;
                    return;
                }
                _pointerActive = true;
                _wasDragged = false;
                _pressStartPos = pos;
                _lastPointerPos = pos;
            }
            else if (pressed && _pointerActive)
            {
                Vector2 delta = pos - _lastPointerPos;
                _lastPointerPos = pos;
                if (Vector2.Distance(pos, _pressStartPos) > 14f)
                {
                    _wasDragged = true;
                    if (CameraFitter != null) CameraFitter.AddPan(delta);
                }
            }
            else if (wasJustReleased)
            {
                if (_pointerActive && !_wasDragged)
                {
                    TryTapWorld(pos);
                }
                _pointerActive = false;
            }
        }

        private void TryTapWorld(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                var truck = hit.collider.GetComponentInParent<TruckController>();
                if (truck != null && truck.IsIncomingTruck)
                {
                    truck.TapUnload();
                    return;
                }

                var machine = hit.collider.GetComponentInParent<MachineController>();
                if (machine != null)
                {
                    if (machine.IsBroken) machine.Repair();
                    else machine.TapBoost();
                }
            }
        }
    }
}

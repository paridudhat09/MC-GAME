using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.UI;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Coordinates 3D factory interactions: incoming scrap truck rumble, New Input System
    /// world tap raycasting onto Truck/Machines, and Auto-Collect bursts.
    /// </summary>
    public class FactoryController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private ConveyorSystem _conveyor;
        [SerializeField] private Transform _incomingTruck;
        [SerializeField] private Transform _rawScrapBay;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;
        [SerializeField] private FactoryStarterController _starterController;

        private Vector3 _truckBasePos;
        private float _truckBounceTimer;

        private void Awake()
        {
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_incomingTruck != null) _truckBasePos = _incomingTruck.position;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            bool truckDrivingIn = _starterController != null && _starterController.IsTruckArriving;
            if (!truckDrivingIn)
                AnimateTruck();

            HandleWorldTapInput();
        }

        /// <summary>
        /// Triggers a manual/auto scrap burst onto the conveyor with floating feedback.
        /// </summary>
        public void TriggerAutoCollectBurst()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d != null && d.starterBuildStep < 1)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null)
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, "BUILD TRACK FIRST!", new Color(1f, 0.78f, 0.25f, 1f));
                return;
            }

            if (_conveyor == null) return;
            _conveyor.SpawnBurst(4);
            BounceTruck();

            if (_floatingSpawner != null && _incomingTruck != null)
                _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, "SCRAP +4!", new Color(0.35f, 0.96f, 0.56f, 1f));

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCue("collect");
        }

        private void AnimateTruck()
        {
            if (_incomingTruck == null) return;

            float rumble = Mathf.Sin(Time.time * 9f) * 0.018f;
            _incomingTruck.position = _truckBasePos + new Vector3(0f, rumble, 0f);

            if (_truckBounceTimer > 0f)
            {
                _truckBounceTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _truckBounceTimer) * 20f) * 0.07f;
                _incomingTruck.localScale = new Vector3(s, s, s);
                if (_truckBounceTimer <= 0f)
                    _incomingTruck.localScale = Vector3.one;
            }
        }

        private void HandleWorldTapInput()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Vector2 tapScreenPos = Vector2.zero;
            bool tapped = false;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                tapScreenPos = mouse.position.ReadValue();
                tapped = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapScreenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                tapped = true;
            }

            if (!tapped || _worldCamera == null) return;

            Ray ray = _worldCamera.ScreenPointToRay(tapScreenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 120f)) return;

            var machine = hit.collider.GetComponentInParent<FactoryMachine>();
            if (machine != null)
            {
                machine.TriggerTapBoost();
                if (_floatingSpawner != null)
                    _floatingSpawner.SpawnText(machine.transform.position + Vector3.up * 1.4f, "BOOST!", new Color(0.45f, 0.85f, 1f, 1f));
                return;
            }

            if ((_incomingTruck != null && hit.collider.transform.IsChildOf(_incomingTruck)) ||
                (_rawScrapBay != null && hit.collider.transform.IsChildOf(_rawScrapBay)))
            {
                TriggerManualScrapSpawn();
                return;
            }

            if (_starterController != null)
                _starterController.TryHandleWorldPadClick(hit.collider.gameObject);
        }

        private void TriggerManualScrapSpawn()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d != null && d.starterBuildStep < 1)
            {
                BounceTruck();
                if (_floatingSpawner != null && _incomingTruck != null)
                    _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.8f, "BUILD CONVEYOR FIRST!", new Color(1f, 0.80f, 0.25f, 1f));
                return;
            }

            if (_conveyor != null) _conveyor.SpawnBurst(3);
            BounceTruck();
            if (_floatingSpawner != null && _incomingTruck != null)
                _floatingSpawner.SpawnText(_incomingTruck.position + Vector3.up * 1.7f, "+3 SCRAP", new Color(0.45f, 0.94f, 1f, 1f));
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        private void BounceTruck()
        {
            _truckBounceTimer = 0.25f;
        }
    }
}

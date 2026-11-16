using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Handles incoming scrap trucks (tap to unload) and outgoing sell trucks.
    /// </summary>
    public class TruckController : MonoBehaviour
    {
        public ConveyorBelt TargetBelt;
        public float AutoSpawnInterval = 2.5f;
        public bool IsIncomingTruck = true;

        private float _timer;
        private Vector3 _basePos;

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (!IsIncomingTruck || TargetBelt == null) return;

            // Gentle idle engine rumble
            float bob = Mathf.Sin(Time.time * 8f) * 0.015f;
            transform.position = _basePos + new Vector3(0f, bob, 0f);

            _timer += Time.deltaTime;
            if (_timer >= AutoSpawnInterval)
            {
                _timer = 0f;
                UnloadOneScrap();
            }
        }

        private void OnMouseDown()
        {
            TapUnload();
        }

        public void TapUnload()
        {
            if (!IsIncomingTruck || TargetBelt == null) return;
            // Manual tap unloads 3 scrap items immediately!
            for (int i = 0; i < 3; i++)
                UnloadOneScrap();
            transform.localScale = Vector3.one * 1.08f;
            CancelInvoke(nameof(ResetScale));
            Invoke(nameof(ResetScale), 0.12f);
        }

        public void UnloadOneScrap()
        {
            if (TargetBelt == null) return;
            int maxType = GameManager.Instance != null ? Mathf.Clamp(GameManager.Instance.CurrentStage + 1, 2, 5) : 2;
            ScrapType type = (ScrapType)Random.Range(0, maxType);
            TargetBelt.SpawnItem(type);
        }

        private void ResetScale()
        {
            transform.localScale = Vector3.one;
        }
    }
}

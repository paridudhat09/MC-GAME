using System.Collections;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Factory;

namespace ScrapRecyclingFactoryTycoon.Workers
{
    /// <summary>
    /// Synchronizes active 3D factory bot visibility and unlock pop animations
    /// (Loader Bot, Repair Drone, Seller AI) as players hire bots or reset progress.
    /// </summary>
    public class BotFleetController : MonoBehaviour
    {
        [SerializeField] private BotController[] _fleetBots;

        private void OnEnable()
        {
            EventBus.OnWorkerUpgraded += OnWorkerUpgraded;
            EventBus.OnStageUnlocked += OnStageUnlocked;
            FactoryStarterController.OnStarterProgressionChanged += OnProgressionChanged;
        }

        private void OnDisable()
        {
            EventBus.OnWorkerUpgraded -= OnWorkerUpgraded;
            EventBus.OnStageUnlocked -= OnStageUnlocked;
            FactoryStarterController.OnStarterProgressionChanged -= OnProgressionChanged;
        }

        private void Start()
        {
            RefreshFleet(null);
        }

        public void RefreshFleet(string newlyUpgradedWorkerId)
        {
            if (_fleetBots == null) return;
            for (int i = 0; i < _fleetBots.Length; i++)
            {
                var bot = _fleetBots[i];
                if (bot == null) continue;

                bool shouldBeActive = bot.IsBotActive();
                bool wasActive = bot.gameObject.activeSelf;
                if (wasActive != shouldBeActive)
                    bot.gameObject.SetActive(shouldBeActive);

                if (shouldBeActive && !wasActive && bot.WorkerId == newlyUpgradedWorkerId)
                    StartCoroutine(PopScale(bot.transform));
            }
        }

        private void OnWorkerUpgraded(string workerId, int _) => RefreshFleet(workerId);
        private void OnStageUnlocked(int _) => RefreshFleet(null);
        private void OnProgressionChanged() => RefreshFleet(null);

        private static IEnumerator PopScale(Transform target)
        {
            if (target == null) yield break;
            float t = 0f;
            const float dur = 0.28f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / dur);
                float s = Mathf.Sin(n * Mathf.PI) * 0.22f + Mathf.Lerp(0.4f, 1f, n);
                target.localScale = Vector3.one * s;
                yield return null;
            }
            target.localScale = Vector3.one;
        }
    }
}

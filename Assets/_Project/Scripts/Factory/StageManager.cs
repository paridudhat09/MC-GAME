using System.Collections;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Reveals modular 3D factory stage groups (Stage 1 Small Yard, Stage 2 Shredder Workshop,
    /// Stage 3 Sunny Conveyor Hall + Washer) and plays unlock transition animations.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        [Header("Stage Visual Groups")]
        [SerializeField] private GameObject _stage1Group;
        [SerializeField] private GameObject _stage2Group;
        [SerializeField] private GameObject _stage3Group;

        private Coroutine _transitionRoutine;

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnStageUnlockedHandler;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnStageUnlockedHandler;
        }

        private void Start()
        {
            RefreshStageVisuals(false);
        }

        public void RefreshStageVisuals(bool animateNewStage = false)
        {
            int stage = GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.currentStage
                : 1;

            if (_stage1Group != null) _stage1Group.SetActive(true);
            if (_stage2Group != null) _stage2Group.SetActive(stage >= 2);
            if (_stage3Group != null) _stage3Group.SetActive(stage >= 3);

            SyncGroupMachines(_stage1Group);
            if (stage >= 2) SyncGroupMachines(_stage2Group);
            if (stage >= 3) SyncGroupMachines(_stage3Group);

            if (animateNewStage)
            {
                GameObject newest = stage == 2 ? _stage2Group : (stage >= 3 ? _stage3Group : null);
                if (newest != null)
                {
                    if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
                    _transitionRoutine = StartCoroutine(PopStageGroup(newest.transform));
                }
            }
        }

        public bool TryUnlockNextStage()
        {
            return EconomyManager.Instance != null && EconomyManager.Instance.TryUnlockNextStage();
        }

        private void OnStageUnlockedHandler(int _)
        {
            RefreshStageVisuals(true);
        }

        private static void SyncGroupMachines(GameObject group)
        {
            if (group == null || !group.activeSelf) return;
            foreach (var machine in group.GetComponentsInChildren<FactoryMachine>(true))
            {
                if (machine != null) machine.RefreshUnlockState();
            }
        }

        private IEnumerator PopStageGroup(Transform target)
        {
            float t = 0f;
            const float dur = 0.35f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / dur);
                float ease = 1f + Mathf.Sin(n * Mathf.PI) * 0.08f;
                target.localScale = Vector3.one * ease;
                yield return null;
            }
            target.localScale = Vector3.one;
            _transitionRoutine = null;
        }
    }
}

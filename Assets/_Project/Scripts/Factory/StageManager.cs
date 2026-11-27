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
        [SerializeField] private GameObject _stage4Group;
        [SerializeField] private GameObject _stage5Group;
        [SerializeField] private GameObject _stage6Group;
        [SerializeField] private GameObject _stage7Group;
        [SerializeField] private GameObject _stage8Group;
        [SerializeField] private GameObject _stage10Group;

        private Coroutine _transitionRoutine;

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnStageUnlockedHandler;
            EventBus.OnRebirth += OnRebirthHandler;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnStageUnlockedHandler;
            EventBus.OnRebirth -= OnRebirthHandler;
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

            SetGroupState(_stage1Group, true);
            SetGroupState(_stage2Group, stage >= 2);
            SetGroupState(_stage3Group, stage >= 3);
            SetGroupState(_stage4Group, stage >= 4);
            SetGroupState(_stage5Group, stage >= 5);
            SetGroupState(_stage6Group, stage >= 6);
            SetGroupState(_stage7Group, stage >= 7);
            SetGroupState(_stage8Group, stage >= 8);
            SetGroupState(_stage10Group, stage >= 10);

            if (animateNewStage)
            {
                GameObject newest = stage switch
                {
                    2 => _stage2Group,
                    3 => _stage3Group,
                    4 => _stage4Group,
                    5 => _stage5Group,
                    6 => _stage6Group,
                    7 => _stage7Group,
                    8 => _stage8Group,
                    9 => _stage8Group,
                    >= 10 => _stage10Group,
                    _ => null
                };
                if (newest != null)
                {
                    if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
                    _transitionRoutine = StartCoroutine(PopStageGroup(newest.transform));
                }
            }
        }

        private void OnRebirthHandler(int _, int __) => RefreshStageVisuals(false);

        private static void SetGroupState(GameObject group, bool active)
        {
            if (group == null) return;
            group.SetActive(active);
            if (active) SyncGroupMachines(group);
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

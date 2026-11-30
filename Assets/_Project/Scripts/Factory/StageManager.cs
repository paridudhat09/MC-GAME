using System.Collections;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Reveals modular 3D factory stage groups, physically expands factory floor wings,
    /// east hall boundary & conveyor extension legs as stages progress, keeps the Export
    /// Packing Station + Packer Bot anchor aligned cleanly, and ensures purchased machines
    /// activate immediately without auto-unlocking on stage advance.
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

        [Header("Expanding Factory Wings & Conveyor Relocation")]
        [SerializeField] private GameObject _stage3EastWing;
        [SerializeField] private GameObject _stage4EastWing;
        [SerializeField] private GameObject _stage6EastWing;
        [SerializeField] private GameObject _beltLeg3Stage3;
        [SerializeField] private GameObject _beltLeg3Stage4;
        [SerializeField] private GameObject _beltLeg3Stage6;
        [SerializeField] private Transform _eastPerimeterShiftRoot;
        [SerializeField] private Transform _eastHallShiftRoot;
        [SerializeField] private Transform _outboundSellBin;
        [SerializeField] private ExportDeliveryTruck _exportTruck;
        [SerializeField] private Transform _packingWorkerAnchor;
        [SerializeField] private Transform _sellBadgeSign;
        [SerializeField] private Transform _exportBadgeSign;
        [SerializeField] private Transform _wpWasher;
        [SerializeField] private Transform _wpMelter;
        [SerializeField] private Transform _wpPacker;
        [SerializeField] private Transform _wpSell;

        private Coroutine _transitionRoutine;
        private Transform _animatingGroup;

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnStageUnlockedHandler;
            EventBus.OnMachineUpgraded += OnMachineUpgradedHandler;
            EventBus.OnRebirth += OnRebirthHandler;
            FactoryStarterController.OnStarterProgressionChanged += OnProgressionChangedHandler;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnStageUnlockedHandler;
            EventBus.OnMachineUpgraded -= OnMachineUpgradedHandler;
            EventBus.OnRebirth -= OnRebirthHandler;
            FactoryStarterController.OnStarterProgressionChanged -= OnProgressionChangedHandler;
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

            ApplyFactorySpaceExpansion(stage);

            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }
            if (_animatingGroup != null)
            {
                _animatingGroup.localScale = Vector3.one;
                _animatingGroup = null;
            }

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
                    _animatingGroup = newest.transform;
                    _transitionRoutine = StartCoroutine(PopStageGroup(_animatingGroup));
                }
            }
        }

        public void SyncAllStageMachines()
        {
            SyncGroupMachines(_stage1Group);
            SyncGroupMachines(_stage2Group);
            SyncGroupMachines(_stage3Group);
            SyncGroupMachines(_stage4Group);
            SyncGroupMachines(_stage5Group);
            SyncGroupMachines(_stage6Group);
            SyncGroupMachines(_stage7Group);
            SyncGroupMachines(_stage8Group);
            SyncGroupMachines(_stage10Group);
        }

        private void ApplyFactorySpaceExpansion(int stage)
        {
            if (_stage3EastWing != null) _stage3EastWing.SetActive(stage >= 3);
            if (_stage4EastWing != null) _stage4EastWing.SetActive(stage >= 4);
            if (_stage6EastWing != null) _stage6EastWing.SetActive(stage >= 6);

            if (_beltLeg3Stage3 != null) _beltLeg3Stage3.SetActive(stage >= 3);
            if (_beltLeg3Stage4 != null) _beltLeg3Stage4.SetActive(stage >= 4);
            if (_beltLeg3Stage6 != null) _beltLeg3Stage6.SetActive(stage >= 6);

            // Shift outer East rim/lawn/trees & Stage 3 East glass wall outward cleanly with full Export Truck loading room!
            float eastShiftX = stage >= 6 ? 16.0f : (stage >= 4 ? 11.0f : (stage >= 3 ? 6.2f : 0f));
            if (_eastPerimeterShiftRoot != null)
                _eastPerimeterShiftRoot.localPosition = new Vector3(eastShiftX, 0f, 0f);
            if (_eastHallShiftRoot != null)
                _eastHallShiftRoot.localPosition = new Vector3(eastShiftX, 0f, 0f);

            // Wide ultra-spacious Leg-3 layout along Z = 3.60 (Washer 6.6, Melter 11.0, Packer 15.4)
            float sellWpX = stage >= 6 ? 18.80f : (stage >= 4 ? 14.20f : (stage >= 3 ? 9.80f : 6.20f));
            float sellBinX = sellWpX + 0.65f;

            if (_outboundSellBin != null)
                _outboundSellBin.position = new Vector3(sellBinX, 0f, 3.60f);
            if (_exportTruck != null)
                _exportTruck.SetParkedPosition(new Vector3(sellBinX + 2.75f, 0f, 3.60f));
            if (_packingWorkerAnchor != null)
                _packingWorkerAnchor.position = new Vector3(sellBinX, 0f, 3.60f);
            if (_sellBadgeSign != null)
                _sellBadgeSign.position = new Vector3(sellBinX - 0.10f, 2.70f, 4.35f);
            if (_exportBadgeSign != null)
                _exportBadgeSign.position = new Vector3(sellBinX + 2.85f, 2.85f, 4.35f);
            if (_wpSell != null)
                _wpSell.position = new Vector3(sellWpX, 0.48f, 3.60f);

            if (_wpWasher != null)
                _wpWasher.position = new Vector3(stage >= 3 ? 6.60f : sellWpX, 0.48f, 3.60f);
            if (_wpMelter != null)
                _wpMelter.position = new Vector3(stage >= 4 ? 11.00f : sellWpX, 0.48f, 3.60f);
            if (_wpPacker != null)
                _wpPacker.position = new Vector3(stage >= 6 ? 15.40f : sellWpX, 0.48f, 3.60f);
        }

        private void OnRebirthHandler(int _, int __) => RefreshStageVisuals(false);
        private void OnMachineUpgradedHandler(string _, int __) => SyncAllStageMachines();
        private void OnProgressionChangedHandler() => SyncAllStageMachines();

        private static void SetGroupState(GameObject group, bool active)
        {
            if (group == null) return;
            group.transform.localScale = Vector3.one;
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

        private static IEnumerator PopStageGroup(Transform groupRoot)
        {
            if (groupRoot == null) yield break;
            Vector3 targetScale = Vector3.one;
            float elapsed = 0f;
            const float dur = 0.35f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float bounce = Mathf.Sin(t * Mathf.PI) * 0.06f;
                groupRoot.localScale = targetScale * (0.94f + 0.06f * t + bounce);
                yield return null;
            }
            groupRoot.localScale = targetScale;
        }
    }
}

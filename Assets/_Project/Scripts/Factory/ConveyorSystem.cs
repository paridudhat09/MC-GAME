using System;
using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.UI;
using ScrapRecyclingFactoryTycoon.Utils;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Pooled conveyor belt moving scrap items cleanly along exact track centerlines around
    /// corners and through timed FactoryMachines, queueing cleanly behind active machines and
    /// running timed batch packing at the Export Sell Dock.
    /// </summary>
    public class ConveyorSystem : MonoBehaviour
    {
        [Header("Belt Configuration")]
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private FactoryMachine[] _machines;
        [SerializeField] private Transform _sellDropPoint;
        [SerializeField] private WorldStationBadge _sellBadge;
        [SerializeField] private ExportDeliveryTruck _exportTruck;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;
        [SerializeField] private Material _scrapBaseMaterial;
        [SerializeField] private Material _crateMaterial;
        [SerializeField] private Material _metalMaterial;
        [SerializeField] private Material _ecoMaterial;
        [SerializeField] private Material _beltSurfaceMaterial;

        [Header("Pooling & Speed")]
        [SerializeField] private float _baseSpeed = 2.6f;
        [SerializeField] private float _minItemSpacing = 0.56f;
        [SerializeField] private float _baseSellDuration = 0.85f;
        [SerializeField] private int _maxActiveItems = 36;
        [SerializeField] private int _prewarmPoolSize = 24;
        [SerializeField] private float _ambientSpawnInterval = 2.6f;

        private ObjectPool<ScrapItemView> _pool;
        private readonly List<ScrapItemView> _activeItems = new List<ScrapItemView>();
        private float _spawnTimer;
        private int _spawnCounter;
        private float _beltUvOffset;
        private float _sellBounceTimer;
        private ExportPackerStation _exportPacker;

        // Timed Sell Dock Queue
        private int _sellQueuedCount;
        private double _sellQueuedCoins;
        private float _sellTimer;
        private float _sellDurationCurrent;
        private bool _sellCycleRunning;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        public int ActiveItemCount => _activeItems.Count;

        private void Awake()
        {
            _pool = new ObjectPool<ScrapItemView>(CreatePooledScrap, transform, _prewarmPoolSize);
            if (_sellBadge != null)
                _sellBadge.SetClickHandler(TriggerManualSellCycle);
            if (_sellDropPoint != null)
                _exportPacker = _sellDropPoint.GetComponent<ExportPackerStation>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            var gmData = GameManager.Instance != null ? GameManager.Instance.Data : null;
            int buildStep = gmData != null ? gmData.starterBuildStep : 2;
            bool isAuto = gmData != null && gmData.automationUnlocked;

            if (buildStep < 1 || _waypoints == null || _waypoints.Length < 2)
                return;

            float boostMult = EconomyManager.Instance != null && EconomyManager.Instance.Is2xBoostActive ? 1.5f : 1f;
            float loaderMult = 1f;
            if (EconomyManager.Instance != null)
            {
                var loaderEntry = EconomyManager.Instance.GetWorkerEntry("loader");
                if (loaderEntry != null && loaderEntry.unlocked)
                    loaderMult += Mathf.Min(1.2f, Math.Max(1, loaderEntry.level) * 0.06f);
            }
            float speed = _baseSpeed * boostMult * loaderMult;
            float dt = Time.deltaTime;

            if (_beltSurfaceMaterial != null && (isAuto || _activeItems.Count > 0))
            {
                _beltUvOffset = (_beltUvOffset + speed * dt * 0.65f) % 10f;
                Vector2 offset = new Vector2(0f, -_beltUvOffset);
                _beltSurfaceMaterial.SetTextureOffset(BaseMapId, offset);
                _beltSurfaceMaterial.SetTextureOffset(MainTexId, offset);
            }

            if (_sellDropPoint != null && _sellBounceTimer > 0f)
            {
                _sellBounceTimer -= dt;
                if (_exportPacker == null)
                {
                    float s = 1f + Mathf.Sin(Mathf.Max(0f, _sellBounceTimer) * 20f) * 0.08f;
                    _sellDropPoint.localScale = new Vector3(s, s, s);
                    if (_sellBounceTimer <= 0f)
                        _sellDropPoint.localScale = Vector3.one;
                }
            }

            if (isAuto)
            {
                _spawnTimer += dt;
                if (_spawnTimer >= _ambientSpawnInterval)
                {
                    _spawnTimer = 0f;
                    TrySpawnScrap();
                }
            }

            StepConveyorItems(speed, dt);
            UpdateSellDock(dt, isAuto);
        }

        private void StepConveyorItems(float speed, float dt)
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ScrapItemView item = _activeItems[i];
                if (item == null)
                {
                    _activeItems.RemoveAt(i);
                    continue;
                }

                // Held inside a FactoryMachine processing chamber until timer finishes
                if (item.IsBeingProcessed)
                    continue;

                int wp = item.WaypointIndex;
                if (wp >= _waypoints.Length)
                {
                    EnqueueItemForSell(item, i);
                    continue;
                }

                // Move directly along exact belt surface centerline (no +Y sky floating!)
                Vector3 wpPos = _waypoints[wp].position;
                Vector3 targetPos = new Vector3(wpPos.x, wpPos.y, wpPos.z);
                Vector3 currPos = item.transform.position;
                Vector3 toTarget = targetPos - currPos;
                float distToTarget = toTarget.magnitude;

                // Keep neat conveyor spacing behind any queued/processing item ahead on this waypoint
                if (IsBlockedByItemAhead(i, wp, currPos, targetPos, distToTarget))
                    continue;

                if (distToTarget > 0.01f)
                {
                    Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
                    if (flatDir.sqrMagnitude > 0.0004f)
                    {
                        Quaternion desired = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                        item.transform.rotation = Quaternion.Slerp(item.transform.rotation, desired, dt * 12f);
                    }
                    item.transform.position = Vector3.MoveTowards(currPos, targetPos, speed * dt);
                }

                if ((item.transform.position - targetPos).sqrMagnitude < 0.008f)
                {
                    FactoryMachine machine = FindUnlockedMachineAtWaypoint(wp);
                    if (machine != null)
                    {
                        machine.TryProcessItem(item);
                    }
                    else
                    {
                        item.WaypointIndex++;
                    }
                }
            }
        }

        private bool IsBlockedByItemAhead(int selfIndex, int wp, Vector3 currPos, Vector3 targetPos, float selfDistToTarget)
        {
            for (int j = 0; j < _activeItems.Count; j++)
            {
                if (j == selfIndex) continue;
                var other = _activeItems[j];
                if (other == null || other.WaypointIndex != wp) continue;

                float otherDist = Vector3.Distance(other.transform.position, targetPos);
                if (otherDist < selfDistToTarget)
                {
                    float minGap = other.IsBeingProcessed ? _minItemSpacing * 1.45f : _minItemSpacing;
                    if (Vector3.Distance(currPos, other.transform.position) < minGap)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Spawns one pooled scrap item onto the start of the conveyor if capacity permits.
        /// </summary>
        public bool TrySpawnScrap(float forwardOffset = 0f)
        {
            var gmData = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (gmData != null && gmData.starterBuildStep < 1)
                return false;
            if (_waypoints == null || _waypoints.Length == 0 || _activeItems.Count >= _maxActiveItems)
                return false;

            Vector3 startPos = _waypoints[0].position;
            if (forwardOffset > 0.01f && _waypoints.Length > 1)
            {
                Vector3 dir = (_waypoints[1].position - startPos);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    startPos += dir.normalized * Mathf.Min(forwardOffset, dir.magnitude * 0.55f);
            }

            ScrapItemView item = _pool.Get();
            item.transform.position = startPos;
            item.ResetForSpawn(_spawnCounter++);
            item.WaypointIndex = _waypoints.Length > 1 ? 1 : 0;
            _activeItems.Add(item);
            return true;
        }

        /// <summary>
        /// Clears all in-flight conveyor scrap items back into the pool (used during progress reset).
        /// </summary>
        public void ClearAllItems()
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                if (_activeItems[i] != null)
                {
                    _activeItems[i].IsBeingProcessed = false;
                    _pool?.Release(_activeItems[i]);
                }
            }
            _activeItems.Clear();
            _spawnTimer = 0f;
            _sellQueuedCount = 0;
            _sellQueuedCoins = 0.0;
            _sellTimer = 0f;
            _sellCycleRunning = false;
            UpdateSellBadge(false);
        }

        /// <summary>
        /// Spawns a neatly spaced burst of scrap pieces along the intake conveyor straightaway.
        /// </summary>
        public int SpawnBurst(int count)
        {
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                if (TrySpawnScrap(i * 0.42f))
                    spawned++;
            }
            return spawned;
        }

        /// <summary>
        /// Starts a manual export pack & sell cycle when items wait in Export Bin.
        /// </summary>
        public void TriggerManualSellCycle()
        {
            if (_sellQueuedCount <= 0)
            {
                _sellBounceTimer = 0.16f;
                return;
            }

            if (!_sellCycleRunning)
            {
                _sellCycleRunning = true;
                _sellTimer = 0f;
                _sellDurationCurrent = GetEffectiveSellDuration();
            }
            else
            {
                // Small interactive nudge while packing
                _sellTimer = Mathf.Min(_sellDurationCurrent, _sellTimer + _sellDurationCurrent * 0.16f);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        private void EnqueueItemForSell(ScrapItemView item, int activeIndex)
        {
            _activeItems.RemoveAt(activeIndex);

            double rate = EconomyManager.Instance != null ? EconomyManager.Instance.TotalIncomePerSec : 4.0;
            int dockLvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel("dock_packer") : 0;
            double dockBonus = 1.0 + dockLvl * 0.05;
            double packetCoins = Math.Max(1.0, Math.Round(rate * 0.55 * item.ValueMultiplier * dockBonus));

            _sellQueuedCount++;
            _sellQueuedCoins += packetCoins;
            _pool.Release(item);

            if (_sellQueuedCount >= 12 && !_sellCycleRunning)
            {
                _sellCycleRunning = true;
                _sellTimer = 0f;
                _sellDurationCurrent = GetEffectiveSellDuration();
            }
        }

        private void UpdateSellDock(float dt, bool isAuto)
        {
            bool hasPackerWorker = false;
            if (EconomyManager.Instance != null)
            {
                var pEntry = EconomyManager.Instance.GetWorkerEntry("packer_bot");
                hasPackerWorker = pEntry != null && pEntry.unlocked;
            }
            bool autoPack = isAuto || hasPackerWorker;

            if (autoPack && _sellQueuedCount > 0 && !_sellCycleRunning)
            {
                _sellCycleRunning = true;
                _sellTimer = 0f;
                _sellDurationCurrent = GetEffectiveSellDuration();
            }

            if (_sellCycleRunning)
            {
                _sellTimer += dt;
                if (_sellTimer >= _sellDurationCurrent)
                {
                    CompleteSellBatch();
                }
            }

            UpdateSellBadge(autoPack);
        }

        private void CompleteSellBatch()
        {
            double payout = Math.Max(1.0, Math.Round(_sellQueuedCoins));
            Vector3 popupPos = _sellDropPoint != null
                ? _sellDropPoint.position + Vector3.up * 2.45f
                : transform.position + Vector3.up * 1.8f;

            int soldCount = _sellQueuedCount;
            if (soldCount > 0)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddCoins(payout);
                    GameManager.Instance.SaveNow();
                }

                OrderManager.Instance?.NotifyScrapDelivered(soldCount);
                if (_exportTruck != null)
                    _exportTruck.NotifyBatchPacked(soldCount, payout);

                if (_floatingSpawner != null)
                    _floatingSpawner.SpawnCoinPopup(popupPos, payout);

                if (FactoryVfxController.Instance != null)
                    FactoryVfxController.Instance.PlayMachineBurst(popupPos - Vector3.up * 1.1f, new Color(0.24f, 0.92f, 0.50f));

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCue("pack_stamp");
                    AudioManager.Instance.PlayCue("collect");
                }
            }

            _sellQueuedCount = 0;
            _sellQueuedCoins = 0.0;
            _sellTimer = 0f;
            _sellCycleRunning = false;
            _sellBounceTimer = 0.24f;
            if (_exportPacker != null)
                _exportPacker.TriggerPackBounce();
        }

        private float GetEffectiveSellDuration()
        {
            float mult = 1f;
            if (EconomyManager.Instance != null)
            {
                var dockData = EconomyManager.Instance.GetMachineData("dock_packer");
                int dockLvl = EconomyManager.Instance.GetMachineLevel("dock_packer");
                if (dockData != null && dockLvl > 0)
                    mult *= dockData.GetSpeedAtLevel(dockLvl);

                var packerWorker = EconomyManager.Instance.GetWorkerData("packer_bot");
                var pEntry = EconomyManager.Instance.GetWorkerEntry("packer_bot");
                if (packerWorker != null && pEntry != null && pEntry.unlocked)
                    mult *= Mathf.Max(1.1f, packerWorker.GetSpeed(Mathf.Max(1, pEntry.level)) * 0.48f);

                var seller = EconomyManager.Instance.GetWorkerData("seller");
                var entry = EconomyManager.Instance.GetWorkerEntry("seller");
                if (seller != null && entry != null && entry.unlocked)
                    mult *= Mathf.Max(1.1f, seller.GetSpeed(Mathf.Max(1, entry.level)) * 0.5f);

                if (EconomyManager.Instance.Is2xBoostActive) mult *= 1.6f;
            }
            return Mathf.Clamp(_baseSellDuration / mult, 0.22f, _baseSellDuration);
        }

        private void UpdateSellBadge(bool autoPack)
        {
            if (_sellBadge == null) return;
            int dockLvl = EconomyManager.Instance != null ? EconomyManager.Instance.GetMachineLevel("dock_packer") : 0;

            if (_sellCycleRunning && _sellDurationCurrent > 0.01f)
            {
                float ratio = Mathf.Clamp01(_sellTimer / _sellDurationCurrent);
                _sellBadge.SetDisplay($"PACKING ({_sellQueuedCount})", ratio, true, new Color(0.22f, 0.90f, 0.46f));
            }
            else if (_sellQueuedCount > 0 && !autoPack)
            {
                _sellBadge.SetDisplay($"3. PACK & SELL (x{_sellQueuedCount})", 1f, true, new Color(1f, 0.80f, 0.18f));
            }
            else
            {
                string readyTxt = dockLvl > 0 ? $"PACKER LV.{dockLvl}" : "3. PACK & SELL";
                _sellBadge.SetDisplay(readyTxt, 0f, false, Color.white);
            }
        }

        private FactoryMachine FindUnlockedMachineAtWaypoint(int wp)
        {
            if (_machines == null) return null;
            for (int i = 0; i < _machines.Length; i++)
            {
                var m = _machines[i];
                if (m != null && m.IsUnlocked && m.WaypointIndex == wp)
                    return m;
            }
            return null;
        }

        private ScrapItemView CreatePooledScrap()
        {
            var go = new GameObject("PooledScrap");
            var view = go.AddComponent<ScrapItemView>();
            view.InitializeVisuals(_scrapBaseMaterial, _crateMaterial, _metalMaterial, _ecoMaterial);
            return view;
        }
    }
}

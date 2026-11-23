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
    /// Pooled conveyor belt moving scrap items smoothly across waypoints and through
    /// unlocked FactoryMachines, selling finished packages with floating coin feedback.
    /// </summary>
    public class ConveyorSystem : MonoBehaviour
    {
        [Header("Belt Configuration")]
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private FactoryMachine[] _machines;
        [SerializeField] private Transform _sellDropPoint;
        [SerializeField] private FloatingTextSpawner _floatingSpawner;
        [SerializeField] private Material _scrapBaseMaterial;
        [SerializeField] private Material _crateMaterial;
        [SerializeField] private Material _metalMaterial;
        [SerializeField] private Material _ecoMaterial;
        [SerializeField] private Material _beltSurfaceMaterial;

        [Header("Pooling & Speed")]
        [SerializeField] private float _baseSpeed = 2.6f;
        [SerializeField] private int _maxActiveItems = 36;
        [SerializeField] private int _prewarmPoolSize = 24;
        [SerializeField] private float _ambientSpawnInterval = 2.4f;

        private ObjectPool<ScrapItemView> _pool;
        private readonly List<ScrapItemView> _activeItems = new List<ScrapItemView>();
        private float _spawnTimer;
        private int _spawnCounter;
        private float _beltUvOffset;
        private float _sellBounceTimer;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        public int ActiveItemCount => _activeItems.Count;

        private void Awake()
        {
            _pool = new ObjectPool<ScrapItemView>(CreatePooledScrap, transform, _prewarmPoolSize);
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
            float speed = _baseSpeed * boostMult;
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
                float s = 1f + Mathf.Sin(Mathf.Max(0f, _sellBounceTimer) * 20f) * 0.08f;
                _sellDropPoint.localScale = new Vector3(s, s, s);
                if (_sellBounceTimer <= 0f)
                    _sellDropPoint.localScale = Vector3.one;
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

            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ScrapItemView item = _activeItems[i];
                if (item == null)
                {
                    _activeItems.RemoveAt(i);
                    continue;
                }

                int wp = item.WaypointIndex;
                if (wp >= _waypoints.Length)
                {
                    CompleteAndRecycle(item, i);
                    continue;
                }

                Vector3 targetPos = _waypoints[wp].position + new Vector3(0f, 0.28f, 0f);
                item.transform.position = Vector3.MoveTowards(item.transform.position, targetPos, speed * dt);

                if ((item.transform.position - targetPos).sqrMagnitude < 0.008f)
                {
                    FactoryMachine machine = FindUnlockedMachineAtWaypoint(wp);
                    if (machine != null)
                    {
                        if (machine.TryProcessItem(item))
                        {
                            item.WaypointIndex++;
                        }
                    }
                    else
                    {
                        item.WaypointIndex++;
                    }
                }
            }
        }

        /// <summary>
        /// Spawns one pooled scrap item onto the start of the conveyor if capacity permits.
        /// </summary>
        public bool TrySpawnScrap()
        {
            var gmData = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (gmData != null && gmData.starterBuildStep < 1)
                return false;
            if (_waypoints == null || _waypoints.Length == 0 || _activeItems.Count >= _maxActiveItems)
                return false;

            ScrapItemView item = _pool.Get();
            item.transform.position = _waypoints[0].position + new Vector3(0f, 0.28f, 0f);
            item.ResetForSpawn(_spawnCounter++);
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
                    _pool?.Release(_activeItems[i]);
            }
            _activeItems.Clear();
            _spawnTimer = 0f;
        }

        /// <summary>
        /// Spawns a burst of scrap pieces (e.g. truck tap or Auto-Collect).
        /// </summary>
        public int SpawnBurst(int count)
        {
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                if (TrySpawnScrap())
                    spawned++;
            }
            return spawned;
        }

        private void CompleteAndRecycle(ScrapItemView item, int activeIndex)
        {
            _activeItems.RemoveAt(activeIndex);

            double rate = EconomyManager.Instance != null ? EconomyManager.Instance.TotalIncomePerSec : 4.0;
            double packetCoins = Math.Max(1.0, Math.Round(rate * 0.55 * item.ValueMultiplier));

            if (GameManager.Instance != null)
                GameManager.Instance.AddCoins(packetCoins);

            if (_floatingSpawner != null)
            {
                Vector3 popupPos = _sellDropPoint != null ? _sellDropPoint.position + Vector3.up * 2.25f : item.transform.position + Vector3.up * 1.8f;
                _floatingSpawner.SpawnCoinPopup(popupPos, packetCoins);
            }

            _sellBounceTimer = 0.22f;
            _pool.Release(item);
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

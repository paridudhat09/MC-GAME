using System.Collections.Generic;
using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Moves pooled ScrapItems along waypoints and processes them through linked MachineControllers.
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        [Header("Belt Path")]
        public Transform[] Waypoints;
        public float BaseBeltSpeed = 2.4f;
        public int MaxActiveItems = 40;

        [Header("Machines Along Belt (matched to waypoint index)")]
        public MachineController Sorter;
        public int SorterWaypoint = 1;
        public MachineController Shredder;
        public int ShredderWaypoint = 2;
        public MachineController Press;
        public int PressWaypoint = 3;
        public MachineController Packer;
        public int PackerWaypoint = 4;

        private readonly List<ScrapItem> _activeItems = new List<ScrapItem>();
        private readonly Queue<ScrapItem> _pool = new Queue<ScrapItem>();

        public int ActiveCount => _activeItems.Count;

        private void Update()
        {
            if (Waypoints == null || Waypoints.Length < 2) return;

            float mult = GameManager.Instance != null ? GameManager.Instance.GlobalSpeedMultiplier : 1f;
            float speed = BaseBeltSpeed * mult;

            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ScrapItem item = _activeItems[i];
                if (item == null) { _activeItems.RemoveAt(i); continue; }

                int wp = item.CurrentWaypointIndex;
                if (wp >= Waypoints.Length)
                {
                    SellAndDespawn(item, i);
                    continue;
                }

                Transform target = Waypoints[wp];
                Vector3 targetPos = target.position + Vector3.up * 0.35f;
                item.transform.position = Vector3.MoveTowards(item.transform.position, targetPos, speed * Time.deltaTime);

                if (Vector3.Distance(item.transform.position, targetPos) < 0.08f)
                {
                    MachineController m = GetMachineAtWaypoint(wp);
                    if (m != null)
                    {
                        if (m.CanProcess())
                        {
                            m.HasBottleneck = false;
                            item.AdvanceProcessStage(m.OutputStage);
                            item.CurrentWaypointIndex++;
                        }
                        else
                        {
                            m.HasBottleneck = true;
                        }
                    }
                    else
                    {
                        item.CurrentWaypointIndex++;
                    }
                }
            }
        }

        public bool SpawnItem(ScrapType type)
        {
            if (_activeItems.Count >= MaxActiveItems || Waypoints == null || Waypoints.Length == 0)
                return false;

            ScrapItem item = _pool.Count > 0 ? _pool.Dequeue() : CreateNewPooledItem();
            item.gameObject.SetActive(true);
            item.transform.position = Waypoints[0].position + Vector3.up * 0.35f;
            item.Initialize(type);
            _activeItems.Add(item);
            return true;
        }

        private ScrapItem CreateNewPooledItem()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ScrapItem";
            go.transform.SetParent(transform);
            Destroy(go.GetComponent<Collider>());
            return go.AddComponent<ScrapItem>();
        }

        private MachineController GetMachineAtWaypoint(int wp)
        {
            if (wp == SorterWaypoint && Sorter != null) return Sorter;
            if (wp == ShredderWaypoint && Shredder != null) return Shredder;
            if (wp == PressWaypoint && Press != null) return Press;
            if (wp == PackerWaypoint && Packer != null) return Packer;
            return null;
        }

        private void SellAndDespawn(ScrapItem item, int index)
        {
            double value = item.GetSellValue();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(value, item.transform.position, true);
            }
            item.gameObject.SetActive(false);
            _activeItems.RemoveAt(index);
            _pool.Enqueue(item);
        }
    }
}

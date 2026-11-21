using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Utils
{
    /// <summary>
    /// Lightweight zero-GC generic MonoBehaviour object pool for conveyor scrap items and floating texts.
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly Queue<T> _available = new Queue<T>();
        private readonly Func<T> _factory;
        private readonly Transform _parent;

        public int AvailableCount => _available.Count;

        public ObjectPool(Func<T> factory, Transform parent, int prewarmCount = 0)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _parent = parent;

            for (int i = 0; i < prewarmCount; i++)
            {
                T inst = CreateInstance();
                inst.gameObject.SetActive(false);
                _available.Enqueue(inst);
            }
        }

        public T Get()
        {
            T item = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            if (_parent != null && item.transform.parent != _parent)
                item.transform.SetParent(_parent, false);
            _available.Enqueue(item);
        }

        private T CreateInstance()
        {
            T inst = _factory();
            if (_parent != null && inst != null)
                inst.transform.SetParent(_parent, false);
            return inst;
        }
    }
}

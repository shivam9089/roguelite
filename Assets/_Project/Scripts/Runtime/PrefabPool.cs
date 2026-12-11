using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>Stack-based pool for one prefab. Usually created on demand by <see cref="PoolRegistry"/>.</summary>
    public class PrefabPool : MonoBehaviour
    {
        [SerializeField] Poolable prefab;
        [SerializeField, Min(0)] int prewarm;

        readonly Stack<Poolable> free = new();

        public Poolable Prefab => prefab;
        public int CreatedCount { get; private set; }

        /// <summary>Call before the GameObject becomes active.</summary>
        public void Initialize(Poolable sourcePrefab) => prefab = sourcePrefab;

        void Awake() => Prewarm(prewarm);

        public void Prewarm(int count)
        {
            for (int i = free.Count; i < count; i++) free.Push(Create());
        }

        Poolable Create()
        {
            var item = Instantiate(prefab, transform);
            item.gameObject.SetActive(false);
            item.Owner = this;
            CreatedCount++;
            return item;
        }

        public T Get<T>(Vector3 position, Quaternion rotation) where T : Component
        {
            var item = free.Count > 0 ? free.Pop() : Create();
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            return item.GetComponent<T>();
        }

        internal void Return(Poolable item)
        {
            if (!item.gameObject.activeSelf) return; // already returned
            item.gameObject.SetActive(false);
            free.Push(item);
        }
    }
}

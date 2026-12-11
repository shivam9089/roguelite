using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>Simple stack-based pool. Objects return themselves via <see cref="Poolable.Release"/>.</summary>
    public class PrefabPool : MonoBehaviour
    {
        [SerializeField] Poolable prefab;
        [SerializeField, Min(0)] int prewarm = 20;

        readonly Stack<Poolable> free = new();

        public int CreatedCount { get; private set; }

        void Awake()
        {
            for (int i = 0; i < prewarm; i++) free.Push(Create());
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

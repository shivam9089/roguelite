using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>
    /// One pool per prefab, created lazily. Lets ScriptableObjects and prefabs reference other prefabs
    /// (e.g. a wave referencing enemy prefabs) without needing scene references to pool objects.
    /// </summary>
    public static class PoolRegistry
    {
        static readonly Dictionary<Poolable, PrefabPool> Pools = new();
        static Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Pools.Clear();
            root = null;
        }

        public static T Spawn<T>(Poolable prefab, Vector3 position, Quaternion rotation) where T : Component =>
            GetPool(prefab).Get<T>(position, rotation);

        public static void Prewarm(Poolable prefab, int count) => GetPool(prefab).Prewarm(count);

        public static PrefabPool GetPool(Poolable prefab)
        {
            // Unity-null check: pools die with their scene, so stale entries are recreated.
            if (Pools.TryGetValue(prefab, out var pool) && pool != null) return pool;

            if (root == null) root = new GameObject("[Pools]").transform;
            var go = new GameObject($"Pool: {prefab.name}");
            go.SetActive(false);
            go.transform.SetParent(root);
            pool = go.AddComponent<PrefabPool>();
            pool.Initialize(prefab);
            go.SetActive(true);

            Pools[prefab] = pool;
            return pool;
        }
    }
}

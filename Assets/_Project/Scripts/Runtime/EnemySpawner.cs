using UnityEngine;

namespace Roguelite
{
    /// <summary>Placeholder spawner with a difficulty ramp. Replaced by ScriptableObject waves in week 3.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] PrefabPool enemyPool;
        [SerializeField] Health player;
        [SerializeField] float arenaHalfSize = 13f;
        [SerializeField] float minDistanceFromPlayer = 8f;
        [SerializeField] float startInterval = 1.4f;
        [SerializeField] float minInterval = 0.3f;
        [SerializeField] float intervalDecreasePerSecond = 0.015f;
        [SerializeField] int maxAlive = 60;

        float elapsed, nextSpawnTime;

        void Update()
        {
            if (player == null || player.IsDead) return;
            elapsed += Time.deltaTime;
            if (Time.time < nextSpawnTime || EnemyChaser.Active.Count >= maxAlive) return;

            nextSpawnTime = Time.time + Mathf.Max(minInterval, startInterval - elapsed * intervalDecreasePerSecond);
            Spawn();
        }

        void Spawn()
        {
            Vector3 position = Vector3.zero;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                position = RandomEdgePoint();
                if ((position - player.transform.position).sqrMagnitude > minDistanceFromPlayer * minDistanceFromPlayer) break;
            }
            enemyPool.Get<EnemyChaser>(position, Quaternion.identity).Init(player);
        }

        Vector3 RandomEdgePoint()
        {
            float along = Random.Range(-arenaHalfSize, arenaHalfSize);
            float edge = Random.value < 0.5f ? -arenaHalfSize : arenaHalfSize;
            return Random.value < 0.5f ? new Vector3(along, 0f, edge) : new Vector3(edge, 0f, along);
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Roguelite
{
    /// <summary>
    /// Runs waves from a <see cref="WaveSequence"/>: intermission, spawn every group, wait until all are dead,
    /// raise <see cref="WaveCompleted"/>, then wait for <see cref="StartNextWave"/> (called after the upgrade pick).
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] WaveSequence sequence;
        [SerializeField] Health player;
        [SerializeField] float arenaHalfSize = 13.5f;
        [SerializeField] float minDistanceFromPlayer = 8f;
        [SerializeField] float intermission = 2f;

        public int WaveNumber { get; private set; }
        public bool WaveInProgress { get; private set; }
        public float IntermissionRemaining { get; private set; }

        public event Action<int> WaveStarted;
        public event Action<int> WaveCompleted;

        int spawnsPending;

        void Start()
        {
            foreach (var wave in sequence.waves)
                foreach (var group in wave.groups)
                    PoolRegistry.Prewarm(group.enemyPrefab, 8);

            player.Died += _ => StopAllCoroutines();
            StartNextWave();
        }

        public void StartNextWave()
        {
            if (WaveInProgress || player.IsDead) return;
            StartCoroutine(RunWave(WaveNumber + 1));
        }

        IEnumerator RunWave(int number)
        {
            WaveInProgress = true;
            WaveNumber = number;

            for (IntermissionRemaining = intermission; IntermissionRemaining > 0f; IntermissionRemaining -= Time.deltaTime)
                yield return null;
            IntermissionRemaining = 0f;

            var (wave, healthMultiplier, countMultiplier) = sequence.Resolve(number);
            WaveStarted?.Invoke(number);

            spawnsPending = 0;
            foreach (var group in wave.groups)
            {
                int count = Mathf.CeilToInt(group.count * countMultiplier);
                spawnsPending += count;
                StartCoroutine(SpawnGroupRoutine(group, count, healthMultiplier));
            }

            yield return new WaitUntil(() => spawnsPending == 0 && Enemy.Active.Count == 0);

            WaveInProgress = false;
            WaveCompleted?.Invoke(number);
        }

        IEnumerator SpawnGroupRoutine(SpawnGroup group, int count, float healthMultiplier)
        {
            for (float t = 0f; t < group.delay; t += Time.deltaTime) yield return null; // no WaitForSeconds garbage
            for (int i = 0; i < count; i++)
            {
                var enemy = PoolRegistry.Spawn<Enemy>(group.enemyPrefab, FindSpawnPoint(), Quaternion.identity);
                enemy.Init(player, healthMultiplier);
                spawnsPending--;
                if (i < count - 1)
                    for (float t = 0f; t < group.interval; t += Time.deltaTime) yield return null;
            }
        }

        Vector3 FindSpawnPoint()
        {
            Vector3 point = Vector3.zero;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float along = Random.Range(-arenaHalfSize, arenaHalfSize);
                float edge = Random.value < 0.5f ? -arenaHalfSize : arenaHalfSize;
                point = Random.value < 0.5f ? new Vector3(along, 0f, edge) : new Vector3(edge, 0f, along);
                if ((point - player.transform.position).sqrMagnitude > minDistanceFromPlayer * minDistanceFromPlayer) break;
            }
            return NavMesh.SamplePosition(point, out var hit, 3f, NavMesh.AllAreas) ? hit.position : point;
        }
    }
}

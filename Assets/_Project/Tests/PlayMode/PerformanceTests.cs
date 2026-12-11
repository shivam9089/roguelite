using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Roguelite.Tests
{
    /// <summary>
    /// Heavy combat (40+ enemies, triple shot, hits, deaths, damage numbers, particles) must not allocate
    /// managed memory every frame: steady-state GC allocations cause garbage collection hitches, which are
    /// especially visible in WebGL builds.
    /// </summary>
    public class PerformanceTests
    {
        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator HeavyCombat_HasNoSteadyStateGcAllocations()
        {
            yield return SceneManager.LoadSceneAsync("Arena");
            yield return null;
            Time.captureFramerate = 60; // fixed 1/60s per frame, so combat plays out at real game speed

            var director = Object.FindAnyObjectByType<WaveDirector>();
            director.StopAllCoroutines();
            var player = Object.FindAnyObjectByType<PlayerController>();
            player.enabled = false;
            var playerHealth = player.GetComponent<Health>();
            playerHealth.IsInvulnerable = true;
            player.GetComponent<PlayerStats>().Apply(StatType.ExtraProjectiles, 2f);
            player.GetComponent<PlayerStats>().Apply(StatType.FireRate, 1f);
            var weapon = player.GetComponent<Weapon>();

#if UNITY_EDITOR
            Poolable Load(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{n}.prefab").GetComponent<Poolable>();
            var prefabs = new[] { Load("Enemy_Chaser"), Load("Enemy_Chaser"), Load("Enemy_Ranged"), Load("Enemy_Tank") };
#else
            Poolable[] prefabs = null;
#endif
            void TopUpEnemies()
            {
                while (Enemy.Active.Count < 40)
                {
                    float angle = Random.value * Mathf.PI * 2f;
                    var pos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 12f;
                    PoolRegistry.Spawn<Enemy>(prefabs[Random.Range(0, prefabs.Length)], pos, Quaternion.identity).Init(playerHealth);
                }
            }

            void Fight()
            {
                TopUpEnemies();
                Enemy nearest = null;
                float best = float.MaxValue;
                foreach (var e in Enemy.Active)
                {
                    float d = (e.transform.position - player.transform.position).sqrMagnitude;
                    if (d < best) { best = d; nearest = e; }
                }
                var target = nearest.transform.position - player.transform.position;
                target.y = 0f;
                player.transform.rotation = Quaternion.LookRotation(target);
                weapon.TryFire();
            }

            // Baseline: the editor + test runner allocate a little every frame on their own (~300 B, measured
            // with every game system disabled). Measure it here so only the game's own allocations are judged.
            long baseline;
            using (var idle = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                var idleSamples = new List<long>();
                for (int i = 0; i < 120; i++) { yield return null; idleSamples.Add(idle.LastValue); }
                idleSamples.Sort();
                baseline = idleSamples[idleSamples.Count / 2];
            }

            // Warm-up: fill every pool, grow every list, generate every glyph, JIT every path.
            for (int i = 0; i < 300; i++) { Fight(); yield return null; }

            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var samples = new List<long>();
            for (int i = 0; i < 240; i++)
            {
                Fight();
                yield return null;
                samples.Add(recorder.LastValue);
            }

            samples.Sort();
            long median = samples[samples.Count / 2];
            long p90 = samples[(int)(samples.Count * 0.9f)];
            int kills = Object.FindAnyObjectByType<GameSession>().Kills;
            Debug.Log($"[Perf] GC alloc per frame: baseline {baseline} B, combat median {median} B, p90 {p90} B, max {samples.Last()} B, kills {kills}");

            Assert.Greater(kills, 20, "Stress test should involve lots of hits and deaths");
            // Spawning top-ups may allocate occasionally; the typical combat frame must add (almost) nothing.
            Assert.LessOrEqual(median - baseline, 128, $"Combat adds {median - baseline} B per frame over the {baseline} B baseline");
        }
    }
}

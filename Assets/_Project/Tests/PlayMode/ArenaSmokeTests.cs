using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Roguelite.Tests
{
    /// <summary>Loads the real Arena scene and checks the core loop end to end.</summary>
    public class ArenaSmokeTests
    {
        PlayerController player;
        Health playerHealth;
        WaveDirector director;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Arena");
            player = Object.FindAnyObjectByType<PlayerController>();
            playerHealth = player.GetComponent<Health>();
            director = Object.FindAnyObjectByType<WaveDirector>();
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        static Poolable LoadPrefab(string name)
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab").GetComponent<Poolable>();
#else
            return null;
#endif
        }

        /// <summary>Stops wave spawning so a test controls exactly which enemies exist.</summary>
        void DisableWaves() => director.StopAllCoroutines();

        Enemy Spawn(string prefab, Vector3 position)
        {
            var enemy = PoolRegistry.Spawn<Enemy>(LoadPrefab(prefab), position, Quaternion.identity);
            enemy.Init(playerHealth);
            return enemy;
        }

        [UnityTest]
        public IEnumerator FirstWave_SpawnsEnemies_OnNavMesh_ThatApproachPlayer()
        {
            for (float t = 0; t < 6f && Enemy.Active.Count == 0; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1, director.WaveNumber);
            Assert.Greater(Enemy.Active.Count, 0, "No enemies spawned");

            var enemy = Enemy.Active[0];
            Assert.IsTrue(enemy.Agent.isOnNavMesh, "Enemy is not on the NavMesh");

            float before = Vector3.Distance(enemy.transform.position, player.transform.position);
            yield return new WaitForSeconds(0.75f);
            float after = Vector3.Distance(enemy.transform.position, player.transform.position);
            Assert.Less(after, before, "Enemy is not moving toward the player");
        }

        [UnityTest]
        public IEnumerator Chaser_PathsAroundCover_ToReachPlayer()
        {
            DisableWaves();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position = new Vector3(0f, 0f, 8f);       // behind the north cover wall (z = 11)
            var enemy = Spawn("Enemy_Chaser", new Vector3(0f, 0f, 13.5f)); // directly on the other side

            for (float t = 0; t < 8f && playerHealth.Current >= playerHealth.Max; t += Time.deltaTime) yield return null;
            Assert.Less(playerHealth.Current, playerHealth.Max, "Chaser never reached the player around the cover");
        }

        [UnityTest]
        public IEnumerator Weapon_KillsEnemy_InFront()
        {
            DisableWaves();
            player.enabled = false; // no input in tests; drive the weapon directly
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var enemy = Spawn("Enemy_Chaser", new Vector3(0f, 0f, 6f));
            enemy.enabled = false; // stand still
            var enemyHealth = enemy.GetComponent<Health>();

            int kills = 0;
            Enemy.Killed += _ => kills++;

            var weapon = player.GetComponent<Weapon>();
            for (float t = 0; t < 2f && !enemyHealth.IsDead; t += Time.deltaTime)
            {
                weapon.TryFire();
                yield return null;
            }

            Assert.IsTrue(enemyHealth.IsDead, "Enemy survived 2s of fire");
            Assert.AreEqual(1, kills);
            Assert.IsFalse(enemy.gameObject.activeSelf, "Dead enemy was not returned to the pool");
        }

        [UnityTest]
        public IEnumerator RangedEnemy_KeepsDistance_AndShootsPlayer()
        {
            DisableWaves();
            player.enabled = false;
            player.transform.position = Vector3.zero;
            var enemy = Spawn("Enemy_Ranged", new Vector3(8f, 0f, 0f));

            for (float t = 0; t < 5f && playerHealth.Current >= playerHealth.Max; t += Time.deltaTime) yield return null;

            Assert.Less(playerHealth.Current, playerHealth.Max, "Ranged enemy never hit the player");
            Assert.Greater(Vector3.Distance(enemy.transform.position, player.transform.position), 3f, "Ranged enemy walked into melee");
        }

        [UnityTest]
        public IEnumerator ClearingWave_OffersUpgrades_ThenStartsNextWave()
        {
            player.enabled = false;
            playerHealth.IsInvulnerable = true;
            var upgrades = Object.FindAnyObjectByType<UpgradeSystem>();

            // Kill everything as it spawns until wave 1 is cleared (uses realtime because the offer pauses the game).
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!upgrades.IsOffering && Time.realtimeSinceStartup < deadline)
            {
                foreach (var e in Enemy.Active.ToArray()) e.GetComponent<Health>().TakeDamage(9999f);
                yield return null;
            }

            Assert.IsTrue(upgrades.IsOffering, "Upgrade offer never appeared after clearing wave 1");
            Assert.AreEqual(3, upgrades.CurrentOffer.Count);
            Assert.AreEqual(0f, Time.timeScale, "Game should pause during the upgrade pick");

            upgrades.Choose(0);
            Assert.AreEqual(1, upgrades.TotalPicked);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(2, director.WaveNumber);
            Assert.IsTrue(director.WaveInProgress);
        }

        /// <summary>Not a real test: plays a few seconds of wave 3 and saves Screenshots/gameplay.png. Run by name.</summary>
        [UnityTest, Explicit]
        public IEnumerator CaptureGameplayScreenshot()
        {
            playerHealth.IsInvulnerable = true;
            player.enabled = false;
            director.StopAllCoroutines();
            Spawn("Enemy_Tank", new Vector3(-8f, 0f, 3f));
            for (int i = 0; i < 6; i++) Spawn("Enemy_Chaser", new Vector3(10f, 0f, -6f + i * 2f));
            for (int i = 0; i < 3; i++) Spawn("Enemy_Ranged", new Vector3(-10f + i * 4f, 0f, -11f));
            var weapon = player.GetComponent<Weapon>();
            var stats = player.GetComponent<PlayerStats>();
            stats.Apply(StatType.ExtraProjectiles, 2f);

            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                var target = Enemy.Active.Count > 0 ? Enemy.Active[0].transform.position : Vector3.forward;
                var dir = target - player.transform.position; dir.y = 0;
                player.transform.rotation = Quaternion.LookRotation(dir);
                weapon.TryFire();
                yield return null;
            }

            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            cam.targetTexture = null;
            RenderTexture.active = null;
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes("Screenshots/gameplay.png", tex.EncodeToPNG());
        }
    }
}

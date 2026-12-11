using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Roguelite.Tests
{
    /// <summary>Loads the real Arena scene and checks the core loop works end to end.</summary>
    public class ArenaSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena");
        }

        [UnityTest]
        public IEnumerator Enemies_Spawn_AndChaseThePlayer()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "Player missing from scene");

            yield return new WaitForSeconds(3f);
            Assert.Greater(EnemyChaser.Active.Count, 0, "No enemies spawned");

            var enemy = EnemyChaser.Active[0];
            float before = Vector3.Distance(enemy.transform.position, player.transform.position);
            yield return new WaitForSeconds(0.5f);
            float after = Vector3.Distance(enemy.transform.position, player.transform.position);
            Assert.Less(after, before, "Enemy is not moving toward the player");
        }

        [UnityTest]
        public IEnumerator Weapon_KillsEnemy_InFront()
        {
            Object.FindAnyObjectByType<EnemySpawner>().enabled = false;
            var player = Object.FindAnyObjectByType<PlayerController>();
            player.enabled = false; // no input in tests; drive the weapon directly
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var enemyPool = GameObject.Find("Enemy Pool").GetComponent<PrefabPool>();
            var enemy = enemyPool.Get<EnemyChaser>(new Vector3(0f, 0f, 6f), Quaternion.identity);
            enemy.enabled = false; // stand still
            var enemyHealth = enemy.GetComponent<Health>();

            int kills = 0;
            EnemyChaser.Killed += _ => kills++;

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
        public IEnumerator Player_TakesContactDamage()
        {
            Object.FindAnyObjectByType<EnemySpawner>().enabled = false;
            var player = Object.FindAnyObjectByType<PlayerController>();
            var playerHealth = player.GetComponent<Health>();

            var enemyPool = GameObject.Find("Enemy Pool").GetComponent<PrefabPool>();
            enemyPool.Get<EnemyChaser>(player.transform.position + new Vector3(3f, 0f, 0f), Quaternion.identity).Init(playerHealth);

            yield return new WaitForSeconds(2f);
            Assert.Less(playerHealth.Current, playerHealth.Max, "Enemy reached the player but dealt no damage");
        }
    }
}

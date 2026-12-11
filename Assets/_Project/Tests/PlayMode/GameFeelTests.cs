using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Roguelite.Tests
{
    public class GameFeelTests
    {
        Health playerHealth;
        CameraFollow cameraFollow;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            Time.timeScale = 1f;
            SaveSystem.Data.screenShake = true;
            yield return SceneManager.LoadSceneAsync("Arena");
            yield return null;
            Object.FindAnyObjectByType<WaveDirector>().StopAllCoroutines(); // no random spawns
            var player = Object.FindAnyObjectByType<PlayerController>();
            player.enabled = false;
            playerHealth = player.GetComponent<Health>();
            cameraFollow = Object.FindAnyObjectByType<CameraFollow>();
        }

        [TearDown]
        public void Restore() => SaveSystem.Data.screenShake = true;

        static Enemy SpawnStill(string prefab, Vector3 position)
        {
#if UNITY_EDITOR
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{prefab}.prefab").GetComponent<Poolable>();
            var enemy = PoolRegistry.Spawn<Enemy>(p, position, Quaternion.identity);
            enemy.Init(Object.FindAnyObjectByType<PlayerController>().GetComponent<Health>());
            return enemy;
#else
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator HitFlash_PeaksOnHit_ThenFades()
        {
            var enemy = SpawnStill("Enemy_Tank", new Vector3(5f, 0f, 5f));
            var flash = enemy.GetComponent<HitFlash>();
            enemy.GetComponent<Health>().TakeDamage(1f);
            yield return null;
            Assert.Greater(flash.CurrentAmount, 0.5f);

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, flash.CurrentAmount);
        }

        [UnityTest]
        public IEnumerator Damage_ShowsFloatingNumber()
        {
            var numbers = Object.FindAnyObjectByType<DamageNumbers>();
            var enemy = SpawnStill("Enemy_Tank", new Vector3(3f, 0f, 3f));
            enemy.GetComponent<Health>().TakeDamage(17f);
            yield return null;

            Assert.AreEqual(1, numbers.ActiveCount);
            var label = numbers.Layer.Query<Label>().ToList().First(l => l.resolvedStyle.display == DisplayStyle.Flex);
            Assert.AreEqual("17", label.text);

            // It should be drawn near the enemy's on-screen position (within ~15% of the layer size).
            yield return null;
            var cam = Camera.main;
            Vector3 vp = cam.WorldToViewportPoint(enemy.transform.position + Vector3.up * 2.2f);
            var size = numbers.Layer.layout.size;
            var expected = new Vector2(vp.x * size.x, (1f - vp.y) * size.y);
            var actual = new Vector2(label.resolvedStyle.left, label.resolvedStyle.top);
            Assert.Less(Vector2.Distance(expected, actual), size.y * 0.15f, $"Number at {actual}, enemy at {expected}");

            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0, numbers.ActiveCount, "Numbers should expire");
        }

        [UnityTest]
        public IEnumerator EnemyDeath_SpawnsTintedParticleBurst()
        {
            var enemy = SpawnStill("Enemy_Chaser", new Vector3(4f, 0f, 0f));
            enemy.GetComponent<Health>().TakeDamage(9999f);
            yield return null;

            var burst = Object.FindObjectsByType<PooledEffect>(FindObjectsSortMode.None)
                .FirstOrDefault(e => e.name.StartsWith("FX_DeathBurst"));
            Assert.IsNotNull(burst, "No active death burst");
            var ps = burst.GetComponent<ParticleSystem>();
            Assert.Greater(ps.particleCount, 0);
            Assert.Greater(ps.main.startColor.color.r, 0.8f, "Burst should use the chaser's red");

            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(burst.gameObject.activeSelf, "Effect should return to its pool");
        }

        [UnityTest]
        public IEnumerator PlayerHurt_ShakesCamera_UnlessDisabled()
        {
            playerHealth.TakeDamage(10f);
            yield return null;
            Assert.Greater(cameraFollow.Trauma, 0.3f);

            yield return new WaitForSeconds(0.6f); // let trauma decay and i-frames pass
            SaveSystem.Data.screenShake = false;
            float before = cameraFollow.Trauma;
            playerHealth.TakeDamage(10f);
            yield return null;
            Assert.LessOrEqual(cameraFollow.Trauma, before, "Shake must respect the accessibility setting");
        }

        [UnityTest]
        public IEnumerator Bullet_KnocksEnemyBack()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Spawned without Init: no target, so it stands still and only knockback can move it.
#if UNITY_EDITOR
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemy_Chaser.prefab").GetComponent<Poolable>();
            var enemy = PoolRegistry.Spawn<Enemy>(prefab, new Vector3(0f, 0f, 5f), Quaternion.identity);
#else
            Enemy enemy = null;
#endif
            yield return null;
            float startZ = enemy.transform.position.z;

            player.GetComponent<Weapon>().TryFire(); // one 10-damage bullet: hurts but doesn't kill (30 HP)
            yield return new WaitForSeconds(0.5f);

            Assert.IsFalse(enemy.GetComponent<Health>().IsDead);
            Assert.Greater(enemy.transform.position.z - startZ, 0.2f, "Enemy should be pushed away from the shooter");
        }
    }
}

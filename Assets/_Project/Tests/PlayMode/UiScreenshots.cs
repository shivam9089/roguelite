using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Roguelite.Tests
{
    /// <summary>Not real tests: renders each UI screen to Screenshots/ui_*.png for visual review. Run by name.</summary>
    [Explicit]
    public class UiScreenshots
    {
        const int Width = 1600, Height = 900;

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        static void RouteToTexture() => CaptureUtil.RouteToTexture(Width, Height);

        static IEnumerator Capture(string file)
        {
            Camera.main.Render();
            yield return null;
            Camera.main.Render();
            yield return null;
            CaptureUtil.Save($"Screenshots/{file}.png");
        }

        static Poolable LoadPrefab(string name)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab").GetComponent<Poolable>();
#else
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator Action()
        {
            yield return LoadArena();
            Object.FindAnyObjectByType<WaveDirector>().StopAllCoroutines();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var playerHealth = player.GetComponent<Health>();
            playerHealth.IsInvulnerable = true;
            player.enabled = false;

            void Spawn(string prefab, Vector3 pos) => PoolRegistry.Spawn<Enemy>(LoadPrefab(prefab), pos, Quaternion.identity).Init(playerHealth);
            Spawn("Enemy_Tank", new Vector3(-6f, 0f, 3f));
            for (int i = 0; i < 7; i++) Spawn("Enemy_Chaser", new Vector3(7f, 0f, -5f + i * 1.6f));
            for (int i = 0; i < 3; i++) Spawn("Enemy_Ranged", new Vector3(-8f + i * 4f, 0f, -9f));
            player.GetComponent<PlayerStats>().Apply(StatType.ExtraProjectiles, 2f);

            var weapon = player.GetComponent<Weapon>();
            for (float t = 0; t < 1.4f; t += Time.deltaTime)
            {
                Vector3 target = Enemy.Active.Count > 1 ? Enemy.Active[1].transform.position : Vector3.forward;
                Vector3 dir = target - player.transform.position; dir.y = 0f;
                player.transform.rotation = Quaternion.LookRotation(dir);
                weapon.TryFire();
                yield return null;
            }
            yield return Capture("action");
        }

        static IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena");
            RouteToTexture();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenu()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.MenuScene);
            RouteToTexture();
            yield return null;
            yield return Capture("ui_menu");
        }

        [UnityTest]
        public IEnumerator Hud()
        {
            yield return LoadArena();
            Object.FindAnyObjectByType<PlayerController>().GetComponent<Health>().TakeDamage(35f);
            yield return new WaitForSeconds(4f);
            yield return Capture("ui_hud");
        }

        [UnityTest]
        public IEnumerator UpgradeCards()
        {
            yield return LoadArena();
            Object.FindAnyObjectByType<PlayerController>().GetComponent<Health>().IsInvulnerable = true;
            var upgrades = Object.FindAnyObjectByType<UpgradeSystem>();
            while (!upgrades.IsOffering)
            {
                foreach (var e in Enemy.Active.ToArray()) e.GetComponent<Health>().TakeDamage(9999f);
                yield return null;
            }
            yield return Capture("ui_upgrades");
        }

        [UnityTest]
        public IEnumerator GameOver()
        {
            yield return LoadArena();
            yield return new WaitForSeconds(3f);
            Object.FindAnyObjectByType<PlayerController>().GetComponent<Health>().TakeDamage(9999f);
            yield return Capture("ui_gameover");
        }
    }
}

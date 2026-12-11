using System.Collections;
using System.IO;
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

        static RenderTexture target;

        /// <summary>
        /// Route camera + UI into one RenderTexture (UI Toolkit normally draws straight to the screen).
        /// Must run right after a scene loads: switching panels mid-game, with labels changing, scrambles text.
        /// </summary>
        static void RouteToTexture()
        {
#if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; // avoid placeholder shaders in the capture
#endif
            target = new RenderTexture(Width, Height, 24);
            Camera.main.targetTexture = target;
            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var settings = Object.Instantiate(doc.panelSettings); // copy so the asset isn't modified
                settings.targetTexture = target;
                settings.clearColor = false;
                doc.panelSettings = settings;
            }
        }

        static IEnumerator Capture(string file)
        {
            // Batch mode has no real frame presentation (WaitForEndOfFrame never fires), so render the
            // camera explicitly, then let the UI panels repaint over it.
            Camera.main.Render();
            yield return null;
            Camera.main.Render();
            yield return null;

            RenderTexture.active = target;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes($"Screenshots/{file}.png", tex.EncodeToPNG());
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

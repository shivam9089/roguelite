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

        static IEnumerator Capture(string file)
        {
            // Route camera + UI into one RenderTexture (UI Toolkit normally draws straight to the screen).
            var rt = new RenderTexture(Width, Height, 24);
            var cam = Camera.main;
            cam.targetTexture = rt;
            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var settings = Object.Instantiate(doc.panelSettings); // copy so the asset isn't modified
                settings.targetTexture = rt;
                settings.clearColor = false;
                doc.panelSettings = settings;
            }
            // Batch mode has no real frame presentation (WaitForEndOfFrame never fires), so render the
            // camera explicitly, then let the UI panels repaint over it for a few frames.
            for (int i = 0; i < 4; i++)
            {
                cam.Render();
                yield return null;
            }

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes($"Screenshots/{file}.png", tex.EncodeToPNG());
        }

        static IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenu()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.MenuScene);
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

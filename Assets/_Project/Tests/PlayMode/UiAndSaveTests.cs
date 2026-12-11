using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Roguelite.Tests
{
    public class UiAndSaveTests
    {
        GameSession session;
        GameHud hud;
        Health playerHealth;
        UpgradeSystem upgrades;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Arena");
            yield return null; // let Start() wire up the UI
            session = Object.FindAnyObjectByType<GameSession>();
            hud = Object.FindAnyObjectByType<GameHud>();
            upgrades = Object.FindAnyObjectByType<UpgradeSystem>();
            playerHealth = Object.FindAnyObjectByType<PlayerController>().GetComponent<Health>();
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        bool IsVisible(string name) => !hud.Root.Q(name).ClassListContains("hidden");

        [UnityTest]
        public IEnumerator Hud_ShowsPlayerHealth()
        {
            playerHealth.TakeDamage(30f);
            yield return null;
            Assert.AreEqual("70 / 100", hud.Root.Q<Label>("health-text").text);
        }

        [UnityTest]
        public IEnumerator Pause_TogglesPanelAndTime()
        {
            Assert.IsFalse(IsVisible("pause-panel"));
            session.TogglePause();
            yield return null;
            Assert.IsTrue(IsVisible("pause-panel"));
            Assert.AreEqual(0f, Time.timeScale);

            session.TogglePause();
            yield return null;
            Assert.IsFalse(IsVisible("pause-panel"));
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator UpgradeOffer_ShowsThreeCards_AndClickingOnePicksIt()
        {
            playerHealth.IsInvulnerable = true;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!upgrades.IsOffering && Time.realtimeSinceStartup < deadline)
            {
                foreach (var e in Enemy.Active.ToArray()) e.GetComponent<Health>().TakeDamage(9999f);
                yield return null;
            }
            Assert.IsTrue(IsVisible("upgrade-panel"));
            var cards = hud.Root.Q("upgrade-cards");
            Assert.AreEqual(3, cards.childCount);

            // Simulate a submit (Enter/gamepad A) on the second card, the same path a real click takes.
            var card = cards[1];
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = card;
                card.SendEvent(submit);
            }
            yield return null;

            Assert.AreEqual(1, upgrades.TotalPicked);
            Assert.IsFalse(IsVisible("upgrade-panel"));
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Death_ShowsGameOver_AndRecordsRun()
        {
            int runsBefore = SaveSystem.Data.totalRuns;
            playerHealth.TakeDamage(9999f);
            yield return null;

            Assert.IsTrue(session.IsGameOver);
            Assert.IsTrue(IsVisible("gameover-panel"));
            Assert.AreEqual(runsBefore + 1, SaveSystem.Data.totalRuns);
            Assert.IsTrue(System.IO.File.Exists(SaveSystem.FilePath), "Save file was not written");
        }

        [UnityTest]
        public IEnumerator MainMenu_Play_LoadsArena()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.MenuScene);
            yield return null;
            Object.FindAnyObjectByType<MainMenuController>().Play();
            yield return null;
            yield return null;
            Assert.AreEqual("Arena", SceneManager.GetActiveScene().name);
        }
    }
}

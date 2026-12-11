using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Roguelite
{
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] string gameScene = "Arena";

        void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            var save = SaveSystem.Data;

            root.Q<Button>("play-button").clicked += Play;

            var quit = root.Q<Button>("quit-button");
            if (Application.platform == RuntimePlatform.WebGLPlayer) quit.AddToClassList("hidden"); // can't quit a browser tab
            else quit.clicked += Quit;

            root.Q<Label>("best-label").text = save.totalRuns > 0
                ? $"Best: wave {save.bestWave} · {save.bestKills} kills"
                : "No runs yet. Good luck!";
            root.Q<Label>("stats-label").text = save.totalRuns > 0 ? $"{save.totalRuns} runs · {save.totalKills} total kills" : "";

            var volume = root.Q<Slider>("volume-slider");
            volume.value = AudioManager.Volume;
            volume.RegisterValueChangedCallback(e => AudioManager.Volume = e.newValue);

            var shake = root.Q<Toggle>("shake-toggle");
            shake.value = save.screenShake;
            shake.RegisterValueChangedCallback(e => SaveSystem.Data.screenShake = e.newValue);
        }

        public void Play()
        {
            AudioManager.Play(SoundId.UiClick);
            SaveSystem.Save();
            SceneManager.LoadScene(gameScene);
        }

        void Quit()
        {
            SaveSystem.Save();
            Application.Quit();
        }
    }
}

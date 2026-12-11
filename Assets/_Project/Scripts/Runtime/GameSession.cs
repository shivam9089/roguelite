using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Roguelite
{
    /// <summary>Owns the run: stats, pause, game over (records the run to the save file), restart and quit.</summary>
    public class GameSession : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";

        [SerializeField] Health player;
        [SerializeField] WaveDirector waveDirector;
        [SerializeField] UpgradeSystem upgradeSystem;

        public int Kills { get; private set; }
        public float TimeSurvived { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsNewBest { get; private set; }
        public int WaveReached => waveDirector.WaveNumber;

        public event Action GameOver;
        public event Action<bool> PauseChanged;

        InputAction pauseAction, restartAction;

        void Awake()
        {
            pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
            restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            player.Died += OnPlayerDied;
        }

        void OnEnable()
        {
            Enemy.Killed += OnEnemyKilled;
            pauseAction.Enable();
            restartAction.Enable();
        }

        void OnDisable()
        {
            Enemy.Killed -= OnEnemyKilled;
            pauseAction.Disable();
            restartAction.Disable();
        }

        void OnDestroy()
        {
            pauseAction.Dispose();
            restartAction.Dispose();
            if (IsPaused) Time.timeScale = 1f;
        }

        void OnEnemyKilled(Enemy _) => Kills++;

        void Update()
        {
            if (IsGameOver)
            {
                if (restartAction.WasPressedThisFrame()) Restart();
                return;
            }
            TimeSurvived += Time.deltaTime;
            if (pauseAction.WasPressedThisFrame()) TogglePause();
        }

        public void TogglePause()
        {
            if (IsGameOver || upgradeSystem.IsOffering) return;
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            if (!IsPaused) SaveSystem.Save(); // persist settings changed in the pause menu
            PauseChanged?.Invoke(IsPaused);
        }

        void OnPlayerDied(Health _)
        {
            IsGameOver = true;
            IsNewBest = SaveSystem.RecordRun(WaveReached, Kills, TimeSurvived);
            GameOver?.Invoke();
        }

        public void Restart() => LoadScene(SceneManager.GetActiveScene().name);
        public void QuitToMenu() => LoadScene(MenuScene);

        static void LoadScene(string scene)
        {
            Time.timeScale = 1f;
            SaveSystem.Save();
            SceneManager.LoadScene(scene);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Roguelite
{
    /// <summary>Tracks the run (time survived, kills) and handles restart. Placeholder HUD until the UI pass in week 5.</summary>
    public class GameSession : MonoBehaviour
    {
        [SerializeField] Health player;
        [SerializeField] WaveDirector waveDirector;

        public int Kills { get; private set; }
        public float TimeSurvived { get; private set; }
        public bool IsGameOver => player != null && player.IsDead;

        GUIStyle style, centerStyle, bigStyle;

        void OnEnable() => Enemy.Killed += OnEnemyKilled;
        void OnDisable() => Enemy.Killed -= OnEnemyKilled;

        void OnEnemyKilled(Enemy _) => Kills++;

        void Update()
        {
            if (!IsGameOver) { TimeSurvived += Time.deltaTime; return; }

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.startButton.wasPressedThisFrame))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            centerStyle ??= new GUIStyle(style) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
            bigStyle ??= new GUIStyle(style) { fontSize = 48, alignment = TextAnchor.MiddleCenter };

            if (player != null)
                GUI.Label(new Rect(20, 15, 900, 40), $"HP {Mathf.CeilToInt(player.Current)}/{Mathf.CeilToInt(player.Max)}   Wave {waveDirector.WaveNumber}   Kills {Kills}   Time {TimeSurvived:0.0}s", style);
            GUI.Label(new Rect(20, 45, 900, 40), "WASD move · Mouse aim · LMB shoot · Space dash", style);

            if (waveDirector.IntermissionRemaining > 0f && !IsGameOver)
                GUI.Label(new Rect(0, 80, Screen.width, 60), $"Wave {waveDirector.WaveNumber} in {waveDirector.IntermissionRemaining:0.0}", centerStyle);

            if (IsGameOver)
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), $"GAME OVER\nReached wave {waveDirector.WaveNumber} · {Kills} kills\nPress R to restart", bigStyle);
        }
    }
}

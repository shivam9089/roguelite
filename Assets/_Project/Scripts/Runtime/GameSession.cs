using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Roguelite
{
    /// <summary>Tracks the run (time survived, kills) and handles restart. Placeholder HUD until the UI pass in week 5.</summary>
    public class GameSession : MonoBehaviour
    {
        [SerializeField] Health player;

        public int Kills { get; private set; }
        public float TimeSurvived { get; private set; }
        public bool IsGameOver => player != null && player.IsDead;

        GUIStyle style, bigStyle;

        void OnEnable() => EnemyChaser.Killed += OnEnemyKilled;
        void OnDisable() => EnemyChaser.Killed -= OnEnemyKilled;

        void OnEnemyKilled(EnemyChaser _) => Kills++;

        void Update()
        {
            if (!IsGameOver) { TimeSurvived += Time.deltaTime; return; }

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.startButton.wasPressedThisFrame))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            bigStyle ??= new GUIStyle(style) { fontSize = 48, alignment = TextAnchor.MiddleCenter };

            if (player != null)
                GUI.Label(new Rect(20, 15, 600, 40), $"HP {Mathf.CeilToInt(player.Current)}/{player.Max}   Kills {Kills}   Time {TimeSurvived:0.0}s", style);
            GUI.Label(new Rect(20, 45, 900, 40), "WASD move · Mouse aim · LMB shoot · Space dash", style);

            if (IsGameOver)
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), $"GAME OVER\n{Kills} kills · {TimeSurvived:0.0}s\nPress R to restart", bigStyle);
        }
    }
}

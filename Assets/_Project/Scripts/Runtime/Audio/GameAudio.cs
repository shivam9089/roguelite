using UnityEngine;

namespace Roguelite
{
    /// <summary>
    /// Maps gameplay events to sounds, so gameplay code never references audio directly.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] WaveDirector waveDirector;
        [SerializeField] UpgradeSystem upgradeSystem;
        [SerializeField] PlayerController player;

        void OnEnable()
        {
            Weapon.AnyFired += OnFired;
            Health.AnyDamaged += OnDamaged;
            Enemy.Killed += OnEnemyKilled;
            player.Dashed += OnDashed;
            waveDirector.WaveStarted += OnWaveStarted;
            upgradeSystem.Picked += OnUpgradePicked;
            session.GameOver += OnGameOver;
        }

        void OnDisable()
        {
            Weapon.AnyFired -= OnFired;
            Health.AnyDamaged -= OnDamaged;
            Enemy.Killed -= OnEnemyKilled;
            player.Dashed -= OnDashed;
            waveDirector.WaveStarted -= OnWaveStarted;
            upgradeSystem.Picked -= OnUpgradePicked;
            session.GameOver -= OnGameOver;
        }

        static void OnFired(Weapon weapon) => AudioManager.Play(weapon.Team == Team.Player ? SoundId.Shoot : SoundId.EnemyShoot);

        static void OnDamaged(Health health, float _)
        {
            if (health.IsDead) return; // death has its own sound
            AudioManager.Play(health.Team == Team.Player ? SoundId.PlayerHurt : SoundId.Hit);
        }

        static void OnEnemyKilled(Enemy _) => AudioManager.Play(SoundId.EnemyDeath);
        static void OnDashed() => AudioManager.Play(SoundId.Dash);
        static void OnWaveStarted(int _) => AudioManager.Play(SoundId.WaveStart);
        static void OnUpgradePicked(UpgradeDefinition _) => AudioManager.Play(SoundId.Upgrade);
        static void OnGameOver() => AudioManager.Play(SoundId.GameOver);
    }
}

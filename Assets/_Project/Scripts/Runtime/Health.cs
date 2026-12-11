using System;
using UnityEngine;

namespace Roguelite
{
    public enum Team { Player, Enemy }

    /// <summary>Hit points for anything that can be damaged. Resets on enable so it works with pooling.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] Team team = Team.Enemy;
        [SerializeField, Min(1)] float maxHealth = 30f;
        [Tooltip("Seconds of invulnerability after taking a hit.")]
        [SerializeField, Min(0)] float invulnerableTime;

        public Team Team => team;
        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool IsInvulnerable { get; set; }

        public event Action<float> Damaged;
        public event Action<Health> Died;

        float lastHitTime = float.NegativeInfinity;

        void OnEnable() => ResetHealth();

        public void ResetHealth()
        {
            Current = maxHealth;
            lastHitTime = float.NegativeInfinity;
        }

        /// <returns>True if the damage was applied.</returns>
        public bool TakeDamage(float amount)
        {
            if (IsDead || IsInvulnerable || amount <= 0f) return false;
            if (Time.time < lastHitTime + invulnerableTime) return false;

            lastHitTime = Time.time;
            Current = Mathf.Max(0f, Current - amount);
            Damaged?.Invoke(amount);
            if (IsDead) Died?.Invoke(this);
            return true;
        }
    }
}

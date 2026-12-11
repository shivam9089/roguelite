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
        public float Max => maxOverride > 0f ? maxOverride : maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool IsInvulnerable { get; set; }

        public event Action<float> Damaged;
        public event Action<Health> Died;

        /// <summary>Raised for every Health in the game; handy for audio, damage numbers and stats.</summary>
        public static event Action<Health, float> AnyDamaged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyDamaged = null;

        float maxOverride;
        float lastHitTime = float.NegativeInfinity;

        void OnEnable() => ResetHealth();

        /// <summary>Back to the prefab's max health, fully healed.</summary>
        public void ResetHealth()
        {
            maxOverride = 0f;
            Current = maxHealth;
            lastHitTime = float.NegativeInfinity;
        }

        public void SetMaxHealth(float newMax, bool refill)
        {
            maxOverride = Mathf.Max(1f, newMax);
            Current = refill ? Max : Mathf.Min(Current, Max);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        /// <returns>True if the damage was applied.</returns>
        public bool TakeDamage(float amount)
        {
            if (IsDead || IsInvulnerable || amount <= 0f) return false;
            if (Time.time < lastHitTime + invulnerableTime) return false;

            lastHitTime = Time.time;
            float applied = Mathf.Min(amount, Current); // report effective damage, not overkill
            Current -= applied;
            Damaged?.Invoke(applied);
            AnyDamaged?.Invoke(this, applied);
            if (IsDead) Died?.Invoke(this);
            return true;
        }
    }
}

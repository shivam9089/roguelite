using System;
using UnityEngine;

namespace Roguelite
{
    public enum StatType { Damage, FireRate, MoveSpeed, MaxHealth, DashCooldown, ExtraProjectiles, Pierce, Heal }

    /// <summary>Run-long player modifiers, changed by upgrades and read by Weapon / PlayerController.</summary>
    [RequireComponent(typeof(Health))]
    public class PlayerStats : MonoBehaviour
    {
        public float DamageMultiplier { get; private set; } = 1f;
        public float FireRateMultiplier { get; private set; } = 1f;
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float DashCooldownMultiplier { get; private set; } = 1f;
        public int ExtraProjectiles { get; private set; }
        public int Pierce { get; private set; }

        public event Action Changed;

        Health health;
        Health Health => health != null ? health : health = GetComponent<Health>();

        public void Apply(StatType stat, float amount)
        {
            switch (stat)
            {
                case StatType.Damage: DamageMultiplier += amount; break;
                case StatType.FireRate: FireRateMultiplier += amount; break;
                case StatType.MoveSpeed: MoveSpeedMultiplier += amount; break;
                case StatType.DashCooldown: DashCooldownMultiplier *= 1f - Mathf.Clamp01(amount); break;
                case StatType.ExtraProjectiles: ExtraProjectiles += Mathf.RoundToInt(amount); break;
                case StatType.Pierce: Pierce += Mathf.RoundToInt(amount); break;
                case StatType.MaxHealth:
                    Health.SetMaxHealth(Health.Max + amount, refill: false);
                    Health.Heal(amount);
                    break;
                case StatType.Heal: Health.Heal(amount); break;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
            Changed?.Invoke();
        }
    }
}

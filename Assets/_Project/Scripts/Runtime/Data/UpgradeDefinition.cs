using UnityEngine;

namespace Roguelite
{
    [CreateAssetMenu(menuName = "Roguelite/Upgrade", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Upgrade";
        [SerializeField, TextArea] string description;
        [SerializeField] StatType stat;
        [Tooltip("Multipliers use fractions (0.25 = +25%). Dash cooldown 0.2 = 20% shorter. Counts/HP are flat.")]
        [SerializeField] float amount = 0.2f;
        [Tooltip("Relative chance to be offered.")]
        [SerializeField, Min(0)] float weight = 1f;
        [Tooltip("0 = unlimited.")]
        [SerializeField, Min(0)] int maxStacks;

        public string DisplayName => displayName;
        public string Description => description;
        public StatType Stat => stat;
        public float Amount => amount;
        public float Weight => weight;
        public int MaxStacks => maxStacks;

        public void Apply(PlayerStats stats) => stats.Apply(stat, amount);
    }
}

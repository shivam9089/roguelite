using System.Collections.Generic;

namespace Roguelite
{
    /// <summary>Weighted random selection without repeats, skipping upgrades at their stack limit. Pure logic for easy testing.</summary>
    public static class UpgradePicker
    {
        public static List<UpgradeDefinition> Pick(
            IReadOnlyList<UpgradeDefinition> all, int count,
            IReadOnlyDictionary<UpgradeDefinition, int> stacks, System.Random rng)
        {
            var candidates = new List<UpgradeDefinition>();
            foreach (var upgrade in all)
            {
                if (upgrade == null || upgrade.Weight <= 0f || candidates.Contains(upgrade)) continue;
                stacks.TryGetValue(upgrade, out int owned);
                if (upgrade.MaxStacks > 0 && owned >= upgrade.MaxStacks) continue;
                candidates.Add(upgrade);
            }

            var result = new List<UpgradeDefinition>(count);
            while (result.Count < count && candidates.Count > 0)
            {
                float total = 0f;
                foreach (var c in candidates) total += c.Weight;

                double roll = rng.NextDouble() * total;
                int index = 0;
                for (; index < candidates.Count - 1; index++)
                {
                    roll -= candidates[index].Weight;
                    if (roll < 0) break;
                }
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            return result;
        }
    }
}

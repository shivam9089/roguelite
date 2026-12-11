using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguelite.Tests
{
    public class UpgradeTests
    {
        readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        UpgradeDefinition MakeUpgrade(string name, float weight = 1f, int maxStacks = 0, StatType stat = StatType.Damage, float amount = 0.25f)
        {
            var u = ScriptableObject.CreateInstance<UpgradeDefinition>();
            u.name = name;
            var so = new SerializedObject(u);
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("weight").floatValue = weight;
            so.FindProperty("maxStacks").intValue = maxStacks;
            so.FindProperty("stat").enumValueIndex = (int)stat;
            so.FindProperty("amount").floatValue = amount;
            so.ApplyModifiedPropertiesWithoutUndo();
            created.Add(u);
            return u;
        }

        PlayerStats MakePlayer()
        {
            var go = new GameObject("Player");
            created.Add(go);
            go.AddComponent<Health>().ResetHealth(); // max 30
            return go.AddComponent<PlayerStats>();
        }

        [Test]
        public void Pick_ReturnsDistinctUpgrades()
        {
            var all = Enumerable.Range(0, 8).Select(i => MakeUpgrade($"U{i}")).ToList();
            var rng = new System.Random(1);
            for (int run = 0; run < 50; run++)
            {
                var picked = UpgradePicker.Pick(all, 3, new Dictionary<UpgradeDefinition, int>(), rng);
                Assert.AreEqual(3, picked.Count);
                Assert.AreEqual(3, picked.Distinct().Count());
            }
        }

        [Test]
        public void Pick_SkipsMaxedAndZeroWeight()
        {
            var maxed = MakeUpgrade("Maxed", maxStacks: 2);
            var zero = MakeUpgrade("Zero", weight: 0f);
            var ok = MakeUpgrade("Ok");
            var stacks = new Dictionary<UpgradeDefinition, int> { [maxed] = 2 };

            var picked = UpgradePicker.Pick(new[] { maxed, zero, ok }, 3, stacks, new System.Random(1));
            CollectionAssert.AreEqual(new[] { ok }, picked);
        }

        [Test]
        public void Pick_RespectsWeights()
        {
            var common = MakeUpgrade("Common", weight: 9f);
            var rare = MakeUpgrade("Rare", weight: 1f);
            var rng = new System.Random(42);
            int commonFirst = 0;
            for (int i = 0; i < 2000; i++)
                if (UpgradePicker.Pick(new[] { common, rare }, 1, new Dictionary<UpgradeDefinition, int>(), rng)[0] == common)
                    commonFirst++;
            Assert.That(commonFirst / 2000f, Is.InRange(0.85f, 0.95f));
        }

        [Test]
        public void Stats_StackCorrectly()
        {
            var stats = MakePlayer();
            stats.Apply(StatType.Damage, 0.25f);
            stats.Apply(StatType.Damage, 0.25f);
            stats.Apply(StatType.DashCooldown, 0.2f);
            stats.Apply(StatType.DashCooldown, 0.2f);
            stats.Apply(StatType.ExtraProjectiles, 1f);

            Assert.AreEqual(1.5f, stats.DamageMultiplier, 1e-5f);
            Assert.AreEqual(0.64f, stats.DashCooldownMultiplier, 1e-5f);
            Assert.AreEqual(1, stats.ExtraProjectiles);
        }

        [Test]
        public void MaxHealthUpgrade_RaisesMaxAndHeals()
        {
            var stats = MakePlayer();
            var health = stats.GetComponent<Health>();
            health.TakeDamage(10f); // 20/30
            stats.Apply(StatType.MaxHealth, 25f);
            Assert.AreEqual(55f, health.Max);
            Assert.AreEqual(45f, health.Current);
        }
    }
}

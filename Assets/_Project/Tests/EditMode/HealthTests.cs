using NUnit.Framework;
using UnityEngine;

namespace Roguelite.Tests
{
    public class HealthTests
    {
        Health health;

        [SetUp]
        public void SetUp()
        {
            health = new GameObject("Health").AddComponent<Health>(); // default max 30
            health.ResetHealth(); // OnEnable doesn't run in edit mode
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(health.gameObject);

        [Test]
        public void TakeDamage_ReducesCurrent()
        {
            Assert.IsTrue(health.TakeDamage(10f));
            Assert.AreEqual(20f, health.Current);
        }

        [Test]
        public void LethalDamage_RaisesDiedOnce_AndClampsToZero()
        {
            int deaths = 0;
            health.Died += _ => deaths++;
            health.TakeDamage(100f);
            health.TakeDamage(100f);
            Assert.AreEqual(1, deaths);
            Assert.AreEqual(0f, health.Current);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void DamagedEvent_ReportsEffectiveDamage_NotOverkill()
        {
            float reported = 0f;
            health.Damaged += amount => reported = amount;
            health.TakeDamage(9999f);
            Assert.AreEqual(30f, reported);
        }

        [Test]
        public void Invulnerable_IgnoresDamage()
        {
            health.IsInvulnerable = true;
            Assert.IsFalse(health.TakeDamage(10f));
            Assert.AreEqual(health.Max, health.Current);
        }

        [Test]
        public void ResetHealth_RestoresPrefabMax()
        {
            health.SetMaxHealth(90f, refill: true);
            health.TakeDamage(25f);
            health.ResetHealth();
            Assert.AreEqual(30f, health.Max);
            Assert.AreEqual(30f, health.Current);
        }

        [Test]
        public void Heal_ClampsToMax_AndDoesNotReviveDead()
        {
            health.TakeDamage(20f);
            health.Heal(100f);
            Assert.AreEqual(30f, health.Current);

            health.TakeDamage(100f);
            health.Heal(10f);
            Assert.IsTrue(health.IsDead);
        }
    }
}

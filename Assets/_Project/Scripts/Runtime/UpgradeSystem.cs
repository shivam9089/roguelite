using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>After each wave: pause, offer N upgrades, apply the chosen one, start the next wave. No UI here (see UpgradeScreen).</summary>
    public class UpgradeSystem : MonoBehaviour
    {
        [SerializeField] WaveDirector waveDirector;
        [SerializeField] PlayerStats playerStats;
        [SerializeField] List<UpgradeDefinition> upgrades = new();
        [SerializeField, Min(1)] int choicesPerOffer = 3;

        readonly Dictionary<UpgradeDefinition, int> stacks = new();
        readonly List<UpgradeDefinition> currentOffer = new();
        readonly System.Random rng = new();

        public IReadOnlyList<UpgradeDefinition> CurrentOffer => currentOffer;
        public IReadOnlyDictionary<UpgradeDefinition, int> Stacks => stacks;
        public bool IsOffering => currentOffer.Count > 0;
        public int TotalPicked { get; private set; }

        public event Action OfferChanged;
        public event Action<UpgradeDefinition> Picked;

        void OnEnable() => waveDirector.WaveCompleted += OnWaveCompleted;

        void OnDisable()
        {
            waveDirector.WaveCompleted -= OnWaveCompleted;
            if (IsOffering) Time.timeScale = 1f;
        }

        void OnWaveCompleted(int _)
        {
            currentOffer.Clear();
            currentOffer.AddRange(UpgradePicker.Pick(upgrades, choicesPerOffer, stacks, rng));
            if (!IsOffering)
            {
                waveDirector.StartNextWave(); // everything maxed out
                return;
            }
            Time.timeScale = 0f;
            OfferChanged?.Invoke();
        }

        public void Choose(int index)
        {
            if (index < 0 || index >= currentOffer.Count) return;

            var upgrade = currentOffer[index];
            upgrade.Apply(playerStats);
            stacks.TryGetValue(upgrade, out int owned);
            stacks[upgrade] = owned + 1;
            TotalPicked++;
            Picked?.Invoke(upgrade);

            currentOffer.Clear();
            Time.timeScale = 1f;
            OfferChanged?.Invoke();
            waveDirector.StartNextWave();
        }
    }
}

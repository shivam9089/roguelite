using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    [Serializable]
    public class SpawnGroup
    {
        public Poolable enemyPrefab;
        [Min(1)] public int count = 5;
        [Tooltip("Seconds between spawns in this group.")]
        [Min(0.05f)] public float interval = 1f;
        [Tooltip("Seconds after the wave starts before this group begins.")]
        [Min(0)] public float delay;
    }

    [Serializable]
    public class Wave
    {
        public List<SpawnGroup> groups = new();
    }

    /// <summary>Designer-authored waves. After the last one, waves loop with scaled health and counts.</summary>
    [CreateAssetMenu(menuName = "Roguelite/Wave Sequence", fileName = "WaveSequence")]
    public class WaveSequence : ScriptableObject
    {
        public List<Wave> waves = new();
        [Tooltip("Extra enemy health per completed loop (0.4 = +40%).")]
        public float endlessHealthScalePerLoop = 0.4f;
        [Tooltip("Extra enemy count per completed loop.")]
        public float endlessCountScalePerLoop = 0.25f;

        /// <param name="waveNumber">1-based.</param>
        public (Wave wave, float healthMultiplier, float countMultiplier) Resolve(int waveNumber)
        {
            int index = Mathf.Max(0, waveNumber - 1);
            int loop = index / waves.Count;
            return (waves[index % waves.Count],
                    1f + loop * endlessHealthScalePerLoop,
                    1f + loop * endlessCountScalePerLoop);
        }
    }
}

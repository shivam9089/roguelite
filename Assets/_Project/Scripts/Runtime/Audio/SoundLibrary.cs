using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    public enum SoundId { Shoot, EnemyShoot, Hit, EnemyDeath, PlayerHurt, Dash, WaveStart, Upgrade, UiClick, GameOver }

    [Serializable]
    public class SoundEntry
    {
        public SoundId id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchVariance = 0.05f;
        [Tooltip("Ignore repeats closer than this (seconds) so 20 hits in one frame don't stack into noise.")]
        public float minInterval = 0.03f;
    }

    [CreateAssetMenu(menuName = "Roguelite/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        public List<SoundEntry> sounds = new();
    }
}

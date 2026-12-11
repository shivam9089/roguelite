using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>Persistent 2D sound player with a fixed pool of voices (oldest voice is stolen when all are busy).</summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        [SerializeField] SoundLibrary library;
        [SerializeField, Min(1)] int voices = 16;

        AudioSource[] sources;
        int nextSource;
        readonly Dictionary<SoundId, SoundEntry> lookup = new();
        readonly Dictionary<SoundId, float> lastPlayed = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>Master volume (0-1). Stored in the save file; call SaveSystem.Save() to persist.</summary>
        public static float Volume
        {
            get => SaveSystem.Data.masterVolume;
            set
            {
                SaveSystem.Data.masterVolume = Mathf.Clamp01(value);
                AudioListener.volume = SaveSystem.Data.masterVolume;
            }
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);

            sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
            foreach (var entry in library.sounds) lookup[entry.id] = entry;
            AudioListener.volume = Volume;
        }

        public static void Play(SoundId id)
        {
            if (instance != null) instance.PlayInternal(id);
        }

        void PlayInternal(SoundId id)
        {
            if (!lookup.TryGetValue(id, out var entry) || entry.clips.Length == 0) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < entry.minInterval) return;
            lastPlayed[id] = now;

            var source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            source.volume = entry.volume;
            source.pitch = 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance);
            source.Play();
        }
    }
}

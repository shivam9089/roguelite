using UnityEngine;

namespace Roguelite
{
    /// <summary>Pooled particle burst: tint, play, and return itself to the pool when finished.</summary>
    [RequireComponent(typeof(ParticleSystem), typeof(Poolable))]
    public class PooledEffect : MonoBehaviour
    {
        ParticleSystem particles;
        Poolable poolable;
        float releaseAt;

        void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            poolable = GetComponent<Poolable>();
        }

        public void Play(Color color)
        {
            var main = particles.main;
            main.startColor = color;
            particles.Clear();
            particles.Play();
            releaseAt = Time.time + main.duration + main.startLifetime.constantMax;
        }

        void Update()
        {
            if (Time.time >= releaseAt) poolable.Release();
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Roguelite
{
    /// <summary>
    /// Maps gameplay events to "juice": hit sparks, death bursts, screen shake and a hurt vignette.
    /// Like GameAudio, gameplay code knows nothing about it.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Poolable hitSparkPrefab;
        [SerializeField] Poolable deathBurstPrefab;
        [SerializeField] Volume postProcessVolume;

        [Header("Shake (trauma 0-1)")]
        [SerializeField] float playerHurtTrauma = 0.45f;
        [SerializeField] float enemyDeathTrauma = 0.12f;
        [SerializeField] float heavyDeathTrauma = 0.5f;

        [Header("Hurt vignette")]
        [SerializeField] Color hurtVignetteColor = new(0.8f, 0f, 0.05f);
        [SerializeField] float hurtVignetteIntensity = 0.5f;
        [SerializeField] float hurtVignetteFade = 2.5f;

        Vignette vignette;
        float baseVignetteIntensity;
        Color baseVignetteColor;
        float hurtAmount;

        void Start()
        {
            PoolRegistry.Prewarm(hitSparkPrefab, 20);
            PoolRegistry.Prewarm(deathBurstPrefab, 10);

            // .profile (not sharedProfile) clones at runtime, so the asset on disk is never modified.
            if (postProcessVolume != null && postProcessVolume.profile.TryGet(out vignette))
            {
                baseVignetteIntensity = vignette.intensity.value;
                baseVignetteColor = vignette.color.value;
            }
        }

        void OnEnable()
        {
            Health.AnyDamaged += OnDamaged;
            Enemy.Killed += OnEnemyKilled;
        }

        void OnDisable()
        {
            Health.AnyDamaged -= OnDamaged;
            Enemy.Killed -= OnEnemyKilled;
        }

        void OnDamaged(Health health, float amount)
        {
            if (health.Team == Team.Player)
            {
                CameraFollow.Shake(playerHurtTrauma);
                hurtAmount = 1f;
                return;
            }
            PoolRegistry.Spawn<PooledEffect>(hitSparkPrefab, health.transform.position + Vector3.up * 1.2f, Quaternion.identity)
                .Play(new Color(1f, 0.9f, 0.6f));
        }

        void OnEnemyKilled(Enemy enemy)
        {
            var health = enemy.GetComponent<Health>();
            Color color = Color.white;
            var body = enemy.GetComponentInChildren<Renderer>();
            if (body != null && body.sharedMaterial.HasProperty(BaseColorId)) color = body.sharedMaterial.GetColor(BaseColorId);

            PoolRegistry.Spawn<PooledEffect>(deathBurstPrefab, enemy.transform.position + Vector3.up, Quaternion.identity).Play(color);
            CameraFollow.Shake(health.Max >= 100f ? heavyDeathTrauma : enemyDeathTrauma);
        }

        void Update()
        {
            if (vignette == null) return;
            hurtAmount = Mathf.Max(0f, hurtAmount - hurtVignetteFade * Time.deltaTime);
            vignette.intensity.value = Mathf.Lerp(baseVignetteIntensity, hurtVignetteIntensity, hurtAmount);
            vignette.color.value = Color.Lerp(baseVignetteColor, hurtVignetteColor, hurtAmount);
        }
    }
}

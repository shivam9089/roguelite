using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Roguelite
{
    /// <summary>Fires pooled projectiles. Optional <see cref="PlayerStats"/> applies upgrades.</summary>
    public class Weapon : MonoBehaviour
    {
        [SerializeField] Poolable projectilePrefab;
        [SerializeField] Transform muzzle;
        [SerializeField] Team team = Team.Player;
        [SerializeField, Min(0.1f)] float fireRate = 8f;
        [SerializeField] float damage = 10f;
        [SerializeField] float projectileSpeed = 28f;
        [SerializeField] float spreadDegrees = 3f;
        [SerializeField] float multiShotFanDegrees = 8f;
        [SerializeField] PlayerStats stats;

        float nextFireTime;

        public Transform Muzzle => muzzle;
        public Team Team => team;

        public static event Action<Weapon> AnyFired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyFired = null;

        void Start()
        {
            if (projectilePrefab != null) PoolRegistry.Prewarm(projectilePrefab, team == Team.Player ? 40 : 8);
        }

        public bool TryFire()
        {
            if (Time.time < nextFireTime || projectilePrefab == null) return false;

            float rate = fireRate * (stats != null ? stats.FireRateMultiplier : 1f);
            nextFireTime = Time.time + 1f / rate;

            int count = 1 + (stats != null ? stats.ExtraProjectiles : 0);
            int pierce = stats != null ? stats.Pierce : 0;
            float dmg = damage * (stats != null ? stats.DamageMultiplier : 1f);

            for (int i = 0; i < count; i++)
            {
                float fanAngle = (i - (count - 1) * 0.5f) * multiShotFanDegrees;
                float angle = fanAngle + Random.Range(-spreadDegrees, spreadDegrees);
                var rotation = muzzle.rotation * Quaternion.Euler(0f, angle, 0f);
                PoolRegistry.Spawn<Projectile>(projectilePrefab, muzzle.position, rotation)
                    .Launch(team, dmg, projectileSpeed, pierce);
            }
            AnyFired?.Invoke(this);
            return true;
        }
    }
}

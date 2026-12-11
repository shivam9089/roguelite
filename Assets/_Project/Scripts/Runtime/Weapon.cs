using UnityEngine;

namespace Roguelite
{
    public class Weapon : MonoBehaviour
    {
        [SerializeField] PrefabPool projectilePool;
        [SerializeField] Transform muzzle;
        [SerializeField] Team team = Team.Player;
        [SerializeField, Min(0.1f)] float fireRate = 8f;
        [SerializeField] float damage = 10f;
        [SerializeField] float spreadDegrees = 3f;

        float nextFireTime;

        public bool TryFire()
        {
            if (Time.time < nextFireTime || projectilePool == null) return false;
            nextFireTime = Time.time + 1f / fireRate;

            var rotation = muzzle.rotation * Quaternion.Euler(0f, Random.Range(-spreadDegrees, spreadDegrees), 0f);
            projectilePool.Get<Projectile>(muzzle.position, rotation).Launch(team, damage);
            return true;
        }
    }
}

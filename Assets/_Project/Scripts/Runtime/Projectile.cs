using UnityEngine;

namespace Roguelite
{
    [RequireComponent(typeof(Poolable))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float lifetime = 1.5f;
        [Tooltip("Push speed applied to enemies on hit.")]
        [SerializeField] float knockback = 6f;

        Poolable poolable;
        Team team;
        float damage, speed, expiresAt;
        int pierceRemaining;

        void Awake() => poolable = GetComponent<Poolable>();

        public void Launch(Team owner, float dmg, float projectileSpeed, int pierce = 0)
        {
            team = owner;
            damage = dmg;
            speed = projectileSpeed;
            pierceRemaining = pierce;
            expiresAt = Time.time + lifetime;
        }

        void Update()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);
            if (Time.time >= expiresAt) poolable.Release();
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return;
            var target = other.GetComponentInParent<Health>();
            if (target != null)
            {
                if (target.Team == team) return;
                target.TakeDamage(damage);
                if (target.TryGetComponent(out Enemy enemy)) enemy.ApplyKnockback(transform.forward * knockback);
                if (pierceRemaining-- > 0) return; // keep flying through
            }
            poolable.Release();
        }
    }
}

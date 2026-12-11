using UnityEngine;

namespace Roguelite
{
    [RequireComponent(typeof(Poolable))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float speed = 28f;
        [SerializeField] float lifetime = 1.5f;

        Poolable poolable;
        Team team;
        float damage;
        float expiresAt;

        void Awake() => poolable = GetComponent<Poolable>();

        public void Launch(Team owner, float dmg)
        {
            team = owner;
            damage = dmg;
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
            }
            poolable.Release();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelite
{
    /// <summary>Basic melee enemy: walks straight at the player and deals contact damage.</summary>
    [RequireComponent(typeof(Health), typeof(Poolable), typeof(Rigidbody))]
    public class EnemyChaser : MonoBehaviour
    {
        public static readonly List<EnemyChaser> Active = new();
        public static event Action<EnemyChaser> Killed;

        // Statics survive play sessions when domain reload is disabled, so reset them explicitly.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active.Clear();
            Killed = null;
        }

        [SerializeField] float moveSpeed = 3.5f;
        [SerializeField] float contactDamage = 10f;
        [SerializeField] float contactRange = 1.1f;
        [SerializeField] float separationRadius = 1.2f;
        [SerializeField] float separationStrength = 2.5f;

        Health health, target;
        Poolable poolable;
        Rigidbody body;

        void Awake()
        {
            health = GetComponent<Health>();
            poolable = GetComponent<Poolable>();
            body = GetComponent<Rigidbody>();
            health.Died += OnDied;
        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public void Init(Health player) => target = player;

        void FixedUpdate()
        {
            if (target == null || target.IsDead) return;

            Vector3 toTarget = target.transform.position - body.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance < 0.01f) return;

            Vector3 direction = toTarget / distance;
            Vector3 move = distance > contactRange * 0.8f ? direction : Vector3.zero;
            move += Separation();

            body.MoveRotation(Quaternion.LookRotation(direction));
            body.MovePosition(body.position + Vector3.ClampMagnitude(move, 1.5f) * (moveSpeed * Time.fixedDeltaTime));

            if (distance <= contactRange) target.TakeDamage(contactDamage);
        }

        // Cheap O(n^2) steering so enemies don't stack into one blob. Fine for < ~150 enemies.
        Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            Vector3 position = body.position;
            float radiusSq = separationRadius * separationRadius;
            foreach (var other in Active)
            {
                if (other == this) continue;
                Vector3 offset = position - other.body.position;
                offset.y = 0f;
                float sq = offset.sqrMagnitude;
                if (sq > 0.0001f && sq < radiusSq) push += offset / sq;
            }
            return push * separationStrength * 0.1f;
        }

        void OnDied(Health _)
        {
            Killed?.Invoke(this);
            poolable.Release();
        }
    }
}

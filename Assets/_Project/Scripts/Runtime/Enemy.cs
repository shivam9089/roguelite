using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Roguelite
{
    /// <summary>
    /// NavMesh-driven enemy with a small state machine. Melee enemies only chase; enemies with a
    /// <see cref="Weapon"/> keep their distance, need line of sight to shoot, and back off when crowded.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Poolable), typeof(NavMeshAgent))]
    public class Enemy : MonoBehaviour
    {
        public enum State { Idle, Chase, Attack, Retreat }

        public static readonly List<Enemy> Active = new();
        public static event Action<Enemy> Killed;

        // Statics survive play sessions when domain reload is disabled, so reset them explicitly.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active.Clear();
            Killed = null;
        }

        [Header("Melee")]
        [SerializeField] float contactDamage = 10f;
        [SerializeField] float contactRange = 1.1f;

        [Header("Ranged (leave Weapon empty for melee-only)")]
        [SerializeField] Weapon weapon;
        [SerializeField] float attackRange = 9f;
        [SerializeField] float retreatRange = 4f;

        [Header("AI")]
        [SerializeField] float repathInterval = 0.25f;
        [SerializeField] float turnSpeed = 540f;

        public State CurrentState { get; private set; }
        public NavMeshAgent Agent => agent;

        Health health, target;
        Vector3 knockbackVelocity;
        NavMeshAgent agent;
        Poolable poolable;
        float nextRepathTime;

        bool IsRanged => weapon != null;

        void Awake()
        {
            health = GetComponent<Health>();
            poolable = GetComponent<Poolable>();
            agent = GetComponent<NavMeshAgent>();
            health.Died += OnDied;
        }

        void OnEnable()
        {
            knockbackVelocity = Vector3.zero;
            Active.Add(this);
            CurrentState = State.Idle;
        }

        void OnDisable()
        {
            Active.Remove(this);
            target = null;
        }

        /// <summary>Push the enemy along the NavMesh. Heavier enemies (more max HP) are pushed less.</summary>
        public void ApplyKnockback(Vector3 velocity)
        {
            velocity.y = 0f;
            knockbackVelocity += velocity * (30f / Mathf.Max(30f, health.Max));
        }

        public void Init(Health player, float healthMultiplier = 1f)
        {
            target = player;
            agent.Warp(transform.position);
            if (!Mathf.Approximately(healthMultiplier, 1f))
                health.SetMaxHealth(health.Max * healthMultiplier, refill: true);
            SetState(State.Chase);
        }

        void Update()
        {
            if (knockbackVelocity.sqrMagnitude > 0.01f && agent.isOnNavMesh)
            {
                agent.Move(knockbackVelocity * Time.deltaTime); // Move() stays on the NavMesh, so no pushing through walls
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 40f * Time.deltaTime);
            }

            if (target == null || target.IsDead)
            {
                SetState(State.Idle);
                return;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance <= contactRange) target.TakeDamage(contactDamage);

            SetState(ChooseState(distance));

            switch (CurrentState)
            {
                case State.Chase:
                    MoveTo(target.transform.position);
                    break;
                case State.Retreat:
                    FaceTowards(toTarget);
                    MoveTo(transform.position - toTarget.normalized * 4f);
                    break;
                case State.Attack:
                    FaceTowards(toTarget);
                    if (Vector3.Angle(transform.forward, toTarget) < 10f) weapon.TryFire();
                    break;
            }
        }

        State ChooseState(float distance)
        {
            if (!IsRanged) return State.Chase;
            if (distance < retreatRange) return State.Retreat;
            // Hysteresis: once attacking, tolerate a little extra range so the state doesn't flicker.
            float range = CurrentState == State.Attack ? attackRange * 1.15f : attackRange;
            return distance <= range && HasLineOfSight() ? State.Attack : State.Chase;
        }

        void SetState(State next)
        {
            if (next == CurrentState) return;
            CurrentState = next;
            nextRepathTime = 0f;
            if (!agent.isOnNavMesh) return;

            bool moving = next is State.Chase or State.Retreat;
            agent.isStopped = !moving;
            if (!moving) agent.ResetPath();
            agent.updateRotation = next == State.Chase;
        }

        void MoveTo(Vector3 destination)
        {
            if (!agent.isOnNavMesh || Time.time < nextRepathTime) return;
            nextRepathTime = Time.time + repathInterval;
            agent.SetDestination(destination);
        }

        void FaceTowards(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        bool HasLineOfSight()
        {
            Vector3 from = weapon.Muzzle.position;
            Vector3 to = target.transform.position + Vector3.up;
            if (!Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
            return hit.collider.GetComponentInParent<Health>() == target;
        }

        void OnDied(Health _)
        {
            Killed?.Invoke(this);
            poolable.Release();
        }
    }
}

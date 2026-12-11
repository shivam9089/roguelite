using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Roguelite
{
    /// <summary>Top-down twin-stick controller: WASD/left stick to move, mouse/right stick to aim.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] float moveSpeed = 7f;
        [SerializeField] float acceleration = 60f;

        [Header("Dash")]
        [SerializeField] float dashSpeed = 22f;
        [SerializeField] float dashDuration = 0.15f;
        [SerializeField] float dashCooldown = 0.8f;

        [Header("References")]
        [SerializeField] Weapon weapon;
        [SerializeField] Camera aimCamera;

        CharacterController controller;
        Health health;
        PlayerStats stats;
        InputAction moveAction, lookAction, fireAction, dashAction;

        Vector3 velocity;
        Vector3 dashDirection;
        float dashEndTime, nextDashTime, verticalSpeed;

        public event Action Dashed;

        public bool IsDashing => Time.time < dashEndTime;
        public float DashCooldownRemaining => Mathf.Max(0f, nextDashTime - Time.time);
        public float DashCooldownTotal => dashCooldown * (stats != null ? stats.DashCooldownMultiplier : 1f);

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            stats = GetComponent<PlayerStats>();
            if (aimCamera == null) aimCamera = Camera.main;

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            lookAction = new InputAction("Look", InputActionType.Value, "<Gamepad>/rightStick");

            fireAction = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            fireAction.AddBinding("<Gamepad>/rightTrigger");

            dashAction = new InputAction("Dash", InputActionType.Button, "<Keyboard>/space");
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding("<Gamepad>/buttonSouth");

            health.Died += _ => enabled = false;
        }

        void OnEnable()
        {
            moveAction.Enable(); lookAction.Enable(); fireAction.Enable(); dashAction.Enable();
        }

        void OnDisable()
        {
            moveAction.Disable(); lookAction.Disable(); fireAction.Disable(); dashAction.Disable();
            health.IsInvulnerable = false;
        }

        void OnDestroy()
        {
            moveAction.Dispose(); lookAction.Dispose(); fireAction.Dispose(); dashAction.Dispose();
        }

        void Update()
        {
            if (Time.timeScale == 0f) return; // paused (upgrade screen)

            Vector2 moveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            Vector3 desired = new Vector3(moveInput.x, 0f, moveInput.y) * (moveSpeed * (stats != null ? stats.MoveSpeedMultiplier : 1f));

            if (dashAction.WasPressedThisFrame() && Time.time >= nextDashTime)
            {
                dashDirection = desired.sqrMagnitude > 0.01f ? desired.normalized : transform.forward;
                dashEndTime = Time.time + dashDuration;
                nextDashTime = Time.time + dashCooldown * (stats != null ? stats.DashCooldownMultiplier : 1f);
                Dashed?.Invoke();
            }

            health.IsInvulnerable = IsDashing; // i-frames while dashing

            velocity = IsDashing
                ? dashDirection * dashSpeed
                : Vector3.MoveTowards(velocity, desired, acceleration * Time.deltaTime);

            verticalSpeed = controller.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
            controller.Move((velocity + Vector3.up * verticalSpeed) * Time.deltaTime);

            Aim();

            if (fireAction.IsPressed() && weapon != null && !IsDashing) weapon.TryFire();
        }

        void Aim()
        {
            Vector3 direction;
            Vector2 stick = lookAction.ReadValue<Vector2>();

            if (stick.sqrMagnitude > 0.1f)
            {
                direction = new Vector3(stick.x, 0f, stick.y);
            }
            else if (Mouse.current != null && aimCamera != null)
            {
                Ray ray = aimCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                var plane = new Plane(Vector3.up, transform.position);
                if (!plane.Raycast(ray, out float distance)) return;
                direction = ray.GetPoint(distance) - transform.position;
                direction.y = 0f;
            }
            else return;

            if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}

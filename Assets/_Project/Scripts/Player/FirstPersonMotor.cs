using System;
using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Ground movement on a CharacterController.
    ///
    /// It never reads input: <see cref="SetMoveInput"/>, <see cref="RequestJump"/>
    /// and <see cref="SetSprint"/> are the whole contract, so a local input driver,
    /// a replay, a bot or a network owner can all drive the same body. Yaw lives in
    /// <see cref="FirstPersonLook"/>; this component only translates and rotates
    /// around nothing (movement uses the body's own forward/right).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonMotor : MonoBehaviour
    {
        [Header("Speed (m/s)")]
        [SerializeField] private float walkSpeed = GameConstants.WalkSpeed;
        [SerializeField] private float sprintSpeed = GameConstants.SprintSpeed;
        [SerializeField] private float groundAcceleration = GameConstants.GroundAcceleration;
        [SerializeField] private float groundDeceleration = GameConstants.GroundDeceleration;
        [Range(0f, 1f)]
        [SerializeField] private float airControlFactor = GameConstants.AirControlFactor;

        [Header("Vertical")]
        [SerializeField] private float jumpHeight = GameConstants.JumpHeight;
        [SerializeField] private float gravity = GameConstants.Gravity;
        [SerializeField] private float maxFallSpeed = GameConstants.MaxFallSpeed;
        [SerializeField] private float coyoteTime = GameConstants.CoyoteTime;
        [SerializeField] private float jumpBufferTime = GameConstants.JumpBufferTime;

        private CharacterController controller;
        private Vector2 moveInput;
        private bool sprintHeld;
        private bool inputEnabled = true;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float lastGroundedTime = float.NegativeInfinity;
        private float jumpRequestedTime = float.NegativeInfinity;
        private bool wasGrounded;

        /// <summary>Fired on the frame the jump actually leaves the ground.</summary>
        public event Action Jumped;

        public event Action Landed;

        public bool IsGrounded => controller != null && controller.enabled && controller.isGrounded;

        public bool InputEnabled => inputEnabled;

        public float HorizontalSpeed => horizontalVelocity.magnitude;

        public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        // ------------------------------------------------------------------
        // Input contract
        // ------------------------------------------------------------------
        public void SetMoveInput(Vector2 input)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetSprint(bool held)
        {
            sprintHeld = held;
        }

        /// <summary>Requests a jump; the buffer makes it land on the next grounded frame.</summary>
        public void RequestJump()
        {
            jumpRequestedTime = Time.time;
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled)
            {
                moveInput = Vector2.zero;
                sprintHeld = false;
            }
        }

        /// <summary>Snap the body (respawn, lobby teleport). Cancels all velocity.</summary>
        public void Teleport(Vector3 position)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = wasEnabled;

            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        // ------------------------------------------------------------------
        private void Update()
        {
            if (controller == null || !controller.enabled) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool grounded = controller.isGrounded;
            if (grounded)
            {
                lastGroundedTime = Time.time;
                if (!wasGrounded) Landed?.Invoke();
            }
            wasGrounded = grounded;

            ApplyHorizontal(dt, grounded);
            ApplyVertical(dt, grounded);

            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
        }

        private void ApplyHorizontal(float dt, bool grounded)
        {
            Vector3 wish = inputEnabled
                ? transform.right * moveInput.x + transform.forward * moveInput.y
                : Vector3.zero;

            float magnitude = Mathf.Min(wish.magnitude, 1f);
            float speed = inputEnabled && sprintHeld ? sprintSpeed : walkSpeed;
            Vector3 desired = magnitude > 0.001f ? wish.normalized * (speed * magnitude) : Vector3.zero;

            bool speedingUp = desired.sqrMagnitude > horizontalVelocity.sqrMagnitude;
            float rate = grounded
                ? (speedingUp ? groundAcceleration : groundDeceleration)
                : groundAcceleration * airControlFactor;

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, rate * dt);
        }

        private void ApplyVertical(float dt, bool grounded)
        {
            bool wantsJump = Time.time - jumpRequestedTime <= jumpBufferTime;
            bool mayJump = Time.time - lastGroundedTime <= coyoteTime;

            if (wantsJump && mayJump)
            {
                // v = sqrt(2 * g * h) so the apex is exactly jumpHeight metres up.
                verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                jumpRequestedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
                Jumped?.Invoke();
                return;
            }

            if (grounded && verticalVelocity < 0f)
            {
                // Small downward bias keeps the controller glued to slopes and stairs.
                verticalVelocity = -2f;
                return;
            }

            verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, -maxFallSpeed);
        }
    }
}

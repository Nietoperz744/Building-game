using System;
using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Ground movement on a CharacterController.
    ///
    /// It never reads input: <see cref="SetMoveInput"/>, <see cref="SetSprint"/>,
    /// <see cref="SetJumpHeld"/> and <see cref="RequestJump"/> are the whole
    /// contract, so a local driver, a replay, a bot or a network owner can all
    /// drive the same body. Yaw lives in <see cref="FirstPersonLook"/>.
    ///
    /// Feel rules baked in here:
    ///   - standing still is sticky (a short downward probe), so steps and slope
    ///     crests do not flicker the body into the air for a frame;
    ///   - movement follows the ground plane, so walking across a slope does not
    ///     lose speed;
    ///   - air movement only steers, it never brakes: a jump keeps momentum;
    ///   - one fixed jump arc, and holding jump keeps hopping on every landing;
    ///   - ceilings stop the rise without killing the slide.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonMotor : MonoBehaviour
    {
        [Header("Speed (m/s)")]
        [SerializeField] private float walkSpeed = GameConstants.WalkSpeed;
        [SerializeField] private float sprintSpeed = GameConstants.SprintSpeed;
        [SerializeField] private float groundAcceleration = GameConstants.GroundAcceleration;
        [SerializeField] private float groundDeceleration = GameConstants.GroundDeceleration;
        [SerializeField] private float airAcceleration = GameConstants.AirAcceleration;

        [Header("Vertical")]
        [SerializeField] private float jumpHeight = GameConstants.JumpHeight;
        [SerializeField] private float gravity = GameConstants.Gravity;
        [SerializeField] private float maxFallSpeed = GameConstants.MaxFallSpeed;
        [SerializeField] private float coyoteTime = GameConstants.CoyoteTime;
        [SerializeField] private float jumpBufferTime = GameConstants.JumpBufferTime;

        [Header("Ground")]
        [SerializeField] private LayerMask groundMask = ~0;

        private CharacterController controller;
        private readonly RaycastHit[] probeHits = new RaycastHit[8];

        private Vector2 moveInput;
        private bool sprintHeld;
        private bool jumpHeld;
        private bool inputEnabled = true;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private Vector3 groundNormal = Vector3.up;
        private float lastGroundedTime = float.NegativeInfinity;
        private float jumpRequestedTime = float.NegativeInfinity;
        private float jumpStartedTime = float.NegativeInfinity;
        private float fallSpeed;
        private bool wasGrounded;

        /// <summary>Fired on the frame the jump actually leaves the ground.</summary>
        public event Action Jumped;

        /// <summary>Fired on touchdown with the impact speed in m/s.</summary>
        public event Action<float> Landed;

        public bool IsGrounded { get; private set; }
        public bool InputEnabled => inputEnabled;
        public float HorizontalSpeed => horizontalVelocity.magnitude;
        public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;
        public Vector3 GroundNormal => groundNormal;

        public bool IsSprinting =>
            sprintHeld && IsGrounded && horizontalVelocity.magnitude > walkSpeed + 0.15f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (controller != null) IsGrounded = controller.isGrounded;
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

        public void SetJumpHeld(bool held)
        {
            jumpHeld = held;
        }

        /// <summary>Requests a jump; the buffer makes it land on the next grounded frame.</summary>
        public void RequestJump()
        {
            jumpRequestedTime = Time.time;
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (enabled) return;

            moveInput = Vector2.zero;
            sprintHeld = false;
            jumpHeld = false;
        }

        /// <summary>Snap the body (respawn, lobby teleport). Cancels all velocity.</summary>
        public void Teleport(Vector3 position)
        {
            if (controller == null) return;

            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = wasEnabled;

            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            fallSpeed = 0f;
            IsGrounded = false;
            wasGrounded = false;
        }

        // ------------------------------------------------------------------
        private void Update()
        {
            if (controller == null || !controller.enabled) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool grounded = EvaluateGround();
            IsGrounded = grounded;

            if (grounded) lastGroundedTime = Time.time;

            ApplyHorizontal(dt, grounded);
            ApplyVertical(dt, grounded);

            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);

            // A ceiling stops the rise but not the horizontal slide.
            if ((controller.collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            if (grounded && !wasGrounded)
            {
                Landed?.Invoke(fallSpeed);
            }

            wasGrounded = grounded;
        }

        /// <summary>
        /// <c>CharacterController.isGrounded</c> drops to false for a frame whenever
        /// the body crosses a step or a slope crest. A short downward probe turns
        /// that flicker into a stable "still standing", which is what stops the
        /// visible bounce when walking over anything uneven.
        /// </summary>
        private bool EvaluateGround()
        {
            if (controller.isGrounded)
            {
                SampleGroundNormal();
                return true;
            }

            // Only a fallback for the frame where isGrounded flickers, so the probe
            // reaches barely past the capsule's own feet. The old long probe found
            // the floor from near the top of a jump, which read as "grounded" in
            // mid-air and allowed a second jump.
            if (verticalVelocity > 0f || Time.time - jumpStartedTime < 0.2f) return false;

            Vector3 origin = transform.position + Vector3.up * (controller.height * 0.5f);
            float distance = controller.height * 0.5f + controller.skinWidth + 0.05f;

            int count = Physics.RaycastNonAlloc(origin, Vector3.down, probeHits, distance,
                groundMask, QueryTriggerInteraction.Ignore);

            bool found = false;
            float nearest = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var hit = probeHits[i];
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform.root)) continue;
                if (hit.normal.y < 0.2f) continue;
                if (hit.distance >= nearest) continue;

                nearest = hit.distance;
                groundNormal = hit.normal;
                found = true;
            }

            return found;
        }

        private void SampleGroundNormal()
        {
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            float distance = controller.height * 0.5f + 0.5f;

            int count = Physics.RaycastNonAlloc(origin, Vector3.down, probeHits, distance,
                groundMask, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = probeHits[i];
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform.root)) continue;
                if (hit.distance >= nearest) continue;

                nearest = hit.distance;
                groundNormal = hit.normal;
            }
        }

        private void ApplyHorizontal(float dt, bool grounded)
        {
            Vector3 wish = inputEnabled
                ? transform.right * moveInput.x + transform.forward * moveInput.y
                : Vector3.zero;

            if (wish.sqrMagnitude > 1f) wish.Normalize();

            float speed = sprintHeld ? sprintSpeed : walkSpeed;
            Vector3 desired = wish * speed;

            // Follow the ground instead of the horizon: crossing a slope keeps
            // the speed the player asked for.
            Vector3 up = grounded ? groundNormal : Vector3.up;
            if (up.y > 0.1f) desired = Vector3.ProjectOnPlane(desired, up);

            if (grounded)
            {
                bool releasing = wish.sqrMagnitude < 0.0001f;
                float rate = releasing || desired.sqrMagnitude < horizontalVelocity.sqrMagnitude
                    ? groundDeceleration
                    : groundAcceleration;

                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, rate * dt);
                return;
            }

            // In the air, input steers but never brakes: landing keeps momentum.
            if (wish.sqrMagnitude < 0.0001f) return;

            Vector3 planar = new Vector3(desired.x, 0f, desired.z);
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, planar, airAcceleration * dt);
        }

        private void ApplyVertical(float dt, bool grounded)
        {
            // Holding jump keeps hopping: one jump per landing, and never in mid-air.
            bool wantsJump = jumpHeld || Time.time - jumpRequestedTime <= jumpBufferTime;
            bool mayJump = Time.time - lastGroundedTime <= coyoteTime;

            if (wantsJump && mayJump)
            {
                // v = sqrt(2 * g * h) so the apex is exactly jumpHeight metres up.
                // One fixed arc: no jump cut, no extra height for holding longer.
                verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                jumpRequestedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
                jumpStartedTime = Time.time;
                Jumped?.Invoke();
                return;
            }

            if (grounded && verticalVelocity <= 0f)
            {
                // Small downward bias keeps the controller glued to slopes and stairs.
                verticalVelocity = -2f;
                fallSpeed = 0f;
                return;
            }

            fallSpeed = Mathf.Max(0f, -verticalVelocity);
            verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, -maxFallSpeed);
        }
    }
}

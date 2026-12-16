using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Everything the camera does that the body should not feel: step smoothing,
    /// a restrained head bob, a landing dip and a sprint field-of-view push.
    ///
    /// It runs in LateUpdate, after the motor has moved the body, and only ever
    /// changes the camera's local position and FOV. Nothing here affects movement,
    /// so it can be switched off wholesale without changing how the player plays.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [SerializeField] private Camera targetCamera;

        [Header("Steps")]
        [Tooltip("How fast the visual offset from a stair step settles back to zero.")]
        [SerializeField] private float stepSmoothingRate = GameConstants.StepSmoothingRate;

        [Tooltip("Steps taller than this are treated as falls, not stairs.")]
        [SerializeField] private float maxSmoothedStep = GameConstants.StepSmoothingMaxStep;

        [Header("Head bob")]
        [SerializeField] private bool bobEnabled = true;

        [Tooltip("Apply saved camera preferences from the title screen settings.")]
        [SerializeField] private bool useSavedSettings = true;
        [SerializeField] private float bobAmplitude = GameConstants.HeadBobAmplitude;
        [SerializeField] private float bobFrequency = GameConstants.HeadBobFrequency;
        [SerializeField] private float bobSideScale = GameConstants.HeadBobSideScale;

        [Header("Landing")]
        [SerializeField] private float landingDipPerMetre = GameConstants.LandingDipScale;
        [SerializeField] private float landingDipMax = 0.14f;
        [SerializeField] private float landingDipReturnRate = 7f;

        [Header("Field of view")]
        [SerializeField] private float baseFieldOfView = GameConstants.FieldOfView;
        [SerializeField] private float sprintFieldOfView = GameConstants.SprintFieldOfView;
        [SerializeField] private float fieldOfViewLerpSeconds = GameConstants.FieldOfViewLerpSeconds;

        private Vector3 baseLocalPosition;
        private float lastBodyY;
        private float stepOffset;
        private float bobPhase;
        private float bobWeight;
        private float landingDip;
        private float currentFieldOfView;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (motor == null) motor = GetComponentInParent<FirstPersonMotor>();

            if (useSavedSettings)
            {
                bobEnabled = GameSettings.HeadBob;
                baseFieldOfView = GameSettings.FieldOfView;
            }

            baseLocalPosition = transform.localPosition;
            lastBodyY = transform.parent != null ? transform.parent.position.y : transform.position.y;
            currentFieldOfView = baseFieldOfView;

            if (targetCamera != null) targetCamera.fieldOfView = baseFieldOfView;
        }

        private void OnEnable()
        {
            if (motor != null) motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Landed -= OnLanded;
        }

        private void OnLanded(float impact)
        {
            if (impact <= 1.5f) return;

            landingDip = Mathf.Min(landingDipMax, landingDip + impact * landingDipPerMetre);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateStepSmoothing(dt);
            UpdateBob(dt);
            UpdateFieldOfView(dt);

            landingDip *= Mathf.Exp(-landingDipReturnRate * dt);
            if (landingDip < 0.0005f) landingDip = 0f;

            float bobY = 0f;
            float bobX = 0f;

            if (bobEnabled && bobWeight > 0.001f)
            {
                bobY = Mathf.Sin(bobPhase * 2f) * bobAmplitude * bobWeight;
                bobX = Mathf.Sin(bobPhase) * bobAmplitude * bobSideScale * bobWeight;
            }

            transform.localPosition = baseLocalPosition + new Vector3(bobX, stepOffset + bobY - landingDip, 0f);
        }

        /// <summary>
        /// The body teleports up by a step height when a CharacterController
        /// climbs a stair. Pushing the camera down by the same amount and letting
        /// it settle makes stairs read as a climb instead of a jump cut.
        /// </summary>
        private void UpdateStepSmoothing(float dt)
        {
            if (motor != null && transform.parent != null)
            {
                float bodyY = transform.parent.position.y;
                float delta = bodyY - lastBodyY;

                if (motor.IsGrounded && delta > 0.001f && delta <= maxSmoothedStep)
                {
                    stepOffset -= delta;
                }

                lastBodyY = bodyY;
            }

            if (Mathf.Abs(stepOffset) < 0.0005f) stepOffset = 0f;
            else stepOffset *= Mathf.Exp(-stepSmoothingRate * dt);
        }

        private void UpdateBob(float dt)
        {
            if (motor == null) return;

            float speed01 = Mathf.Clamp01(motor.HorizontalSpeed / GameConstants.WalkSpeed);
            float target = motor.IsGrounded ? speed01 : 0f;

            bobWeight = Mathf.MoveTowards(bobWeight, target, dt * 5f);
            if (bobWeight <= 0.001f) return;

            bobPhase += dt * bobFrequency * Mathf.Lerp(1f, 1.3f, speed01);
            if (bobPhase > Mathf.PI * 200f) bobPhase -= Mathf.PI * 200f;
        }

        private void UpdateFieldOfView(float dt)
        {
            if (targetCamera == null) return;

            float sprintOffset = sprintFieldOfView - GameConstants.FieldOfView;
            float target = motor != null && motor.IsSprinting
                ? Mathf.Clamp(baseFieldOfView + sprintOffset,
                    GameConstants.FieldOfViewMin, GameConstants.FieldOfViewMax)
                : baseFieldOfView;
            float blend = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, fieldOfViewLerpSeconds));

            currentFieldOfView = Mathf.Lerp(currentFieldOfView, target, blend);
            targetCamera.fieldOfView = currentFieldOfView;
        }
    }
}

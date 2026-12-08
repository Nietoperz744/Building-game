using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Yaw on the body, pitch on the camera.
    ///
    /// Mouse movement is a count, not the gap between two frames, so sensitivity
    /// is degrees per count and the feel is identical at 30, 60 or 240 fps. The
    /// old value was 2.2 degrees per *pixel*, which turned the player 180 degrees
    /// in about 8 cm of mouse travel; the default now is a normal FPS speed and
    /// <see cref="sensitivity"/> multiplies it from a settings slider.
    ///
    /// Delta is accumulated and applied in LateUpdate, after the body has moved,
    /// so a look during a step does not fight the motor's position change.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour
    {
        [Tooltip("Usually the camera child. Defaults to the first Camera in children.")]
        [SerializeField] private Transform pitchTarget;

        [Tooltip("Multiplier on the default speed: 1 is normal, 0.5 is half, 2 is twice.")]
        [Range(GameConstants.LookSensitivityMin, GameConstants.LookSensitivityMax)]
        [SerializeField] private float sensitivity = GameConstants.LookSensitivityDefault;

        [SerializeField] private bool invertY;

        [Tooltip("Sub-frame smoothing. 0 is raw; ~0.03 s removes cheap-mouse spikes without lag.")]
        [Range(0f, 0.2f)]
        [SerializeField] private float smoothingSeconds = GameConstants.LookSmoothingSeconds;

        [SerializeField] private float minPitch = -GameConstants.MaxPitchAngle;
        [SerializeField] private float maxPitch = GameConstants.MaxPitchAngle;

        [SerializeField] private bool lockCursorOnStart = true;

        [Tooltip("Pull sensitivity and invert from the title screen settings. Turn off to keep the Inspector values.")]
        [SerializeField] private bool useSavedSettings = true;

        private Vector2 pending;
        private float pitch;

        public float Pitch => pitch;
        public float Yaw => transform.eulerAngles.y;
        public float Sensitivity => sensitivity;
        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;

        private void Awake()
        {
            if (pitchTarget == null)
            {
                var camera = GetComponentInChildren<Camera>();
                if (camera != null) pitchTarget = camera.transform;
            }
        }

        private void Start()
        {
            if (useSavedSettings)
            {
                SetSensitivity(GameSettings.LookSensitivity);
                SetInvertY(GameSettings.InvertY);
            }

            if (lockCursorOnStart) SetCursorLocked(true);
        }

        /// <summary>
        /// Alt-tabbing releases the cursor. Coming back must not leave the player
        /// unable to look around, so the lock is reclaimed on focus.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && lockCursorOnStart) SetCursorLocked(true);
        }

        /// <summary>Adds mouse counts for this frame; applied in <see cref="LateUpdate"/>.</summary>
        public void AddLook(Vector2 delta)
        {
            if (delta.sqrMagnitude <= 0f) return;

            pending += delta * (sensitivity * GameConstants.LookDegreesPerCount);
        }

        private void LateUpdate()
        {
            if (pending.sqrMagnitude <= 0f) return;

            float dt = Time.unscaledDeltaTime;

            Vector2 applied;
            if (smoothingSeconds <= 0.0001f)
            {
                applied = pending;
                pending = Vector2.zero;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-dt / smoothingSeconds);
                applied = pending * blend;
                pending -= applied;
            }

            if (applied.sqrMagnitude <= 0f) return;

            transform.Rotate(0f, applied.x, 0f, Space.Self);
            SetPitch(pitch - applied.y * (invertY ? -1f : 1f));
        }

        public void SetPitch(float degrees)
        {
            pitch = Mathf.Clamp(degrees, minPitch, maxPitch);
            if (pitchTarget != null)
            {
                pitchTarget.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        /// <summary>Face a direction without a camera snap (spawn, network correction).</summary>
        public void SetYaw(float degrees)
        {
            pending = Vector2.zero;
            transform.rotation = Quaternion.Euler(0f, degrees, 0f);
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Sensitivity multiplier, clamped to the slider range.</summary>
        public void SetSensitivity(float scale)
        {
            sensitivity = Mathf.Clamp(scale, GameConstants.LookSensitivityMin, GameConstants.LookSensitivityMax);
        }

        public void SetInvertY(bool inverted)
        {
            invertY = inverted;
        }

        public void SetSmoothing(float seconds)
        {
            smoothingSeconds = Mathf.Clamp(seconds, 0f, 0.2f);
        }

        /// <summary>Drops queued rotation, so pausing never turns the view on resume.</summary>
        public void ClearPending()
        {
            pending = Vector2.zero;
        }
    }
}

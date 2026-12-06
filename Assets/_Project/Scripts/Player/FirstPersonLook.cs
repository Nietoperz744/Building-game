using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Yaw on the body, pitch on the camera. No input reading: whoever owns input
    /// calls <see cref="AddLook"/> with a frame delta in pixels.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour
    {
        [Tooltip("Usually the camera child. Defaults to the first Camera in children.")]
        [SerializeField] private Transform pitchTarget;

        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [SerializeField] private float sensitivity = GameConstants.MouseSensitivity;

        [SerializeField] private float minPitch = -GameConstants.MaxPitchAngle;
        [SerializeField] private float maxPitch = GameConstants.MaxPitchAngle;

        [SerializeField] private bool lockCursorOnStart = true;

        private float pitch;

        public float Pitch => pitch;

        public float Yaw => transform.eulerAngles.y;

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
            if (lockCursorOnStart) SetCursorLocked(true);
        }

        /// <summary>Applies a look delta. Frame-rate independent because the delta is a mouse delta.</summary>
        public void AddLook(Vector2 delta)
        {
            if (delta.sqrMagnitude <= 0f) return;

            transform.Rotate(0f, delta.x * sensitivity, 0f, Space.Self);
            SetPitch(pitch - delta.y * sensitivity);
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
            transform.rotation = Quaternion.Euler(0f, degrees, 0f);
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetSensitivity(float degreesPerPixel)
        {
            sensitivity = Mathf.Max(0.01f, degreesPerPixel);
        }
    }
}

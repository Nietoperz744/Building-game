using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Legacy Input Manager implementation (Unity's default axes: Horizontal,
    /// Vertical, Mouse X, Mouse Y, Jump, Fire1).
    ///
    /// Everything is inside ENABLE_LEGACY_INPUT_MANAGER so the project keeps
    /// compiling if Active Input Handling is switched to "Input System Package".
    /// In that case this component reports nothing, and PlayerInputDriver logs it.
    /// </summary>
    public class LegacyPlayerInput : MonoBehaviour, IPlayerInput
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        [Tooltip("Multiplier on the raw mouse axes; feel is tuned in FirstPersonLook.")]
        [SerializeField] private float mouseScale = 1f;

        [SerializeField] private KeyCode interactKey = KeyCode.E;

        private bool jumpPressed;

        public Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        public Vector2 LookDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * mouseScale;

        public bool SprintHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        public bool JumpPressed => jumpPressed;

        public bool InteractHeld => Input.GetKey(interactKey) || Input.GetMouseButton(0);

        private void Update()
        {
            if (Input.GetButtonDown("Jump")) jumpPressed = true;
        }

        public void Consume() => jumpPressed = false;
#else
        public Vector2 Move => Vector2.zero;
        public Vector2 LookDelta => Vector2.zero;
        public bool SprintHeld => false;
        public bool JumpPressed => false;
        public bool InteractHeld => false;

        public void Consume() { }
#endif
    }
}

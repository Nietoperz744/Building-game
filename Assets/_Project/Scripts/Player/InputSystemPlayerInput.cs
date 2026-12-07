using UnityEngine;
using UnityEngine.InputSystem;

namespace BuildingGame.Player
{
    /// <summary>
    /// Input System implementation of <see cref="IPlayerInput"/>.
    ///
    /// The action map is built in code rather than loaded from a .inputactions
    /// asset: the bindings then live in version control as readable C# and there
    /// is no asset/guid to lose. When rebinding UI arrives, this can be swapped
    /// for an InputActionAsset without touching the motor, the look or the
    /// interactor.
    ///
    /// Movement is a 2D composite (WASD / arrows / left stick), look is the raw
    /// mouse delta in pixels per frame, and everything else is a held button.
    /// </summary>
    public class InputSystemPlayerInput : MonoBehaviour, IPlayerInput
    {
        [Tooltip("Multiplier on the raw mouse delta; the per-pixel feel is tuned in FirstPersonLook.")]
        [SerializeField] private float mouseScale = 1f;

        private InputAction move;
        private InputAction look;
        private InputAction jump;
        private InputAction sprint;
        private InputAction interact;

        private bool jumpPressed;

        public Vector2 Move => move.ReadValue<Vector2>();

        public Vector2 LookDelta => look.ReadValue<Vector2>() * mouseScale;

        public bool SprintHeld => sprint.IsPressed();

        public bool JumpPressed => jumpPressed;

        public bool InteractHeld => interact.IsPressed();

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta",
                expectedControlType: "Vector2");

            jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            jump.performed += OnJumpPerformed;

            sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Keyboard>/rightShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Mouse>/leftButton");
            interact.AddBinding("<Gamepad>/buttonWest");

            move.Enable();
            look.Enable();
            jump.Enable();
            sprint.Enable();
            interact.Enable();
        }

        private void OnEnable()
        {
            // Awake may already have enabled them; Enable() is idempotent and this
            // covers a component that was disabled and re-enabled at runtime.
            move?.Enable();
            look?.Enable();
            jump?.Enable();
            sprint?.Enable();
            interact?.Enable();
        }

        private void OnDisable()
        {
            move?.Disable();
            look?.Disable();
            jump?.Disable();
            sprint?.Disable();
            interact?.Disable();
        }

        private void OnDestroy()
        {
            if (jump != null) jump.performed -= OnJumpPerformed;

            move?.Dispose();
            look?.Dispose();
            jump?.Dispose();
            sprint?.Dispose();
            interact?.Dispose();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            jumpPressed = true;
        }

        public void Consume()
        {
            jumpPressed = false;
        }
    }
}

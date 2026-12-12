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
    /// mouse delta in counts, 1-9 pick a tool and the wheel cycles the belt.
    /// </summary>
    public class InputSystemPlayerInput : MonoBehaviour, IPlayerInput
    {
        [Tooltip("Multiplier on the raw mouse delta. Sensitivity proper lives in FirstPersonLook.")]
        [SerializeField] private float mouseScale = 1f;

        private InputAction move;
        private InputAction look;
        private InputAction jump;
        private InputAction sprint;
        private InputAction interact;
        private InputAction scroll;
        private InputAction[] toolSlots;

        private bool jumpPressed;
        private int toolSlotPressed;
        private bool scrollLatched;

        public Vector2 Move => move.ReadValue<Vector2>();

        public Vector2 LookDelta => look.ReadValue<Vector2>() * mouseScale;

        public bool SprintHeld => sprint.IsPressed();

        public bool JumpPressed => jumpPressed;

        public bool JumpHeld => jump.IsPressed();

        public bool InteractHeld => interact.IsPressed();

        public int ToolSlotPressed => toolSlotPressed;

        /// <summary>
        /// One step per notch. Raw scroll stays above zero for several frames on
        /// some mice, which without a latch cycles the whole belt on one click.
        /// </summary>
        public float ScrollDelta
        {
            get
            {
                float raw = scroll.ReadValue<Vector2>().y;

                if (Mathf.Abs(raw) < 0.1f)
                {
                    scrollLatched = false;
                    return 0f;
                }

                if (scrollLatched) return 0f;

                scrollLatched = true;
                return Mathf.Sign(raw);
            }
        }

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
            look.AddBinding("<Gamepad>/rightStick", processors: "scaleVector2(x=140,y=140)");

            jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            jump.performed += OnJumpPerformed;

            sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Keyboard>/rightShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Mouse>/leftButton");
            interact.AddBinding("<Gamepad>/buttonWest");

            scroll = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll",
                expectedControlType: "Vector2");

            toolSlots = new InputAction[ToolBelt.SlotCount];
            for (int i = 0; i < toolSlots.Length; i++)
            {
                int slot = i;
                toolSlots[i] = new InputAction("Tool" + (i + 1), InputActionType.Button,
                    "<Keyboard>/" + (i + 1));
                toolSlots[i].performed += _ => toolSlotPressed = slot + 1;
            }

            EnableAll();
        }

        private void OnEnable()
        {
            // Awake may already have enabled them; Enable() is idempotent and this
            // covers a component that was disabled and re-enabled at runtime.
            EnableAll();
        }

        private void OnDisable()
        {
            // Do not replay one-shot inputs after a pause or component toggle.
            jumpPressed = false;
            toolSlotPressed = 0;
            scrollLatched = false;

            move?.Disable();
            look?.Disable();
            jump?.Disable();
            sprint?.Disable();
            interact?.Disable();
            scroll?.Disable();

            if (toolSlots != null)
            {
                for (int i = 0; i < toolSlots.Length; i++) toolSlots[i]?.Disable();
            }
        }

        private void OnDestroy()
        {
            if (jump != null) jump.performed -= OnJumpPerformed;

            move?.Dispose();
            look?.Dispose();
            jump?.Dispose();
            sprint?.Dispose();
            interact?.Dispose();
            scroll?.Dispose();

            if (toolSlots != null)
            {
                for (int i = 0; i < toolSlots.Length; i++) toolSlots[i]?.Dispose();
            }
        }

        private void EnableAll()
        {
            move?.Enable();
            look?.Enable();
            jump?.Enable();
            sprint?.Enable();
            interact?.Enable();
            scroll?.Enable();

            if (toolSlots != null)
            {
                for (int i = 0; i < toolSlots.Length; i++) toolSlots[i]?.Enable();
            }
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            jumpPressed = true;
        }

        public void Consume()
        {
            jumpPressed = false;
            toolSlotPressed = 0;
        }
    }
}

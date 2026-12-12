using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Glue between an <see cref="IPlayerInput"/> source and the body: reads once
    /// per frame, pushes into look/motor/tool belt/interactor. This is the only
    /// file to swap when the input backend changes, and the only file a network
    /// layer needs to disable for remote players.
    ///
    /// Holding use is not "press every frame": <see cref="PlayerInteractor"/>
    /// owns the action cadence, so a held button swings a tool at the tool's own
    /// rhythm instead of once per rendered frame.
    /// </summary>
    public class PlayerInputDriver : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [SerializeField] private FirstPersonLook look;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private ToolBelt toolBelt;

        [Tooltip("Any component implementing IPlayerInput. Defaults to one on this object.")]
        [SerializeField] private MonoBehaviour inputSource;

        private IPlayerInput input;

        public bool InputEnabled { get; private set; } = true;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<FirstPersonMotor>();
            if (look == null) look = GetComponent<FirstPersonLook>();
            if (interactor == null) interactor = GetComponent<PlayerInteractor>();
            if (toolBelt == null) toolBelt = GetComponent<ToolBelt>();

            input = inputSource as IPlayerInput;
            if (input == null) input = GetComponent<IPlayerInput>();

            if (input == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerInputDriver)}: no {nameof(IPlayerInput)} found. " +
                    "Add an InputSystemPlayerInput (or another input source) to the player.", this);
                enabled = false;
                return;
            }

            PushHeldTool();
        }

        private void OnEnable()
        {
            if (toolBelt != null) toolBelt.SelectionChanged += OnToolSelected;
        }

        private void OnDisable()
        {
            if (toolBelt != null) toolBelt.SelectionChanged -= OnToolSelected;
        }

        private void OnToolSelected(ToolDefinition tool)
        {
            PushHeldTool();
        }

        private void PushHeldTool()
        {
            if (interactor == null) return;

            interactor.SetHeldTool(toolBelt != null ? toolBelt.HeldTool : interactor.HeldTool);
        }

        private void Update()
        {
            if (!InputEnabled || input == null) return;

            look.AddLook(input.LookDelta);

            motor.SetMoveInput(input.Move);
            motor.SetSprint(input.SprintHeld);
            motor.SetJumpHeld(input.JumpHeld);

            if (input.JumpPressed) motor.RequestJump();

            if (toolBelt != null)
            {
                int slot = input.ToolSlotPressed;
                if (slot > 0) toolBelt.Select(slot - 1);

                float scroll = input.ScrollDelta;
                if (Mathf.Abs(scroll) > 0.01f) toolBelt.Cycle(scroll > 0f ? 1 : -1);
            }

            if (input.InteractHeld && interactor != null) interactor.TryInteract();

            input.Consume();
        }

        /// <summary>
        /// False while a menu is open, a cutscene plays, or this body belongs to a
        /// remote network player. Releases the mouse so the UI is usable.
        /// </summary>
        public void SetInputEnabled(bool enabledState)
        {
            InputEnabled = enabledState;
            if (motor != null) motor.SetInputEnabled(enabledState);

            // Discard one-shot actions queued while a menu or cinematic had control.
            if (!enabledState) input?.Consume();

            if (look != null)
            {
                look.SetCursorLocked(enabledState);
                if (!enabledState) look.ClearPending();
            }
        }
    }
}

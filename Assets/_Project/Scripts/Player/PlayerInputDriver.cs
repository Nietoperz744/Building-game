using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// Glue between an <see cref="IPlayerInput"/> source and the body: reads once
    /// per frame, pushes into look/motor/interactor. This is the only file to swap
    /// when the input backend changes, and the only file a network layer needs to
    /// disable for remote players.
    /// </summary>
    public class PlayerInputDriver : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [SerializeField] private FirstPersonLook look;
        [SerializeField] private PlayerInteractor interactor;

        [Tooltip("Any component implementing IPlayerInput. Defaults to one on this object.")]
        [SerializeField] private MonoBehaviour inputSource;

        private IPlayerInput input;

        public bool InputEnabled { get; private set; } = true;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<FirstPersonMotor>();
            if (look == null) look = GetComponent<FirstPersonLook>();
            if (interactor == null) interactor = GetComponent<PlayerInteractor>();

            input = inputSource as IPlayerInput;
            if (input == null) input = GetComponent<IPlayerInput>();

            if (input == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerInputDriver)}: no {nameof(IPlayerInput)} found. " +
                    "Add an InputSystemPlayerInput (or another input source) to the player.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (!InputEnabled || input == null) return;

            look.AddLook(input.LookDelta);
            motor.SetMoveInput(input.Move);
            motor.SetSprint(input.SprintHeld);

            if (input.JumpPressed) motor.RequestJump();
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
            if (look != null) look.SetCursorLocked(enabledState);
        }
    }
}

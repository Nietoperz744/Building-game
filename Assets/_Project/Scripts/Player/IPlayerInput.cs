using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// The only thing movement and interaction code is allowed to know about input.
    /// <see cref="InputSystemPlayerInput"/> implements it today; a rebinding layer or
    /// a Netcode owner-object can implement it without touching the motor, the
    /// camera or the interactor.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>Strafe/forward intent, each axis in -1..1, y = forward.</summary>
        Vector2 Move { get; }

        /// <summary>Mouse delta in counts for this frame; the look component applies sensitivity.</summary>
        Vector2 LookDelta { get; }

        bool SprintHeld { get; }

        /// <summary>True only on the frame the jump was pressed (buffered by the motor).</summary>
        bool JumpPressed { get; }

        /// <summary>Held jump, so releasing early gives a shorter hop.</summary>
        bool JumpHeld { get; }

        /// <summary>True while the use button is down, so "hold to work" just works.</summary>
        bool InteractHeld { get; }

        /// <summary>1..9 on the frame a hotbar key was pressed, otherwise 0.</summary>
        int ToolSlotPressed { get; }

        /// <summary>Mouse wheel steps this frame, positive forward (tool belt cycling).</summary>
        float ScrollDelta { get; }

        /// <summary>Clears latched edges (pressed flags) after they have been consumed.</summary>
        void Consume();
    }
}

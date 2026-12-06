using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// The only thing movement and interaction code is allowed to know about input.
    /// Today a legacy Input Manager component implements it; later the Input System,
    /// a rebinding layer or a Netcode owner-object can implement it without touching
    /// the motor, the camera or the interactor.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>Strafe/forward intent, each axis in -1..1, y = forward.</summary>
        Vector2 Move { get; }

        /// <summary>Mouse/frame delta in pixels; the look component applies sensitivity.</summary>
        Vector2 LookDelta { get; }

        bool SprintHeld { get; }

        /// <summary>True only on the frame the jump was pressed (buffered by the motor).</summary>
        bool JumpPressed { get; }

        /// <summary>True while the use button is down, so "hold to work" just works.</summary>
        bool InteractHeld { get; }

        /// <summary>Clears latched edges (pressed flags) after they have been consumed.</summary>
        void Consume();
    }
}

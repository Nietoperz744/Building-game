namespace BuildingGame.Tools
{
    /// <summary>
    /// Anything the player can look at and use. The prompt names the tool and the
    /// expected quality, so the player is never guessing (design doc 12.2).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Short HUD line, e.g. "Saw the beam  (Hand Saw)  quality: good".</summary>
        string GetPrompt(ToolDefinition tool);

        bool CanInteract(ToolDefinition tool);

        void Interact(PlayerInteractor player, ToolDefinition tool);
    }
}

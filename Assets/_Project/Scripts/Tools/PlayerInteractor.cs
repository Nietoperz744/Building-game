using UnityEngine;

namespace BuildingGame.Tools
{
    /// <summary>
    /// First-person "look at a thing and use it" component.
    ///
    /// It deliberately does not read input: whatever input layer we end up with
    /// (legacy Input Manager or the Input System package) calls
    /// <see cref="TryInteract"/> and reads <see cref="CurrentPrompt"/>. That keeps
    /// this file compiling in any project configuration and easy to test.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;

        [Tooltip("Reach in metres.")]
        [SerializeField] private float reach = 3.5f;

        [SerializeField] private LayerMask interactionMask = ~0;

        [SerializeField] private ToolDefinition heldTool;

        public ToolDefinition HeldTool
        {
            get => heldTool;
            set => heldTool = value;
        }

        public IInteractable CurrentTarget { get; private set; }

        public string CurrentPrompt => CurrentTarget != null ? CurrentTarget.GetPrompt(heldTool) : string.Empty;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            ScanForTarget();
        }

        public void ScanForTarget()
        {
            CurrentTarget = null;
            if (playerCamera == null) return;

            var origin = playerCamera.transform.position;
            var direction = playerCamera.transform.forward;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, reach, interactionMask,
                    QueryTriggerInteraction.Collide))
            {
                CurrentTarget = hit.collider.GetComponentInParent<IInteractable>();
            }
        }

        public void SetHeldTool(ToolDefinition tool)
        {
            heldTool = tool;
        }

        /// <summary>One interaction tick. Call from the input layer while held.</summary>
        public bool TryInteract()
        {
            if (CurrentTarget == null) return false;
            if (heldTool == null) return false;
            if (!CurrentTarget.CanInteract(heldTool)) return false;

            CurrentTarget.Interact(this, heldTool);
            return true;
        }
    }
}

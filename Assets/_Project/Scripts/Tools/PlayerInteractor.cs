using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Tools
{
    /// <summary>
    /// First-person "look at a thing and use it" component.
    ///
    /// It deliberately does not read input: the input layer calls
    /// <see cref="TryInteract"/> and reads <see cref="CurrentPrompt"/> and
    /// <see cref="HoldProgress01"/>. That keeps this file testable and lets a bot
    /// or a replay drive the same interactions.
    ///
    /// Fixed here, because each one was a visible inconvenience:
    ///   - the ray no longer hits the player's own collider (no more "Equip a
    ///     tool" when looking at nothing);
    ///   - the scan is allocation-free (a reusable hit buffer, not a new array);
    ///   - the target does not flip between two close objects every frame;
    ///   - holding use swings at the tool's cadence instead of once per frame.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;

        [Tooltip("Reach in metres.")]
        [SerializeField] private float reach = 3.5f;

        [SerializeField] private LayerMask interactionMask = ~0;

        [SerializeField] private ToolDefinition heldTool;

        [Tooltip("How much farther a new target must be before focus switches. Stops prompt flicker.")]
        [SerializeField] private float targetStickiness = 0.35f;

        [Tooltip("Prompts are rebuilt at most this often; they are not free strings.")]
        [SerializeField] private float promptRefreshSeconds = 0.1f;

        private readonly RaycastHit[] hits = new RaycastHit[16];

        private Collider cachedCollider;
        private IInteractable cachedInteractable;
        private float currentDistance;
        private float nextActionTime;
        private float lastActionTime = float.NegativeInfinity;

        private string cachedPrompt = string.Empty;
        private float nextPromptRefresh;
        private IInteractable promptTarget;
        private ToolDefinition promptTool;

        public IInteractable CurrentTarget { get; private set; }

        public ToolDefinition HeldTool
        {
            get => heldTool;
            set => SetHeldTool(value);
        }

        /// <summary>Seconds between two hold-to-work actions with the held tool.</summary>
        public float ActionInterval =>
            heldTool != null && heldTool.actionInterval > 0.01f
                ? heldTool.actionInterval
                : GameConstants.WorkSwingSeconds;

        /// <summary>
        /// 0..1 of the current swing, for the HUD hairline. Returns 0 when idle:
        /// a ready tool is not "finished progress", it is simply waiting.
        /// </summary>
        public float HoldProgress01
        {
            get
            {
                float interval = ActionInterval;
                if (interval <= 0.0001f) return 0f;

                float elapsed = Time.time - lastActionTime;
                if (elapsed >= interval) return 0f;

                return Mathf.Clamp01(elapsed / interval);
            }
        }

        public string CurrentPrompt
        {
            get
            {
                RefreshPromptIfNeeded();
                return cachedPrompt;
            }
        }

        private void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        }

        private void OnDisable()
        {
            CurrentTarget = null;
            cachedCollider = null;
            cachedInteractable = null;
            cachedPrompt = string.Empty;
            promptTarget = null;
            promptTool = null;
        }

        private void Update()
        {
            ScanForTarget();
            RefreshPromptIfNeeded();
        }

        public void ScanForTarget()
        {
            if (playerCamera == null)
            {
                SetTarget(null, 0f);
                return;
            }

            Vector3 origin = playerCamera.transform.position;
            Vector3 direction = playerCamera.transform.forward;

            int count = Physics.RaycastNonAlloc(origin, direction, hits, reach,
                interactionMask, QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestDistance = float.MaxValue;
            float currentTargetDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null) continue;

                // Never let the camera's own capsule count as something to use.
                if (hit.collider.transform.IsChildOf(transform.root)) continue;
                if (hit.distance < 0.02f) continue;

                var candidate = ResolveInteractable(hit.collider);
                if (candidate == null) continue;

                if (ReferenceEquals(candidate, CurrentTarget) && hit.distance < currentTargetDistance)
                    currentTargetDistance = hit.distance;

                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    best = candidate;
                }
            }

            // Keep what the player is already looking at unless something is
            // genuinely closer: a few centimetres is noise, not a target change.
            if (best != null && CurrentTarget != null && !ReferenceEquals(best, CurrentTarget) &&
                currentTargetDistance < float.MaxValue &&
                bestDistance + targetStickiness > currentTargetDistance)
            {
                return;
            }

            SetTarget(best, bestDistance);
        }

        private IInteractable ResolveInteractable(Collider collider)
        {
            if (collider == cachedCollider) return cachedInteractable;

            var found = collider.GetComponentInParent<IInteractable>();

            cachedCollider = collider;
            cachedInteractable = found;
            return found;
        }

        private void SetTarget(IInteractable target, float distance)
        {
            currentDistance = distance;

            if (ReferenceEquals(CurrentTarget, target)) return;

            CurrentTarget = target;

            // A new target is usable immediately; the old cadence must not gate it.
            nextActionTime = Mathf.Min(nextActionTime, Time.time + 0.05f);

            InvalidatePrompt();
        }

        private void InvalidatePrompt()
        {
            promptTarget = null;
            promptTool = null;
            nextPromptRefresh = 0f;
        }

        private void RefreshPromptIfNeeded()
        {
            if (Time.time < nextPromptRefresh &&
                ReferenceEquals(promptTarget, CurrentTarget) && promptTool == heldTool)
            {
                return;
            }

            promptTarget = CurrentTarget;
            promptTool = heldTool;
            nextPromptRefresh = Time.time + promptRefreshSeconds;

            cachedPrompt = CurrentTarget != null ? CurrentTarget.GetPrompt(heldTool) : string.Empty;
        }

        public void SetHeldTool(ToolDefinition tool)
        {
            if (heldTool == tool) return;

            heldTool = tool;
            InvalidatePrompt();
        }

        /// <summary>
        /// One interaction tick. Call from the input layer while held; the tool's
        /// <see cref="ToolDefinition.actionInterval"/> decides how often it lands.
        /// </summary>
        public bool TryInteract()
        {
            if (Time.time < nextActionTime) return false;
            if (CurrentTarget == null || heldTool == null) return false;
            if (!CurrentTarget.CanInteract(heldTool)) return false;

            CurrentTarget.Interact(this, heldTool);
            lastActionTime = Time.time;
            nextActionTime = Time.time + ActionInterval;
            InvalidatePrompt();
            return true;
        }
    }
}

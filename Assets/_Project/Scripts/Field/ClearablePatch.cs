using System;
using UnityEngine;
using BuildingGame.Core;
using BuildingGame.Tools;

namespace BuildingGame.Field
{
    /// <summary>
    /// An overgrown patch that blocks a section of the plot. Work it with the
    /// right tool, and it drops a pile of materials the player then collects
    /// (design doc section 6).
    ///
    /// Placeholder behaviour: no prop destruction, no visuals - when the work is
    /// done the patch enables <see cref="pileVisual"/> and disables itself.
    /// </summary>
    public class ClearablePatch : MonoBehaviour, IInteractable
    {
        [Serializable]
        public struct MaterialDrop
        {
            public string materialId;
            public int amount;
        }

        [SerializeField] private string patchId = "patch-01";

        [Range(1, 10)]
        [Tooltip("1-3 axe, 4-6 saw, 7-8 chainsaw, 9-10 machine.")]
        [SerializeField] private int overgrowthLevel = 1;

        [Tooltip("Total work units needed to clear the patch.")]
        [SerializeField] private float requiredWork = 40f;

        [SerializeField] private MaterialDrop[] drops = new MaterialDrop[0];

        [Tooltip("Shown once the patch is cleared.")]
        [SerializeField] private GameObject pileVisual;

        private float workDone;

        public string PatchId => patchId;
        public int OvergrowthLevel => overgrowthLevel;
        public bool IsCleared => workDone >= requiredWork;
        public float Progress01 => requiredWork <= 0f ? 1f : Mathf.Clamp01(workDone / requiredWork);

        public string GetPrompt(ToolDefinition tool)
        {
            if (IsCleared) return "Cleared";

            if (tool == null) return "Equip a tool";

            if (!CanClearWith(tool.kind))
                return $"{tool.displayName} cannot clear overgrowth {overgrowthLevel}";

            return $"Clear overgrowth {overgrowthLevel}  ({tool.displayName})  {Progress01:P0}";
        }

        public bool CanInteract(ToolDefinition tool)
        {
            return !IsCleared && tool != null && CanClearWith(tool.kind);
        }

        public void Interact(PlayerInteractor player, ToolDefinition tool)
        {
            if (!CanInteract(tool)) return;

            AddWork(tool.workRate * GameConstants.WorkSwingSeconds, player);
        }

        /// <summary>
        /// Add work directly; the future hold-to-work input loop will call this
        /// every frame instead of going through <see cref="Interact"/>.
        /// </summary>
        public void AddWork(float workAmount, PlayerInteractor player)
        {
            if (IsCleared || workAmount <= 0f) return;

            workDone += workAmount;

            if (!IsCleared) return;

            workDone = requiredWork;
            GrantDrops(player);

            if (pileVisual != null) pileVisual.SetActive(true);

            // Only the patch itself disappears. Disabling every child renderer
            // also switched off the pile that was just revealed.
            var ownRenderer = GetComponent<Renderer>();
            if (ownRenderer != null) ownRenderer.enabled = false;

            var ownCollider = GetComponent<Collider>();
            if (ownCollider != null) ownCollider.enabled = false;

            enabled = false;
        }

        private void GrantDrops(PlayerInteractor player)
        {
            var inventory = player != null ? player.GetComponentInParent<MaterialInventory>() : null;
            if (inventory == null) return;

            if (drops == null) return;

            for (int i = 0; i < drops.Length; i++)
            {
                inventory.Add(drops[i].materialId, drops[i].amount);
            }
        }

        /// <summary>Matches the tool tier described by the overgrowth level.</summary>
        private bool CanClearWith(ToolKind kind)
        {
            if (overgrowthLevel <= 3) return kind == ToolKind.Axe;
            if (overgrowthLevel <= 6) return kind == ToolKind.HandSaw || kind == ToolKind.CircularSaw;
            if (overgrowthLevel <= 8) return kind == ToolKind.Chainsaw;

            return kind == ToolKind.Excavator
                   || kind == ToolKind.Harvester
                   || kind == ToolKind.WoodChipper;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            overgrowthLevel = Mathf.Clamp(overgrowthLevel, 1, 10);
            requiredWork = Mathf.Max(0.01f, requiredWork);
        }
#endif
    }
}

using System;
using System.Collections.Generic;
using BuildingGame.Core;
using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// The mains intake and its breaker panel. It does exactly one hard job:
    /// decide which circuits get a slice of the supply, in slot order, and say
    /// out loud which ones did not.
    ///
    /// The arithmetic is visible, never a mystery (design doc 8.1): this panel
    /// reports demand, connected load and spare capacity, and the HUD reads the
    /// same numbers.
    /// </summary>
    [DisallowMultipleComponent]
    public class BreakerPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private string panelId = "panel-main";
        [SerializeField] private float supplyKw = GameConstants.SupplyKwTierOne;
        [SerializeField] private int slots = 6;
        [SerializeField] private List<ElectricalCircuit> circuits = new List<ElectricalCircuit>();

        /// <summary>Raised after every re-allocation (HUD, room status).</summary>
        public event Action AllocationChanged;

        public string PanelId => panelId;
        public float SupplyKw => supplyKw;
        public int Slots => slots;
        public IReadOnlyList<ElectricalCircuit> Circuits => circuits;

        public int UsedSlots => circuits != null ? circuits.Count : 0;
        public bool IsFull => circuits.Count >= slots;

        /// <summary>Everything wired and plugged in, whether it fits or not.</summary>
        public float TotalDemandKw
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < circuits.Count; i++)
                {
                    if (circuits[i] != null) total += circuits[i].DrawKw;
                }

                return total;
            }
        }

        /// <summary>Demand that actually has power. This is the number that matters.</summary>
        public float ConnectedKw
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < circuits.Count; i++)
                {
                    if (circuits[i] != null && circuits[i].Energised) total += circuits[i].DrawKw;
                }

                return total;
            }
        }

        public float SpareKw => Mathf.Max(0f, supplyKw - ConnectedKw);

        /// <summary>Rooms that are wired but have no circuit left for them.</summary>
        public int UnpoweredCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < circuits.Count; i++)
                {
                    if (circuits[i] != null && !circuits[i].Energised) count++;
                }

                return count;
            }
        }

        private void Awake()
        {
            if (circuits == null) circuits = new List<ElectricalCircuit>();
            else circuits.RemoveAll(circuit => circuit == null);
        }

        private void Start()
        {
            Allocate();
        }

        public void Attach(ElectricalCircuit circuit)
        {
            if (circuit == null || circuits.Contains(circuit)) return;

            circuits.Add(circuit);
            Allocate();
        }

        public void Detach(ElectricalCircuit circuit)
        {
            if (circuit == null) return;
            if (!circuits.Remove(circuit)) return;

            Allocate();
        }

        /// <summary>Used by tier upgrades and by the greybox builder.</summary>
        public void SetSupply(float kilowatts, int slotCount)
        {
            supplyKw = Mathf.Max(0f, kilowatts);
            slots = Mathf.Max(1, slotCount);
            Allocate();
        }

        /// <summary>
        /// Gives power in slot order until the supply runs out. A circuit that is
        /// not fully wired is never energised, however much supply is spare:
        /// the slot is there, the cable is not.
        /// </summary>
        public void Allocate()
        {
            float used = 0f;
            int assignedSlots = 0;

            for (int i = 0; i < circuits.Count; i++)
            {
                var circuit = circuits[i];
                if (circuit == null) continue;

                bool hasSlot = assignedSlots < Mathf.Max(0, slots);
                assignedSlots++;

                bool fits = used + circuit.DrawKw <= supplyKw + 0.0001f;
                bool ready = circuit.WiringComplete && circuit.HasBreaker;

                circuit.SetEnergised(hasSlot && ready && fits);

                if (circuit.Energised) used += circuit.DrawKw;
            }

            AllocationChanged?.Invoke();
        }

        /// <summary>
        /// Runs a test across the whole panel: every complete circuit is marked
        /// tested, and the totals go to the console for now (the panel card UI
        /// arrives with the next UI pass).
        /// </summary>
        public void Test()
        {
            Allocate();

            for (int i = 0; i < circuits.Count; i++)
            {
                if (circuits[i] == null) continue;
                if (circuits[i].WiringComplete) circuits[i].MarkTested();
            }

            Debug.Log($"{panelId}: {Wiring.Kw(ConnectedKw)} of {Wiring.Kw(supplyKw)} used, " +
                      $"{UsedSlots}/{slots} slots, {UnpoweredCount} circuit(s) without supply.");
        }

        /// <summary>First attached run that matches, for prompts and interactions.</summary>
        private CableRun FirstRun(Func<CableRun, bool> match)
        {
            for (int i = 0; i < circuits.Count; i++)
            {
                var circuit = circuits[i];
                if (circuit == null || circuit.Run == null) continue;
                if (match(circuit.Run)) return circuit.Run;
            }

            return null;
        }

        // ------------------------------------------------------------------
        // Interaction: the panel is where a run is pulled and terminated
        // ------------------------------------------------------------------

        public bool CanInteract(ToolDefinition tool)
        {
            if (tool == null) return false;

            if (Multimeter.IsHeld(tool)) return true;
            if (tool.kind == ToolKind.CableReel) return FirstRun(r => !r.IsPulled) != null;
            if (tool.kind == ToolKind.Screwdriver) return FirstRun(r => r.IsPulled && !r.IsTerminated) != null;

            return false;
        }

        public string GetPrompt(ToolDefinition tool)
        {
            if (tool != null && Multimeter.IsHeld(tool))
            {
                return $"Test the panel - {Wiring.Kw(TotalDemandKw)} demand, " +
                       $"{Wiring.Kw(supplyKw)} supply";
            }

            var run = FirstRun(r => !r.IsPulled);
            if (run != null && tool != null && tool.kind == ToolKind.CableReel)
            {
                return $"Pull the cable run - {run.CableNeededMetres:0.0} m of cable";
            }

            run = FirstRun(r => r.IsPulled && !r.IsTerminated);
            if (run != null && tool != null && tool.kind == ToolKind.Screwdriver)
            {
                return $"Terminate the run at the panel - {run.TerminationScrewsRemaining} screws";
            }

            return $"{panelId} - {Wiring.Kw(ConnectedKw)} of {Wiring.Kw(supplyKw)} in use, " +
                   $"{UsedSlots} of {slots} slots" +
                   (UnpoweredCount > 0 ? $", {UnpoweredCount} without supply" : string.Empty);
        }

        public void Interact(PlayerInteractor player, ToolDefinition tool)
        {
            if (tool == null) return;

            if (Multimeter.IsHeld(tool))
            {
                Test();
                return;
            }

            if (tool.kind == ToolKind.CableReel)
            {
                var toPull = FirstRun(r => !r.IsPulled);
                if (toPull != null) toPull.Pull(player, tool);
                Allocate();
                return;
            }

            if (tool.kind == ToolKind.Screwdriver)
            {
                var toTerminate = FirstRun(r => r.IsPulled && !r.IsTerminated);
                if (toTerminate != null) toTerminate.ScrewTermination(tool);
                Allocate();
            }
        }
    }
}

using System;
using BuildingGame.Building;
using BuildingGame.Core;
using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// One physical wiring point: a socket, a switch, a light, a breaker slot or
    /// a junction. A point is finished in two stages, exactly like the real
    /// thing: land the cores, then screw the plate on.
    ///
    /// Landed cores can be wrong. A rushed landing (quality below
    /// <see cref="GameConstants.WireFaultQualityThreshold"/>) puts the live on
    /// the neutral, and the circuit reports it as a fault until the multimeter
    /// finds it. Nothing here uses randomness: the same work always produces the
    /// same result, so a bug is reproducible.
    /// </summary>
    [DisallowMultipleComponent]
    public class WiringFixture : MonoBehaviour, IInteractable
    {
        [SerializeField] private string pointId = "socket-01";
        [SerializeField] private FixtureKind kind = FixtureKind.Socket;
        [SerializeField] private ElectricalCircuit circuit;
        [SerializeField] private int screwsRequired = GameConstants.ScrewsPerSocket;
        [SerializeField] private WireTerminal landedOn = WireTerminal.Unassigned;

        private int screwsDone;
        private float qualitySum;
        private int qualitySamples;

        public event Action Changed;

        public string PointId => pointId;
        public FixtureKind Kind => kind;
        public ElectricalCircuit Circuit => circuit;

        public int ScrewsRequired => screwsRequired;
        public int ScrewsDone => screwsDone;
        public int ScrewsRemaining => Mathf.Max(0, screwsRequired - screwsDone);

        public WireTerminal LandedOn => landedOn;
        public bool HasLandedCore => landedOn != WireTerminal.Unassigned;
        public bool IsInstalled => HasLandedCore && screwsDone >= screwsRequired;

        public float Quality01 => qualitySamples == 0 ? 1f : qualitySum / qualitySamples;

        /// <summary>True when the cores are on the wrong conductor.</summary>
        public bool IsMiswired =>
            HasLandedCore && landedOn != Wiring.ExpectedTerminal(kind);

        /// <summary>Used by the greybox builder and by prefabs.</summary>
        public void Configure(string id, FixtureKind fixtureKind)
        {
            pointId = id;
            kind = fixtureKind;
            screwsRequired = Wiring.ScrewsFor(fixtureKind);
        }

        public void Bind(ElectricalCircuit owningCircuit)
        {
            circuit = owningCircuit;
        }

        /// <summary>Force a terminal, for level design and for tests.</summary>
        public void LandCore(WireTerminal terminal)
        {
            landedOn = terminal;
            NotifyChanged();
        }

        // ------------------------------------------------------------------
        // Interaction
        // ------------------------------------------------------------------

        public bool CanInteract(ToolDefinition tool)
        {
            return !IsInstalled && tool != null && tool.kind == ToolKind.Screwdriver;
        }

        public string GetPrompt(ToolDefinition tool)
        {
            if (IsInstalled)
            {
                return IsMiswired
                    ? $"{Capitalised(kind)} on {Wiring.TerminalName(landedOn)} - check it with the multimeter"
                    : $"{Capitalised(kind)} - live";
            }

            if (tool == null || tool.kind != ToolKind.Screwdriver)
            {
                return $"Wiring point - bring a screwdriver";
            }

            if (!HasLandedCore)
            {
                return $"Land the cores in the {Wiring.FixtureName(kind)} - L, N, PE";
            }

            return $"Screw the {Wiring.FixtureName(kind)} on " +
                   $"({screwsDone}/{screwsRequired} screws) - quality: {QualityWord(Quality01)}";
        }

        public void Interact(PlayerInteractor player, ToolDefinition tool)
        {
            if (!CanInteract(tool)) return;

            if (!HasLandedCore)
            {
                LandCores(tool);
                return;
            }

            Screw(tool);
        }

        /// <summary>
        /// Lands all three cores in one action. Slow or sloppy work lands the
        /// live on the neutral, which only a multimeter test reveals.
        /// </summary>
        public void LandCores(ToolDefinition tool)
        {
            if (HasLandedCore) return;

            float quality = SampleQuality(tool);
            landedOn = quality < GameConstants.WireFaultQualityThreshold
                ? WireTerminal.Neutral
                : Wiring.ExpectedTerminal(kind);

            NotifyChanged();
        }

        /// <summary>One screw action: one screw, or two with a powered driver.</summary>
        public void Screw(ToolDefinition tool)
        {
            if (!HasLandedCore || IsInstalled) return;

            screwsDone = Mathf.Min(
                screwsRequired,
                screwsDone + Wiring.ScrewsPerAction(tool));

            SampleQuality(tool);
            NotifyChanged();
        }

        private float SampleQuality(ToolDefinition tool)
        {
            if (tool == null) return 1f;

            float quality = tool.GetQuality(BuildLayer.Electrics);

            // A powered driver is fast but it is easy to over-torque a terminal.
            if (tool.powerTool) quality *= 0.9f;

            quality = Mathf.Clamp01(quality);
            qualitySum += quality;
            qualitySamples++;

            return quality;
        }

        private void NotifyChanged()
        {
            Changed?.Invoke();

            if (circuit != null) circuit.NotifyChanged();
        }

        private static string QualityWord(float quality01)
        {
            if (quality01 >= 0.9f) return "clean";
            if (quality01 >= 0.7f) return "fair";
            return "rough";
        }

        private static string Capitalised(FixtureKind kind)
        {
            string name = Wiring.FixtureName(kind);
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }
}

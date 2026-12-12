using System;
using System.Collections.Generic;
using System.Text;
using BuildingGame.Building;
using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// The electrical side of one build section: a breaker slot, a cable run,
    /// its fixtures, and the faults a multimeter can find.
    ///
    /// This is the class the rest of the game talks to. It owns the answers to
    /// "is this room wired", "how many kW does it want", and "what is wrong with
    /// it", and it deliberately owns no input or UI.
    /// </summary>
    [DisallowMultipleComponent]
    public class ElectricalCircuit : MonoBehaviour
    {
        [SerializeField] private string circuitId = "circuit-01";
        [SerializeField] private CircuitKind kind = CircuitKind.Room;

        [Tooltip("The section whose Electrics layer this circuit drives.")]
        [SerializeField] private BuildSection section;

        [SerializeField] private BreakerPanel panel;
        [SerializeField] private CableRun run;
        [SerializeField] private WiringFixture[] fixtures = new WiringFixture[0];

        private readonly List<WireFault> faults = new List<WireFault>();
        private readonly StringBuilder readout = new StringBuilder(256);

        public event Action Changed;

        public string CircuitId => circuitId;
        public CircuitKind Kind => kind;
        public BuildSection Section => section;
        public BreakerPanel Panel => panel;
        public CableRun Run => run;
        public WiringFixture[] Fixtures => fixtures;

        /// <summary>kW this circuit wants from the mains.</summary>
        public float DrawKw => Wiring.DrawKw(kind);

        /// <summary>True when the panel actually gives this circuit power.</summary>
        public bool Energised { get; private set; }

        /// <summary>True once a multimeter test has run on a complete circuit.</summary>
        public bool Tested { get; private set; }

        public IReadOnlyList<WireFault> Faults => faults;

        /// <summary>
        /// The breaker slot in the panel is its own fixture, so it is counted
        /// like any other point. A circuit with no slot fixture is treated as
        /// already having one (useful for greybox rooms).
        /// </summary>
        public bool HasBreaker
        {
            get
            {
                if (fixtures == null) return true;

                for (int i = 0; i < fixtures.Length; i++)
                {
                    var fixture = fixtures[i];
                    if (fixture == null || fixture.Kind != FixtureKind.PanelSlot) continue;
                    return fixture.IsInstalled;
                }

                return true;
            }
        }

        public bool WiresComplete => run != null && run.IsComplete;

        public bool FixturesInstalled
        {
            get
            {
                if (fixtures == null) return true;

                for (int i = 0; i < fixtures.Length; i++)
                {
                    if (fixtures[i] != null && !fixtures[i].IsInstalled) return false;
                }

                return true;
            }
        }

        /// <summary>The whole layer: cable, slot, every socket, every screw.</summary>
        public bool WiringComplete => WiresComplete && FixturesInstalled && HasBreaker;

        /// <summary>
        /// Work units for the progress bar: screws, plus one step to land each
        /// fixture's cores, plus the pull, plus the multimeter test.
        /// </summary>
        public int TotalSteps
        {
            get
            {
                int steps = 2;

                if (run != null) steps += run.TerminationScrewsRequired;

                if (fixtures != null)
                {
                    for (int i = 0; i < fixtures.Length; i++)
                    {
                        if (fixtures[i] == null) continue;
                        steps += fixtures[i].ScrewsRequired + 1;
                    }
                }

                return steps;
            }
        }

        public int CompletedSteps
        {
            get
            {
                int steps = 0;

                if (run != null)
                {
                    if (run.IsPulled) steps++;
                    steps += Mathf.Min(run.TerminationScrewsDone, run.TerminationScrewsRequired);
                }

                if (Tested) steps++;

                if (fixtures != null)
                {
                    for (int i = 0; i < fixtures.Length; i++)
                    {
                        var fixture = fixtures[i];
                        if (fixture == null) continue;

                        if (fixture.HasLandedCore) steps++;
                        steps += Mathf.Min(fixture.ScrewsDone, fixture.ScrewsRequired);
                    }
                }

                return steps;
            }
        }

        public float WiringProgress01
        {
            get
            {
                int total = TotalSteps;
                return total <= 0 ? 0f : Mathf.Clamp01(CompletedSteps / (float)total);
            }
        }

        /// <summary>Mean quality of the wiring work, 0..1. Used for the layer.</summary>
        public float AverageQuality01
        {
            get
            {
                float total = 0f;
                int count = 0;

                if (run != null)
                {
                    total += run.Quality01;
                    count++;
                }

                if (fixtures != null)
                {
                    for (int i = 0; i < fixtures.Length; i++)
                    {
                        if (fixtures[i] == null) continue;
                        total += fixtures[i].Quality01;
                        count++;
                    }
                }

                return count == 0 ? 1f : total / count;
            }
        }

        // ------------------------------------------------------------------

        private void Awake()
        {
            BindFixtures();
            BindRun();

            if (panel != null) panel.Attach(this);
        }

        private void OnDestroy()
        {
            if (run != null) run.Changed -= OnRunChanged;
            if (panel != null) panel.Detach(this);
        }

        /// <summary>Used by the greybox builder and by prefabs.</summary>
        public void Configure(string id, CircuitKind circuitKind, BuildSection owningSection,
            BreakerPanel breakerPanel, CableRun cableRun, WiringFixture[] wiringFixtures)
        {
            // AddComponent invokes Awake before scene builders can call Configure.
            // Rebind explicitly so runtime-created circuits join their panel too.
            if (panel != null && panel != breakerPanel) panel.Detach(this);
            if (run != null) run.Changed -= OnRunChanged;

            circuitId = id;
            kind = circuitKind;
            section = owningSection;
            panel = breakerPanel;
            run = cableRun;
            fixtures = wiringFixtures ?? new WiringFixture[0];

            BindFixtures();
            BindRun();
            if (panel != null) panel.Attach(this);
        }

        private void BindRun()
        {
            if (run != null) run.Changed += OnRunChanged;
        }

        private void OnRunChanged()
        {
            NotifyChanged();
        }

        private void BindFixtures()
        {
            if (fixtures == null) return;

            for (int i = 0; i < fixtures.Length; i++)
            {
                if (fixtures[i] != null) fixtures[i].Bind(this);
            }
        }

        /// <summary>Called by fixtures and runs after every screw.</summary>
        public void NotifyChanged()
        {
            if (panel != null) panel.Allocate();

            // Taking a finished circuit apart makes the old test result a lie.
            if (!WiringComplete) Tested = false;

            Changed?.Invoke();
        }

        /// <summary>The panel deciding whether this circuit gets a slice of supply.</summary>
        public void SetEnergised(bool energised)
        {
            if (Energised == energised) return;

            Energised = energised;
            Changed?.Invoke();
        }

        /// <summary>A multimeter test on a complete circuit clears the "untested" state.</summary>
        public void MarkTested()
        {
            if (!WiringComplete) return;
            if (Tested) return;

            Tested = true;
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------
        // Diagnosis (design doc 12.4, step 5)
        // ------------------------------------------------------------------

        /// <summary>
        /// Collects every real fault. This allocates a little, so it is called
        /// when a test runs or a panel is read, never per frame.
        /// </summary>
        public IReadOnlyList<WireFault> Inspect()
        {
            faults.Clear();

            if (run == null)
            {
                faults.Add(WireFault.Of(WireFaultKind.BrokenRun, circuitId,
                    "no cable run from the panel to this room",
                    "pull a run with the cable reel"));
            }
            else
            {
                if (!run.IsPulled)
                {
                    faults.Add(WireFault.Of(WireFaultKind.BrokenRun, circuitId,
                        "the run is routed but no cable has been pulled",
                        "pull the run with the cable reel"));
                }
                else if (!run.IsTerminated)
                {
                    faults.Add(WireFault.Of(WireFaultKind.LooseScrew, circuitId,
                        $"{run.TerminationScrewsRemaining} termination screws missing at the panel",
                        "screw the tails into the breaker slot"));
                }
            }

            if (fixtures != null)
            {
                for (int i = 0; i < fixtures.Length; i++)
                {
                    var fixture = fixtures[i];
                    if (fixture == null) continue;

                    if (!fixture.HasLandedCore)
                    {
                        faults.Add(WireFault.Of(WireFaultKind.LooseScrew, fixture.PointId,
                            "the cores are still bare", "land L, N and PE"));
                        continue;
                    }

                    if (fixture.IsMiswired)
                    {
                        bool reversedSwitch = fixture.Kind == FixtureKind.Switch;
                        faults.Add(WireFault.Of(
                            reversedSwitch ? WireFaultKind.ReversedSwitch : WireFaultKind.WrongTerminal,
                            fixture.PointId,
                            $"{Wiring.FixtureName(fixture.Kind)} landed on " +
                            $"{Wiring.TerminalName(fixture.LandedOn)} instead of " +
                            $"{Wiring.TerminalName(Wiring.ExpectedTerminal(fixture.Kind))}",
                            "re-land the live core"));
                    }

                    if (fixture.ScrewsRemaining > 0)
                    {
                        faults.Add(WireFault.Of(WireFaultKind.LooseScrew, fixture.PointId,
                            $"{fixture.ScrewsRemaining} screws missing",
                            "screw the plate on"));
                    }
                }
            }

            if (!HasBreaker)
            {
                faults.Add(WireFault.Of(WireFaultKind.LooseScrew, circuitId,
                    "the breaker slot is not seated in the panel",
                    "screw the slot into the panel"));
            }

            if (panel != null && WiringComplete && !Energised)
            {
                faults.Add(WireFault.Of(WireFaultKind.Overloaded, circuitId,
                    $"{Wiring.Kw(DrawKw)} of demand with no supply left",
                    "shed a circuit or upgrade the mains"));
            }

            return faults;
        }

        /// <summary>
        /// The multimeter readout, written the way a real tester complains:
        /// one line per problem, then a verdict. Never a number when the circuit
        /// is broken.
        /// </summary>
        public string Diagnose()
        {
            Inspect();

            readout.Length = 0;

            if (faults.Count == 0)
            {
                if (WiringComplete)
                {
                    readout.Append("CONTINUITY OK\n");
                    readout.Append($"{circuitId}: {Wiring.Kw(DrawKw)} connected");
                    if (!Energised) readout.Append(" - no supply (brownout)");
                    return readout.ToString();
                }

                readout.Append("NO READING\n");
                readout.Append($"{circuitId}: circuit is open, finish the wiring first");
                return readout.ToString();
            }

            readout.Append("NO CONTINUITY\n");
            for (int i = 0; i < faults.Count; i++)
            {
                readout.Append("- ").Append(faults[i].Detail).Append('\n');
            }

            return readout.ToString();
        }

        private void OnValidate()
        {
            if (fixtures != null) BindFixtures();
        }
    }
}

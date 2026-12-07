using System;
using BuildingGame.Core;
using BuildingGame.Tools;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// Which conductor a core is landed on. <see cref="Unassigned"/> means the
    /// core is still bare, which is a fault the multimeter reports.
    /// </summary>
    public enum WireTerminal
    {
        Unassigned = 0,
        Live = 1,
        Neutral = 2,
        Earth = 3,
    }

    /// <summary>What a wiring point is. The panel slot is itself a fixture.</summary>
    public enum FixtureKind
    {
        Socket = 0,
        Switch = 1,
        Lamp = 2,
        PanelSlot = 3,
        Junction = 4,
    }

    /// <summary>What a circuit feeds. The kW draw comes from GameConstants.</summary>
    public enum CircuitKind
    {
        Room = 0,
        Bathroom = 1,
        Kitchen = 2,
        Restaurant = 3,
        Elevator = 4,
        Laundry = 5,
        PoolPump = 6,
    }

    /// <summary>
    /// The ways a room can be wired wrong. Faults are data, not exceptions:
    /// the circuit collects them and the multimeter reads them out.
    /// </summary>
    public enum WireFaultKind
    {
        None = 0,
        LooseScrew,
        WrongTerminal,
        ReversedSwitch,
        BrokenRun,
        Overloaded,
    }

    [Serializable]
    public struct WireFault
    {
        public WireFaultKind Kind;

        /// <summary>The fixture or run id, so the player knows where to go.</summary>
        public string PointId;

        public string Detail;

        /// <summary>What the player has to do about it, in one line.</summary>
        public string Remedy;

        public bool IsFault => Kind != WireFaultKind.None;

        public static WireFault None => new WireFault { Kind = WireFaultKind.None };

        public static WireFault Of(WireFaultKind kind, string pointId, string detail, string remedy)
        {
            return new WireFault
            {
                Kind = kind,
                PointId = pointId,
                Detail = detail,
                Remedy = remedy,
            };
        }

        public override string ToString()
        {
            return $"{PointId}: {Detail} ({Remedy})";
        }
    }

    /// <summary>
    /// Shared wiring maths and labels. Kept static and free of scene state so
    /// the rules can be unit-tested without a play mode session.
    /// </summary>
    public static class Wiring
    {
        /// <summary>Connected load for a circuit kind, in kW (design doc 8.1).</summary>
        public static float DrawKw(CircuitKind kind)
        {
            switch (kind)
            {
                case CircuitKind.Room: return GameConstants.PowerRoomDrawKw;
                case CircuitKind.Bathroom: return GameConstants.PowerBathroomDrawKw;
                case CircuitKind.Kitchen: return GameConstants.PowerKitchenDrawKw;
                case CircuitKind.Restaurant: return GameConstants.PowerRestaurantDrawKw;
                case CircuitKind.Elevator: return GameConstants.PowerElevatorDrawKw;
                case CircuitKind.Laundry: return GameConstants.PowerLaundryDrawKw;
                case CircuitKind.PoolPump: return GameConstants.PowerPoolPumpDrawKw;
                default: return GameConstants.PowerRoomDrawKw;
            }
        }

        /// <summary>Screws a fixture needs before its plate goes on.</summary>
        public static int ScrewsFor(FixtureKind kind)
        {
            switch (kind)
            {
                case FixtureKind.Switch: return GameConstants.ScrewsPerSwitch;
                case FixtureKind.Lamp: return GameConstants.ScrewsPerLamp;
                case FixtureKind.PanelSlot: return GameConstants.ScrewsPerPanelSlot;
                case FixtureKind.Junction: return GameConstants.ScrewsPerJunction;
                default: return GameConstants.ScrewsPerSocket;
            }
        }

        /// <summary>Which core this fixture should end up on.</summary>
        public static WireTerminal ExpectedTerminal(FixtureKind kind)
        {
            switch (kind)
            {
                // The panel slot takes the incoming live feed.
                case FixtureKind.PanelSlot: return WireTerminal.Live;
                // Sockets, lamps, junctions and switches all switch the live.
                default: return WireTerminal.Live;
            }
        }

        public static string FixtureName(FixtureKind kind)
        {
            switch (kind)
            {
                case FixtureKind.Socket: return "socket";
                case FixtureKind.Switch: return "switch";
                case FixtureKind.Lamp: return "light";
                case FixtureKind.PanelSlot: return "breaker slot";
                case FixtureKind.Junction: return "junction box";
                default: return "fixture";
            }
        }

        public static string TerminalName(WireTerminal terminal)
        {
            switch (terminal)
            {
                case WireTerminal.Live: return "L";
                case WireTerminal.Neutral: return "N";
                case WireTerminal.Earth: return "PE";
                default: return "-";
            }
        }

        /// <summary>A screw action takes one screw, or two with a powered driver.</summary>
        public static int ScrewsPerAction(ToolDefinition tool)
        {
            return tool != null && tool.powerTool ? 2 : 1;
        }

        /// <summary>"1.2 kW" / "12 kW" - one decimal only when it matters.</summary>
        public static string Kw(float kilowatts)
        {
            return kilowatts >= 10f
                ? $"{kilowatts:0.#} kW"
                : $"{kilowatts:0.0#} kW";
        }
    }
}

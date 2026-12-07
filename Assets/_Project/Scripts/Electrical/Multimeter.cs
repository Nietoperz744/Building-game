using BuildingGame.Tools;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// The multimeter is the only tool that turns a bad wiring job into a
    /// sentence the player can act on. It reads a circuit and reports the first
    /// real problem, never a made-up number.
    /// </summary>
    public static class Multimeter
    {
        public static bool IsHeld(ToolDefinition tool)
        {
            return tool != null && tool.kind == ToolKind.Multimeter;
        }

        /// <summary>Multi-line tester readout for a circuit, or a clear "no circuit".</summary>
        public static string Read(ElectricalCircuit circuit)
        {
            return circuit == null
                ? "NO READING\nno circuit attached to this point"
                : circuit.Diagnose();
        }
    }
}

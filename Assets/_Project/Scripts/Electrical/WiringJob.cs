using BuildingGame.Building;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// Bridges a wiring circuit to the building system: as the last screw goes
    /// in, the section's Electrics layer fills in, and the layer's quality is the
    /// quality of the actual work.
    ///
    /// This is the only place where electricity and construction meet, which is
    /// what keeps both systems independent.
    /// </summary>
    [DisallowMultipleComponent]
    public class WiringJob : MonoBehaviour
    {
        [SerializeField] private BuildSection section;
        [SerializeField] private ElectricalCircuit circuit;

        private float reported;

        public float Progress01 => circuit != null ? circuit.WiringProgress01 : 0f;

        /// <summary>Used by the greybox builder and by prefabs.</summary>
        public void Bind(BuildSection owningSection, ElectricalCircuit wiringCircuit)
        {
            section = owningSection;
            circuit = wiringCircuit;

            if (section != null) section.EnsureLayerArray();
        }

        private void LateUpdate()
        {
            if (section == null || circuit == null) return;

            float target = circuit.WiringProgress01;

            // A reopened layer starts again from wherever it was cut back to.
            if (target < reported)
            {
                reported = target;
                return;
            }

            float delta = target - reported;
            if (delta <= 0.0001f) return;

            float applied = section.AddWork(BuildLayer.Electrics, delta, circuit.AverageQuality01);
            reported += applied;
        }
    }
}

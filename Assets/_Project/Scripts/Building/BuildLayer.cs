using System;

namespace BuildingGame.Building
{
    /// <summary>
    /// The nine construction layers, in build order. Every section of every
    /// building carries all of them (design doc section 7.1).
    /// </summary>
    public enum BuildLayer
    {
        Foundation = 0,
        Structure = 1,
        Roof = 2,
        Walls = 3,
        Electrics = 4,
        Plumbing = 5,
        Insulation = 6,
        Finishing = 7,
        Inspection = 8,
    }

    /// <summary>
    /// Static metadata about the layers: names, order and what must be finished
    /// before a layer may start.
    /// </summary>
    public static class BuildLayers
    {
        public const int Count = 9;

        public static readonly BuildLayer[] All =
        {
            BuildLayer.Foundation,
            BuildLayer.Structure,
            BuildLayer.Roof,
            BuildLayer.Walls,
            BuildLayer.Electrics,
            BuildLayer.Plumbing,
            BuildLayer.Insulation,
            BuildLayer.Finishing,
            BuildLayer.Inspection,
        };

        // Shared arrays: these are returned from Prerequisites, which the UI and
        // work loop call often, so they must not allocate. Never mutate them.
        private static readonly BuildLayer[] None = new BuildLayer[0];
        private static readonly BuildLayer[] AfterFoundation = { BuildLayer.Foundation };
        private static readonly BuildLayer[] AfterStructure = { BuildLayer.Structure };
        private static readonly BuildLayer[] AfterRoof = { BuildLayer.Roof };

        /// <summary>
        /// Electrics, plumbing and insulation are deliberately parallel so that
        /// several players can work the same section at once (design doc P4).
        /// </summary>
        private static readonly BuildLayer[] AfterWalls =
        {
            BuildLayer.Walls,
        };

        private static readonly BuildLayer[] AfterServices =
        {
            BuildLayer.Electrics,
            BuildLayer.Plumbing,
            BuildLayer.Insulation,
        };

        private static readonly BuildLayer[] AllBeforeInspection =
        {
            BuildLayer.Foundation,
            BuildLayer.Structure,
            BuildLayer.Roof,
            BuildLayer.Walls,
            BuildLayer.Electrics,
            BuildLayer.Plumbing,
            BuildLayer.Insulation,
            BuildLayer.Finishing,
        };

        public static string DisplayName(BuildLayer layer)
        {
            switch (layer)
            {
                case BuildLayer.Foundation: return "Foundation";
                case BuildLayer.Structure: return "Structure";
                case BuildLayer.Roof: return "Roof";
                case BuildLayer.Walls: return "Walls";
                case BuildLayer.Electrics: return "Electrics";
                case BuildLayer.Plumbing: return "Plumbing";
                case BuildLayer.Insulation: return "Insulation";
                case BuildLayer.Finishing: return "Finishing";
                case BuildLayer.Inspection: return "Final inspection";
                default: throw new ArgumentOutOfRangeException(nameof(layer), layer, null);
            }
        }

        /// <summary>Layers that must be complete before <paramref name="layer"/> may start.</summary>
        public static BuildLayer[] Prerequisites(BuildLayer layer)
        {
            switch (layer)
            {
                case BuildLayer.Foundation:
                    return None;
                case BuildLayer.Structure:
                    return AfterFoundation;
                case BuildLayer.Roof:
                    return AfterStructure;
                case BuildLayer.Walls:
                    return AfterRoof;
                case BuildLayer.Electrics:
                case BuildLayer.Plumbing:
                case BuildLayer.Insulation:
                    return AfterWalls;
                case BuildLayer.Finishing:
                    return AfterServices;
                case BuildLayer.Inspection:
                    return AllBeforeInspection;
                default:
                    return None;
            }
        }

        /// <summary>True if this layer contributes to the "comfort" sub-score.</summary>
        public static bool AffectsComfort(BuildLayer layer)
        {
            return layer == BuildLayer.Walls
                   || layer == BuildLayer.Plumbing
                   || layer == BuildLayer.Insulation;
        }
    }
}

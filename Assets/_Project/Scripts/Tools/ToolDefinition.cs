using System;
using BuildingGame.Core;
using UnityEngine;
using BuildingGame.Building;

namespace BuildingGame.Tools
{
    public enum ToolKind
    {
        Axe,
        HandSaw,
        Hammer,
        Screwdriver,
        Shovel,
        Wheelbarrow,
        Trailer,
        Chainsaw,
        CircularSaw,
        WoodChipper,
        PipeWrench,
        Multimeter,
        CableReel,
        Excavator,
        Harvester,
        ConcreteMixer,
        Crane,
        DoughRoller,
        PierogiFormer,
    }

    /// <summary>
    /// A tool. Speed and quality are separate values on purpose: heavy tools are
    /// fast and sloppy, hand tools are slow and clean (design doc pillar P2).
    /// </summary>
    [CreateAssetMenu(menuName = "Building Game/Tool", fileName = "Tool_New")]
    public class ToolDefinition : ScriptableObject
    {
        public string displayName = "Hand Saw";

        public ToolKind kind = ToolKind.HandSaw;

        [Tooltip("0 = starting hand tools. Higher tiers unlock with site tiers.")]
        public int tier;

        [Tooltip("Work units per second on a layer this tool is meant for.")]
        public float workRate = 1f;

        [Tooltip("Quality multiplier: 1.0 is a clean hand job, 0.6 is a chainsaw rush.")]
        [Range(0.3f, 1.2f)]
        public float qualityMultiplier = 1f;

        [Tooltip("Seconds between two hold-to-work actions with this tool.")]
        public float actionInterval = GameConstants.WorkSwingSeconds;

        [Tooltip("Powered driver or reel: two screws per action instead of one.")]
        public bool powerTool;

        [Tooltip("Layers this tool is designed for. Empty = usable anywhere at half rate.")]
        public BuildLayer[] efficientOn = new BuildLayer[0];

        public bool IsEfficientOn(BuildLayer layer)
        {
            return efficientOn != null && Array.IndexOf(efficientOn, layer) >= 0;
        }

        public float GetWorkRate(BuildLayer layer)
        {
            return IsEfficientOn(layer) ? workRate : workRate * 0.5f;
        }

        public float GetQuality(BuildLayer layer)
        {
            return IsEfficientOn(layer) ? qualityMultiplier : qualityMultiplier * 0.8f;
        }
    }
}

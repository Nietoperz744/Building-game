using System;
using UnityEngine;

namespace BuildingGame.Building
{
    /// <summary>
    /// State of a single layer on a single section. This is the unit that gets
    /// saved and, later, the unit that gets synced in multiplayer: nine small
    /// structs per section, never per-part physics.
    /// </summary>
    [Serializable]
    public struct LayerState
    {
        public BuildLayer Layer;

        /// <summary>0..1 work progress.</summary>
        [Range(0f, 1f)] public float Work;

        /// <summary>
        /// Work-weighted average of the quality samples taken while working.
        /// 0..1, where 1 is a perfect job. Rushing with heavy tools lowers it.
        /// </summary>
        [Range(0f, 1f)] public float Quality;

        public bool Complete;

        /// <summary>How many times the player had to redo this layer.</summary>
        public int ReworkCount;

        public static LayerState For(BuildLayer layer)
        {
            return new LayerState
            {
                Layer = layer,
                Work = 0f,
                Quality = 0f,
                Complete = false,
                ReworkCount = 0,
            };
        }

        public float QualityPercent => Quality * 100f;
    }
}

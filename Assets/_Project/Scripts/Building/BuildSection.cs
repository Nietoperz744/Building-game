using System.Collections.Generic;
using UnityEngine;

namespace BuildingGame.Building
{
    /// <summary>
    /// One buildable section: a room, a wing, or a whole small building.
    /// Owns nine <see cref="LayerState"/> values, applies work to them and folds
    /// in the quality of each action.
    ///
    /// Nothing here talks to input, UI or networking on purpose: this class is
    /// the testable core of the construction system.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildSection : MonoBehaviour
    {
        [SerializeField] private string sectionId = "section-01";

        [Tooltip("Usable floor area in square metres. Drives heating cost and contracts.")]
        [SerializeField] private float floorArea = 16f;

        [Tooltip("Rentable rooms inside this section.")]
        [SerializeField] private int roomsInSection = 1;

        [SerializeField] private LayerState[] layers = new LayerState[BuildLayers.Count];

        public string SectionId => sectionId;
        public float FloorArea => floorArea;
        public int RoomsInSection => roomsInSection;
        public IReadOnlyList<LayerState> Layers => layers;

        private void Awake()
        {
            EnsureLayerArray();
        }

        public void Configure(string id, float area, int rooms)
        {
            sectionId = id;
            floorArea = Mathf.Max(0f, area);
            roomsInSection = Mathf.Max(0, rooms);
        }

        /// <summary>
        /// Guarantees the array is sized to the enum and in enum order, so
        /// <c>(int)layer</c> is a safe index.
        /// </summary>
        public void EnsureLayerArray()
        {
            if (layers != null && layers.Length == BuildLayers.Count) return;

            var rebuilt = new LayerState[BuildLayers.Count];
            for (int i = 0; i < BuildLayers.Count; i++)
            {
                var layer = (BuildLayer)i;
                bool keep = layers != null && i < layers.Length && layers[i].Layer == layer;
                rebuilt[i] = keep ? layers[i] : LayerState.For(layer);
            }

            layers = rebuilt;
        }

        public LayerState GetState(BuildLayer layer)
        {
            EnsureLayerArray();
            return layers[(int)layer];
        }

        public bool IsLayerComplete(BuildLayer layer)
        {
            return GetState(layer).Complete;
        }

        public float LayerQuality01(BuildLayer layer)
        {
            return GetState(layer).Quality;
        }

        /// <summary>True when every prerequisite is complete and this layer is not.</summary>
        public bool CanStartLayer(BuildLayer layer)
        {
            if (IsLayerComplete(layer)) return false;

            var prerequisites = BuildLayers.Prerequisites(layer);
            for (int i = 0; i < prerequisites.Length; i++)
            {
                if (!IsLayerComplete(prerequisites[i])) return false;
            }

            return true;
        }

        /// <summary>
        /// Adds work to a layer and folds the quality of that work into the
        /// running average. Returns how much progress was actually applied (0..1),
        /// so a caller can stop a hold-to-work loop when the layer completes.
        /// </summary>
        /// <param name="progressDelta">Normalised work for this action.</param>
        /// <param name="qualitySample">0..1 quality of this action.</param>
        public float AddWork(BuildLayer layer, float progressDelta, float qualitySample)
        {
            EnsureLayerArray();

            int index = (int)layer;
            var state = layers[index];
            if (state.Complete) return 0f;

            float applied = Mathf.Min(Mathf.Clamp01(progressDelta), 1f - state.Work);
            if (applied <= 0f) return 0f;

            float newWork = state.Work + applied;
            float sample = Mathf.Clamp01(qualitySample);

            // Work-weighted average: a rushed final 5% cannot hide a bad build,
            // and a careful layer cannot be ruined by one later sloppy action.
            state.Quality = (state.Quality * state.Work + sample * applied) / newWork;
            state.Work = newWork;

            if (newWork >= 0.9999f)
            {
                state.Work = 1f;
                state.Complete = true;
            }

            layers[index] = state;
            return applied;
        }

        /// <summary>
        /// Inspector failed an item on this layer: it goes back to being
        /// workable, keeps its rework count, and loses some quality.
        /// </summary>
        public void ReopenLayer(BuildLayer layer, float qualityPenalty = 0.15f)
        {
            EnsureLayerArray();

            int index = (int)layer;
            var state = layers[index];

            if (!state.Complete) return;

            state.Complete = false;
            state.Work = Mathf.Clamp01(state.Work - 0.25f);
            state.Quality = Mathf.Clamp01(state.Quality - qualityPenalty);
            state.ReworkCount++;
            layers[index] = state;
        }

        public bool IsReadyForInspection
        {
            get
            {
                var prerequisites = BuildLayers.Prerequisites(BuildLayer.Inspection);
                for (int i = 0; i < prerequisites.Length; i++)
                {
                    if (!IsLayerComplete(prerequisites[i])) return false;
                }

                return !IsLayerComplete(BuildLayer.Inspection);
            }
        }

        public bool IsFullyComplete
        {
            get
            {
                for (int i = 0; i < BuildLayers.Count; i++)
                {
                    if (!layers[i].Complete) return false;
                }

                return true;
            }
        }

        /// <summary>Mean quality (0..1) over the given layers; 0 if none complete.</summary>
        public float AverageQuality(params BuildLayer[] subset)
        {
            if (subset == null || subset.Length == 0) return 0f;

            float total = 0f;
            for (int i = 0; i < subset.Length; i++)
            {
                total += LayerQuality01(subset[i]);
            }

            return total / subset.Length;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            floorArea = Mathf.Max(0f, floorArea);
            roomsInSection = Mathf.Max(0, roomsInSection);
            EnsureLayerArray();
        }
#endif
    }
}

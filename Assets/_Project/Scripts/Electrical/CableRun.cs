using System;
using System.Collections.Generic;
using BuildingGame.Building;
using BuildingGame.Core;
using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// One cable run, panel end to room end. This is the deliberate scope guard
    /// from design doc 12.4: a spline through a few anchors, not cable physics.
    ///
    /// The run owns three facts and nothing else: its route length, whether it
    /// has been pulled (metres taken from the spool), and how many termination
    /// screws are still missing at the panel.
    /// </summary>
    [DisallowMultipleComponent]
    public class CableRun : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform panelEnd;
        [SerializeField] private Transform roomEnd;

        [Tooltip("Optional pull-through points between the panel and the room.")]
        [SerializeField] private Transform[] routePoints = new Transform[0];

        [Tooltip("How far the cable hangs between anchors, in metres.")]
        [SerializeField] private float sagMetres = 0.12f;

        [Tooltip("Samples per span. Higher is smoother and costs nothing at rest.")]
        [Range(2, 24)]
        [SerializeField] private int samplesPerSpan = 8;

        [SerializeField] private int terminationScrewsRequired = GameConstants.ScrewsPerTermination;

        private readonly List<Vector3> polyline = new List<Vector3>();
        private int terminationScrewsDone;
        private float qualitySum;
        private int qualitySamples;

        /// <summary>Raised when the polyline is rebuilt, so the renderer can redraw.</summary>
        public event Action Rebuilt;

        /// <summary>Raised when the run changes state (pulled, screwed).</summary>
        public event Action Changed;

        public bool IsPulled { get; private set; }

        public int TerminationScrewsRequired => terminationScrewsRequired;
        public int TerminationScrewsDone => terminationScrewsDone;
        public int TerminationScrewsRemaining => Mathf.Max(0, terminationScrewsRequired - terminationScrewsDone);

        public bool IsTerminated => terminationScrewsDone >= terminationScrewsRequired;
        public bool IsComplete => IsPulled && IsTerminated;

        /// <summary>"1.2 kW" style quality of the work done on this run, 0..1.</summary>
        public float Quality01 => qualitySamples == 0 ? 1f : qualitySum / qualitySamples;

        /// <summary>Straight route length in metres, anchors only (no sag).</summary>
        public float Length { get; private set; }

        /// <summary>Metres of cable the spool must give up for this route.</summary>
        public float CableNeededMetres =>
            Mathf.Ceil(Length * GameConstants.CableWasteFactor * 10f) / 10f;

        public IReadOnlyList<Vector3> Polyline => polyline;

        private void Awake()
        {
            RebuildPolyline();
        }

        /// <summary>Used by the greybox builder and by prefab wiring.</summary>
        public void SetEnds(Transform panelSide, Transform roomSide)
        {
            panelEnd = panelSide;
            roomEnd = roomSide;
            RebuildPolyline();
        }

        public void ConfigureRoute(Transform[] points, float sag)
        {
            routePoints = points ?? new Transform[0];
            sagMetres = Mathf.Max(0f, sag);
            RebuildPolyline();
        }

        /// <summary>
        /// Builds the drawn route and its length. Sag is only applied on spans
        /// longer than a metre, so a run down a wall stays flat and tight.
        /// </summary>
        public void RebuildPolyline()
        {
            polyline.Clear();
            Length = 0f;
            samplesPerSpan = Mathf.Clamp(samplesPerSpan, 2, 24);

            Vector3 panel = panelEnd != null ? panelEnd.position : transform.position;
            Vector3 room = roomEnd != null ? roomEnd.position : transform.position + transform.forward;

            var anchors = new List<Vector3>(4 + (routePoints != null ? routePoints.Length : 0));
            anchors.Add(panel);

            if (routePoints != null)
            {
                for (int i = 0; i < routePoints.Length; i++)
                {
                    if (routePoints[i] != null) anchors.Add(routePoints[i].position);
                }
            }

            anchors.Add(room);

            for (int span = 0; span < anchors.Count - 1; span++)
            {
                Vector3 a = anchors[span];
                Vector3 b = anchors[span + 1];
                float spanLength = Vector3.Distance(a, b);
                Length += spanLength;

                float sag = spanLength > 1f ? sagMetres * Mathf.Clamp01(spanLength / 3f) : 0f;

                for (int i = 0; i <= samplesPerSpan; i++)
                {
                    float t = i / (float)samplesPerSpan;
                    Vector3 point = Vector3.Lerp(a, b, t);
                    point += Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                    polyline.Add(point);
                }
            }

            Rebuilt?.Invoke();
        }

        // ------------------------------------------------------------------
        // Interactions
        // ------------------------------------------------------------------

        public bool CanInteract(ToolDefinition tool)
        {
            if (tool == null || IsComplete) return false;
            if (!IsPulled) return tool.kind == ToolKind.CableReel;
            return tool.kind == ToolKind.Screwdriver;
        }

        public string GetPrompt(ToolDefinition tool)
        {
            if (IsComplete)
                return $"Cable run - terminated, {Length:0.0} m";

            if (!IsPulled)
            {
                if (tool != null && tool.kind != ToolKind.CableReel)
                    return $"Pull the cable run with the cable reel ({CableNeededMetres:0.0} m)";

                return $"Pull the cable run ({CableNeededMetres:0.0} m of cable, {Length:0.0} m route)";
            }

            return $"Terminate at the panel ({TerminationScrewsDone}/{terminationScrewsRequired} screws)";
        }

        public void Interact(PlayerInteractor player, ToolDefinition tool)
        {
            if (!CanInteract(tool)) return;

            if (!IsPulled)
            {
                Pull(player, tool);
                return;
            }

            ScrewTermination(tool);
        }

        /// <summary>Takes the cable from the player's spool. Returns false if short.</summary>
        public bool Pull(PlayerInteractor player, ToolDefinition tool)
        {
            if (IsPulled) return true;

            var spool = player != null ? player.GetComponentInParent<CableSpool>() : null;
            if (spool == null) return false;

            RebuildPolyline();

            if (!spool.TryConsume(CableNeededMetres)) return false;

            IsPulled = true;
            RecordQuality(tool);
            Changed?.Invoke();
            return true;
        }

        /// <summary>One screw action at the panel end (two with a powered driver).</summary>
        public void ScrewTermination(ToolDefinition tool)
        {
            if (!IsPulled || IsTerminated) return;

            terminationScrewsDone = Mathf.Min(
                terminationScrewsRequired,
                terminationScrewsDone + Wiring.ScrewsPerAction(tool));

            RecordQuality(tool);
            Changed?.Invoke();
        }

        private void RecordQuality(ToolDefinition tool)
        {
            if (tool == null) return;

            qualitySum += tool.GetQuality(BuildLayer.Electrics);
            qualitySamples++;
        }

        private void OnDrawGizmosSelected()
        {
            if (polyline.Count < 2) RebuildPolyline();

            Gizmos.color = IsPulled ? new Color(0.25f, 0.55f, 0.35f) : new Color(0.75f, 0.55f, 0.25f);
            for (int i = 0; i < polyline.Count - 1; i++)
            {
                Gizmos.DrawLine(polyline[i], polyline[i + 1]);
            }

            if (panelEnd != null) Gizmos.DrawWireSphere(panelEnd.position, 0.06f);
            if (roomEnd != null) Gizmos.DrawWireSphere(roomEnd.position, 0.06f);
        }
    }
}

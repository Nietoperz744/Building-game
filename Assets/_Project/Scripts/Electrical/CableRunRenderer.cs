using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// Draws a <see cref="CableRun"/> as a line, and nothing else. No physics,
    /// no joints, no capsules: the visual is the spline and the truth is the
    /// circuit. Hides itself until the run has actually been pulled.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    [RequireComponent(typeof(CableRun))]
    public class CableRunRenderer : MonoBehaviour
    {
        [SerializeField] private Material cableMaterial;

        [SerializeField] private Color pulledColour = new Color(0.16f, 0.15f, 0.13f);
        [SerializeField] private Color terminatedColour = new Color(0.30f, 0.24f, 0.14f);

        [SerializeField] private float width = 0.018f;

        private LineRenderer line;
        private CableRun run;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            run = GetComponent<CableRun>();

            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            if (cableMaterial != null)
            {
                line.sharedMaterial = cableMaterial;
            }
            else
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null) line.sharedMaterial = new Material(shader);
            }

            run.Rebuilt += Redraw;
            run.Changed += Redraw;
            Redraw();
        }

        private void OnDestroy()
        {
            if (run == null) return;

            run.Rebuilt -= Redraw;
            run.Changed -= Redraw;
        }

        private void Redraw()
        {
            if (line == null || run == null) return;

            var points = run.Polyline;
            bool visible = run.IsPulled && points != null && points.Count >= 2;

            line.enabled = visible;
            if (!visible) return;

            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++)
            {
                line.SetPosition(i, points[i]);
            }

            line.startColor = run.IsComplete ? terminatedColour : pulledColour;
            line.endColor = line.startColor;
        }
    }
}

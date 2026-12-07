using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuildingGame.UI
{
    /// <summary>
    /// Draws the structure inside the paper cards: a faint graph-paper grid, a
    /// second hairline frame set in from the edge, and four ochre corner
    /// brackets. UXML cannot repeat an element and a tiled texture would not
    /// stay crisp at every panel scale, so the markup stays clean and the
    /// pattern is generated from the card's real size.
    ///
    /// Add the class "grid" to any element that should get the paper grid, and
    /// "frame" to any element that should get the inset frame and brackets.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class PaperGrid : MonoBehaviour
    {
        [Tooltip("Graph paper cell size in UI pixels at the panel reference resolution.")]
        [SerializeField] private float cell = 10f;

        [Tooltip("Hard cap so a huge panel never generates thousands of elements.")]
        [SerializeField] private int maxLines = 180;

        private UIDocument document;
        private bool decorated;

        private void Start()
        {
            document = GetComponent<UIDocument>();

            // UIDocument builds its tree in OnEnable and layout settles a frame
            // later, so decorate after the first layout pass.
            var root = document != null ? document.rootVisualElement : null;
            root?.schedule.Execute(Decorate).StartingIn(1);
        }

        private void Decorate()
        {
            var root = document != null ? document.rootVisualElement : null;
            if (root == null || decorated) return;

            decorated = true;

            var gridHosts = new List<VisualElement>(root.Query<VisualElement>(className: "grid").ToList());
            foreach (var host in gridHosts)
            {
                host.RegisterCallback<GeometryChangedEvent>(_ => Rebuild(host));
                Rebuild(host);
            }

            var frameHosts = new List<VisualElement>(root.Query<VisualElement>(className: "frame").ToList());
            foreach (var host in frameHosts) BuildFrame(host);
        }

        /// <summary>Rebuilds only when the resolved size crosses a whole cell.</summary>
        private void Rebuild(VisualElement host)
        {
            int columns = Mathf.FloorToInt(host.resolvedStyle.width / cell);
            int rows = Mathf.FloorToInt(host.resolvedStyle.height / cell);

            if (columns < 1 || rows < 1) return;
            if (columns + rows > maxLines) return;

            var previous = host.userData is Vector2Int size ? size : Vector2Int.zero;
            if (previous.x == columns && previous.y == rows) return;

            host.userData = new Vector2Int(columns, rows);

            for (int i = host.childCount - 1; i >= 0; i--)
            {
                if (host[i].ClassListContains("paper-line")) host.RemoveAt(i);
            }

            // Inserted at index 0 so the card's own content always sits on top.
            for (int column = 1; column <= columns; column++) host.Insert(0, Line(true, column * cell));
            for (int row = 1; row <= rows; row++) host.Insert(0, Line(false, row * cell));
        }

        private static VisualElement Line(bool vertical, float offset)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("paper-line");
            line.style.position = Position.Absolute;

            if (vertical)
            {
                line.style.left = offset;
                line.style.top = 0;
                line.style.width = 1;
                line.style.height = Length.Percent(100);
            }
            else
            {
                line.style.top = offset;
                line.style.left = 0;
                line.style.height = 1;
                line.style.width = Length.Percent(100);
            }

            return line;
        }

        private static void BuildFrame(VisualElement host)
        {
            if (host.ClassListContains("frame--built")) return;
            host.AddToClassList("frame--built");

            var inner = new VisualElement { pickingMode = PickingMode.Ignore };
            inner.AddToClassList("frame__inner");
            host.Insert(0, inner);

            string[] corners = { "tl", "tr", "bl", "br" };
            for (int i = corners.Length - 1; i >= 0; i--)
            {
                var corner = new VisualElement { pickingMode = PickingMode.Ignore };
                corner.AddToClassList("frame__corner");
                corner.AddToClassList("frame__corner--" + corners[i]);
                host.Insert(0, corner);
            }
        }
    }
}

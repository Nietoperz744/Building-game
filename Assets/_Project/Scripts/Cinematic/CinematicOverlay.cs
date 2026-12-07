using UnityEngine;
using UnityEngine.UIElements;

namespace BuildingGame.Cinematics
{
    /// <summary>
    /// Thin view over Cinematic.uxml. It holds no timing of its own: the
    /// sequence drives it every frame, so a skip or a cut never leaves a
    /// half-finished tween behind.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class CinematicOverlay : MonoBehaviour
    {
        private VisualElement root;
        private VisualElement veil;
        private VisualElement barTop;
        private VisualElement barBottom;
        private VisualElement caption;
        private Label captionEyebrow;
        private Label captionLine;
        private Label skip;

        private bool warned;

        public bool Ready => root != null;

        private void Awake()
        {
            Ensure();
        }

        /// <summary>Safe to call at any point; binds once the document has a tree.</summary>
        public bool Ensure()
        {
            if (root != null) return true;

            var document = GetComponent<UIDocument>();
            var tree = document != null ? document.rootVisualElement : null;
            if (tree == null) return false;

            root = tree.Q<VisualElement>("cine");
            if (root == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("Cinematic: the UXML is missing its named elements. " +
                                     "Check Assets/_Project/UI/Cinematic/Cinematic.uxml.");
                }

                return false;
            }

            veil = tree.Q<VisualElement>("veil");
            barTop = tree.Q<VisualElement>("bar-top");
            barBottom = tree.Q<VisualElement>("bar-bottom");
            caption = tree.Q<VisualElement>("caption");
            captionEyebrow = tree.Q<Label>("caption-eyebrow");
            captionLine = tree.Q<Label>("caption-line");
            skip = tree.Q<Label>("skip");

            SetVisible(false);
            return true;
        }

        public void SetVisible(bool visible)
        {
            if (!Ensure()) return;

            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>0 is clear, 1 is black.</summary>
        public void SetFade(float alpha01)
        {
            if (!Ensure() || veil == null) return;

            veil.style.opacity = Mathf.Clamp01(alpha01);
        }

        /// <summary>0 is no bars, 1 is the full 2.39:1 frame.</summary>
        public void SetBars(float amount01)
        {
            if (!Ensure()) return;

            float height = Mathf.Clamp01(amount01) * 12.5f;
            if (barTop != null) barTop.style.height = Length.Percent(height);
            if (barBottom != null) barBottom.style.height = Length.Percent(height);
        }

        public void SetCaption(string eyebrow, string line)
        {
            if (!Ensure()) return;

            if (captionEyebrow != null) captionEyebrow.text = eyebrow;
            if (captionLine != null) captionLine.text = line;
        }

        public void SetCaptionOpacity(float alpha01)
        {
            if (!Ensure() || caption == null) return;

            caption.style.opacity = Mathf.Clamp01(alpha01);
        }

        public void SetSkipVisible(bool visible)
        {
            if (!Ensure() || skip == null) return;

            skip.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

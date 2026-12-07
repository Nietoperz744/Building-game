using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BuildingGame.UI
{
    /// <summary>
    /// The front door. One paper card over the yard, three choices, and a
    /// one-line briefing before the scene loads so the first thing a new
    /// player reads is what the job actually is.
    ///
    /// Keyboard works throughout: Tab or the arrows move between the actions,
    /// Enter chooses, Escape closes the controls sheet.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        public const string YardSceneName = "Yard";

        [SerializeField] private UIDocument document;

        [Tooltip("Seconds the whole menu takes to fade up on load.")]
        [SerializeField] private float fadeSeconds = 0.35f;

        [Tooltip("Seconds the day-one briefing stays on screen before the yard loads.")]
        [SerializeField] private float briefingSeconds = 1.6f;

        private VisualElement root;
        private VisualElement card;
        private VisualElement briefing;
        private VisualElement sheet;
        private Button startButton;
        private Button controlsButton;
        private Button quitButton;
        private Button backButton;
        private Label status;

        private bool busy;

        private void Awake()
        {
            if (document == null) document = GetComponent<UIDocument>();

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        // Start, not OnEnable: UIDocument builds its visual tree in its own
        // OnEnable, and the order between the two components is not guaranteed.
        private void Start()
        {
            if (document == null) document = GetComponent<UIDocument>();
            if (document == null) return;

            root = document.rootVisualElement;
            if (root == null) return;

            card = root.Q<VisualElement>("card");
            briefing = root.Q<VisualElement>("briefing");
            sheet = root.Q<VisualElement>("sheet");

            startButton = root.Q<Button>("start");
            controlsButton = root.Q<Button>("controls");
            quitButton = root.Q<Button>("quit");
            backButton = root.Q<Button>("back");
            status = root.Q<Label>("status");

            if (startButton == null || card == null)
            {
                Debug.LogWarning("Main menu: the UXML is missing its named elements. " +
                                 "Check Assets/_Project/UI/Menu/MainMenu.uxml.");
                return;
            }

            startButton.clicked += StartGame;
            controlsButton.clicked += OpenControls;
            quitButton.clicked += QuitGame;
            backButton.clicked += CloseControls;

            // Escape has to work while a button holds focus, so listen on the way down.
            root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            SetBriefingVisible(false);
            SetSheetVisible(false);
            ReportMissingYard();

            StartCoroutine(FadeIn());
            startButton.schedule.Execute(() => startButton.Focus()).StartingIn(80);
        }

        private void OnDestroy()
        {
            if (startButton != null) startButton.clicked -= StartGame;
            if (controlsButton != null) controlsButton.clicked -= OpenControls;
            if (quitButton != null) quitButton.clicked -= QuitGame;
            if (backButton != null) backButton.clicked -= CloseControls;

            if (root != null) root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }

        // ------------------------------------------------------------------

        private void StartGame()
        {
            if (busy) return;

            if (!Application.CanStreamedLevelBeLoaded(YardSceneName))
            {
                if (status != null) status.text = "Yard scene is not in the build settings";
                Debug.LogError("Main menu: \"" + YardSceneName + "\" is not in the build settings. " +
                               "Run Building Game -> Build Game Scenes.");
                return;
            }

            busy = true;
            if (card != null) card.style.display = DisplayStyle.None;
            SetBriefingVisible(true);

            StartCoroutine(EnterYard());
        }

        private IEnumerator FadeIn()
        {
            if (root == null) yield break;

            float elapsed = 0f;
            root.style.opacity = 0f;

            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                root.style.opacity = Mathf.Clamp01(elapsed / fadeSeconds);
                yield return null;
            }

            root.style.opacity = 1f;
        }

        private IEnumerator EnterYard()
        {
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += Time.unscaledDeltaTime;
                if (briefing != null) briefing.style.opacity = Mathf.Clamp01(elapsed / 0.25f);
                yield return null;
            }

            if (briefing != null) briefing.style.opacity = 1f;

            yield return new WaitForSecondsRealtime(briefingSeconds);

            SceneManager.LoadScene(YardSceneName);
        }

        private void OpenControls()
        {
            SetSheetVisible(true);
            backButton?.Focus();
        }

        private void CloseControls()
        {
            SetSheetVisible(false);
            controlsButton?.Focus();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape) return;

            if (sheet != null && sheet.style.display == DisplayStyle.Flex)
            {
                CloseControls();
                evt.StopPropagation();
            }
        }

        private void SetBriefingVisible(bool visible)
        {
            if (briefing == null) return;

            briefing.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            briefing.style.opacity = visible ? 0f : 1f;
        }

        private void SetSheetVisible(bool visible)
        {
            if (sheet != null) sheet.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ReportMissingYard()
        {
            if (status == null) return;
            if (Application.CanStreamedLevelBeLoaded(YardSceneName)) return;

            status.text = "generate the scenes first";
            startButton.SetEnabled(false);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

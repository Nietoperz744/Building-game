using System.Collections;
using BuildingGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BuildingGame.UI
{
    /// <summary>
    /// The front door. One paper card over the yard, then a one-line briefing
    /// before the yard loads so the first thing a new player reads is what the
    /// job actually is. The settings sheet writes through <see cref="GameSettings"/>;
    /// the player picks those values up when it spawns.
    ///
    /// Keyboard works throughout: Tab or the arrows move between controls,
    /// Enter chooses, Escape closes the open sheet.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        public const string YardSceneName = "Yard";

        private const float SensitivityStep = 0.1f;
        private const float FieldOfViewStep = GameConstants.FieldOfViewStep;

        [SerializeField] private UIDocument document;

        [Tooltip("Seconds the whole menu takes to fade up on load.")]
        [SerializeField] private float fadeSeconds = 0.35f;

        [Tooltip("Seconds the day-one briefing stays on screen before the yard loads.")]
        [SerializeField] private float briefingSeconds = 1.6f;

        private VisualElement root;
        private VisualElement card;
        private VisualElement briefing;
        private VisualElement sheet;
        private VisualElement settingsPanel;

        private Button startButton;
        private Button settingsButton;
        private Button controlsButton;
        private Button quitButton;
        private Button backButton;
        private Button settingsBackButton;
        private Button sensitivityDownButton;
        private Button sensitivityUpButton;
        private Button fieldOfViewDownButton;
        private Button fieldOfViewUpButton;
        private Button invertButton;
        private Button bobButton;

        private Label status;
        private Label sensitivityValue;
        private Label fieldOfViewValue;

        private bool busy;

        private void Awake()
        {
            if (document == null) document = GetComponent<UIDocument>();

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            GameSettings.Load();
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
            settingsPanel = root.Q<VisualElement>("settings-panel");

            startButton = root.Q<Button>("start");
            settingsButton = root.Q<Button>("settings-button");
            controlsButton = root.Q<Button>("controls");
            quitButton = root.Q<Button>("quit");
            backButton = root.Q<Button>("back");
            settingsBackButton = root.Q<Button>("settings-back");
            sensitivityDownButton = root.Q<Button>("sens-down");
            sensitivityUpButton = root.Q<Button>("sens-up");
            fieldOfViewDownButton = root.Q<Button>("fov-down");
            fieldOfViewUpButton = root.Q<Button>("fov-up");
            invertButton = root.Q<Button>("invert");
            bobButton = root.Q<Button>("bob");
            status = root.Q<Label>("status");
            sensitivityValue = root.Q<Label>("sens-value");
            fieldOfViewValue = root.Q<Label>("fov-value");

            if (startButton == null || card == null)
            {
                Debug.LogWarning("Main menu: the UXML is missing its named elements. " +
                                 "Check Assets/_Project/UI/Menu/MainMenu.uxml.");
                return;
            }

            startButton.clicked += StartGame;
            settingsButton.clicked += OpenSettings;
            controlsButton.clicked += OpenControls;
            quitButton.clicked += QuitGame;
            backButton.clicked += CloseControls;
            settingsBackButton.clicked += CloseSettings;
            sensitivityDownButton.clicked += LowerSensitivity;
            sensitivityUpButton.clicked += RaiseSensitivity;
            fieldOfViewDownButton.clicked += LowerFieldOfView;
            fieldOfViewUpButton.clicked += RaiseFieldOfView;
            invertButton.clicked += ToggleInvert;
            bobButton.clicked += ToggleHeadBob;

            // Escape has to work while a button holds focus, so listen on the way down.
            root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            SetBriefingVisible(false);
            SetSheetVisible(false);
            SetSettingsVisible(false);
            RefreshSettings();
            ReportMissingYard();

            StartCoroutine(FadeIn());
            startButton.schedule.Execute(() => startButton.Focus()).StartingIn(80);
        }

        private void OnDestroy()
        {
            if (startButton != null) startButton.clicked -= StartGame;
            if (settingsButton != null) settingsButton.clicked -= OpenSettings;
            if (controlsButton != null) controlsButton.clicked -= OpenControls;
            if (quitButton != null) quitButton.clicked -= QuitGame;
            if (backButton != null) backButton.clicked -= CloseControls;
            if (settingsBackButton != null) settingsBackButton.clicked -= CloseSettings;
            if (sensitivityDownButton != null) sensitivityDownButton.clicked -= LowerSensitivity;
            if (sensitivityUpButton != null) sensitivityUpButton.clicked -= RaiseSensitivity;
            if (fieldOfViewDownButton != null) fieldOfViewDownButton.clicked -= LowerFieldOfView;
            if (fieldOfViewUpButton != null) fieldOfViewUpButton.clicked -= RaiseFieldOfView;
            if (invertButton != null) invertButton.clicked -= ToggleInvert;
            if (bobButton != null) bobButton.clicked -= ToggleHeadBob;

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

        // ------------------------------------------------------------------

        private void OpenControls()
        {
            SetSettingsVisible(false);
            SetSheetVisible(true);
            backButton?.Focus();
        }

        private void CloseControls()
        {
            SetSheetVisible(false);
            controlsButton?.Focus();
        }

        private void OpenSettings()
        {
            SetSheetVisible(false);
            RefreshSettings();
            SetSettingsVisible(true);
            settingsBackButton?.Focus();
        }

        private void CloseSettings()
        {
            SetSettingsVisible(false);
            settingsButton?.Focus();
        }

        private void LowerSensitivity()
        {
            GameSettings.LookSensitivity = GameSettings.LookSensitivity - SensitivityStep;
            RefreshSettings();
        }

        private void RaiseSensitivity()
        {
            GameSettings.LookSensitivity = GameSettings.LookSensitivity + SensitivityStep;
            RefreshSettings();
        }

        private void LowerFieldOfView()
        {
            GameSettings.FieldOfView = GameSettings.FieldOfView - FieldOfViewStep;
            RefreshSettings();
        }

        private void RaiseFieldOfView()
        {
            GameSettings.FieldOfView = GameSettings.FieldOfView + FieldOfViewStep;
            RefreshSettings();
        }

        private void ToggleInvert()
        {
            GameSettings.InvertY = !GameSettings.InvertY;
            RefreshSettings();
        }

        private void ToggleHeadBob()
        {
            GameSettings.HeadBob = !GameSettings.HeadBob;
            RefreshSettings();
        }

        private void RefreshSettings()
        {
            if (sensitivityValue != null)
            {
                sensitivityValue.text = GameSettings.LookSensitivity.ToString("0.0") + "x";
            }

            if (fieldOfViewValue != null)
            {
                fieldOfViewValue.text = GameSettings.FieldOfView.ToString("0") + "°";
            }

            SetToggle(invertButton, GameSettings.InvertY);
            SetToggle(bobButton, GameSettings.HeadBob);
        }

        private static void SetToggle(Button button, bool on)
        {
            if (button == null) return;

            button.text = on ? "ON" : "OFF";
            button.EnableInClassList("settings__toggle--on", on);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape) return;

            if (settingsPanel != null && settingsPanel.style.display == DisplayStyle.Flex)
            {
                CloseSettings();
                evt.StopPropagation();
                return;
            }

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

        private void SetSettingsVisible(bool visible)
        {
            if (settingsPanel != null)
            {
                settingsPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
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

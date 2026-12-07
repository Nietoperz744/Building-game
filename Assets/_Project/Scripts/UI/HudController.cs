using BuildingGame.Core;
using BuildingGame.Economy;
using BuildingGame.Field;
using BuildingGame.Tools;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuildingGame.UI
{
    /// <summary>
    /// The in-game HUD: cash, date, rating, pierogi rate, held tool, carry load,
    /// crosshair and the interact prompt.
    ///
    /// It reads the real systems every frame and writes through
    /// <see cref="HudModel"/>, so the visual tree is only touched when a value
    /// actually changes. The prompt stays a single line on purpose: whatever
    /// IInteractable says is what the player reads, without the HUD second-guessing it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class HudController : MonoBehaviour
    {
        [Header("Sources (auto-found when left empty)")]
        [SerializeField] private EconomyManager economy;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private MaterialInventory inventory;
        [SerializeField] private UIDocument document;

        [Header("Display")]
        [Tooltip("Currency suffix shown after the cash figure.")]
        [SerializeField] private string currencySymbol = "zl";

        private readonly HudModel model = new HudModel();

        private VisualElement root;
        private VisualElement promptRoot;
        private VisualElement promptFill;
        private VisualElement carryFill;
        private VisualElement blueprintTag;

        private Label cashLabel;
        private Label currencyLabel;
        private Label dateLabel;
        private Label pierogiLabel;
        private Label toolLabel;
        private Label toolQualityLabel;
        private Label carryLabel;
        private Label promptActionLabel;
        private Label promptToolLabel;
        private VisualElement[] stars = new VisualElement[0];

        private bool bound;
        private bool dirty = true;
        private int starsValue;
        private float pierogiPerSecond;
        private float holdProgress01;
        private bool blueprintMode;
        private bool warned;

        // ------------------------------------------------------------------
        // Public API for systems that do not exist yet (inspector, pierogi line)
        // ------------------------------------------------------------------

        public void SetStars(int value)
        {
            starsValue = Mathf.Clamp(value, 0, 5);
            dirty = true;
        }

        public void SetPierogiPerSecond(float value)
        {
            pierogiPerSecond = Mathf.Max(0f, value);
            dirty = true;
        }

        /// <summary>Called by the hold-to-work loop; 0 hides the hairline.</summary>
        public void SetHoldProgress(float value01)
        {
            holdProgress01 = Mathf.Clamp01(value01);
            dirty = true;
        }

        /// <summary>Off-plan "extra cash" work switches the HUD to the blueprint skin.</summary>
        public void SetBlueprintMode(bool enabled)
        {
            if (blueprintMode == enabled) return;

            blueprintMode = enabled;
            ApplyBlueprint();
        }

        /// <summary>Used by the scene builder; safe to call before the tree exists.</summary>
        public void Bind(EconomyManager economyManager, PlayerInteractor playerInteractor,
            MaterialInventory materialInventory)
        {
            economy = economyManager;
            interactor = playerInteractor;
            inventory = materialInventory;
            dirty = true;
        }

        // ------------------------------------------------------------------

        private void Awake()
        {
            if (document == null) document = GetComponent<UIDocument>();
            model.Changed += MarkDirty;
        }

        private void OnEnable()
        {
            Dirty();
        }

        private void OnDisable()
        {
            bound = false;
        }

        private void Dirty()
        {
            dirty = true;
            if (!bound) TryBind();
        }

        private void MarkDirty()
        {
            dirty = true;
        }

        private void Update()
        {
            if (!bound)
            {
                TryBind();
                if (!bound) return;
            }

            PullFromWorld();

            if (dirty) PushToView();
        }

        private void TryBind()
        {
            if (document == null) document = GetComponent<UIDocument>();
            if (document == null) return;

            var tree = document.rootVisualElement;
            if (tree == null) return;

            root = tree.Q<VisualElement>("hud");
            if (root == null) return;

            cashLabel = tree.Q<Label>("cash");
            currencyLabel = tree.Q<Label>("currency");
            dateLabel = tree.Q<Label>("date");
            pierogiLabel = tree.Q<Label>("pierogi");
            toolLabel = tree.Q<Label>("tool");
            toolQualityLabel = tree.Q<Label>("tool-quality");
            carryLabel = tree.Q<Label>("carry");
            carryFill = tree.Q<VisualElement>("carry-fill");
            promptRoot = tree.Q<VisualElement>("prompt");
            promptActionLabel = tree.Q<Label>("prompt-action");
            promptToolLabel = tree.Q<Label>("prompt-tool");
            promptFill = tree.Q<VisualElement>("prompt-fill");
            blueprintTag = tree.Q<VisualElement>("bonus-tag");

            var found = tree.Query<VisualElement>(className: "star").ToList();
            stars = found.ToArray();

            if (economy == null) economy = FindAnyObjectByType<EconomyManager>();
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            if (inventory == null) inventory = FindAnyObjectByType<MaterialInventory>();

            if (cashLabel == null || dateLabel == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("HUD: the UXML is missing its named elements. Check Assets/_Project/UI/Hud/Hud.uxml.");
                }

                return;
            }

            bound = true;
            ApplyBlueprint();
            PushToView();
        }

        private void PullFromWorld()
        {
            model.Cash = economy != null ? economy.Cash : 0f;
            model.Day = economy != null ? economy.Day : 0;
            model.SeasonName = economy != null ? economy.CurrentSeason.ToString() : "-";
            model.Stars = starsValue;
            model.PierogiPerSecond = pierogiPerSecond;

            var tool = interactor != null ? interactor.HeldTool : null;
            model.ToolName = tool != null ? tool.displayName : "Empty hands";
            model.ToolQuality = tool != null ? QualityWord(tool) : string.Empty;

            model.Prompt = interactor != null ? interactor.CurrentPrompt : string.Empty;
            model.HoldProgress01 = holdProgress01;

            model.CarryUnits = CountCarried();
            model.CarryCapacity = Mathf.RoundToInt(GameConstants.CarryCapacityUnits);
        }

        private int CountCarried()
        {
            if (inventory == null) return 0;

            int total = 0;
            var stacks = inventory.Stacks;
            if (stacks == null) return 0;

            for (int i = 0; i < stacks.Count; i++)
            {
                total += stacks[i].Amount;
            }

            return total;
        }

        private void PushToView()
        {
            dirty = false;

            if (cashLabel != null) cashLabel.text = Mathf.RoundToInt(model.Cash).ToString("N0");
            if (currencyLabel != null) currencyLabel.text = currencySymbol;
            if (dateLabel != null) dateLabel.text = $"Day {model.Day}  -  {model.SeasonName}";

            if (pierogiLabel != null)
            {
                pierogiLabel.text = model.PierogiPerSecond > 0f
                    ? $"{model.PierogiPerSecond:0.0} /s"
                    : "not selling";
            }

            if (toolLabel != null) toolLabel.text = model.ToolName;
            if (toolQualityLabel != null) toolQualityLabel.text = model.ToolQuality.ToUpperInvariant();

            if (carryLabel != null) carryLabel.text = $"{model.CarryUnits} / {model.CarryCapacity}";

            if (carryFill != null)
            {
                carryFill.style.width = Length.Percent(model.CarryFraction * 100f);
            }

            bool hasPrompt = !string.IsNullOrEmpty(model.Prompt);

            if (promptRoot != null)
            {
                promptRoot.style.display = hasPrompt ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (promptActionLabel != null) promptActionLabel.text = model.Prompt;
            if (promptToolLabel != null) promptToolLabel.text = model.ToolName;

            if (promptFill != null)
            {
                promptFill.style.width = Length.Percent(model.HoldProgress01 * 100f);
                promptFill.style.display = model.HoldProgress01 > 0.001f
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].EnableInClassList("star--on", i < model.Stars);
            }
        }

        private void ApplyBlueprint()
        {
            if (root == null) return;

            root.EnableInClassList("hud--blueprint", blueprintMode);
            if (blueprintTag != null)
            {
                blueprintTag.style.display = blueprintMode ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static string QualityWord(ToolDefinition tool)
        {
            if (tool == null) return string.Empty;
            if (tool.powerTool) return "powered";

            if (tool.qualityMultiplier >= 0.9f) return "clean";
            if (tool.qualityMultiplier >= 0.7f) return "fair";
            return "rough";
        }
    }
}

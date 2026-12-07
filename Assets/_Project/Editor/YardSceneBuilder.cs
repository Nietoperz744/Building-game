using System.Collections.Generic;
using System.IO;
using BuildingGame.Building;
using BuildingGame.Cinematics;
using BuildingGame.Core;
using BuildingGame.Economy;
using BuildingGame.Electrical;
using BuildingGame.Field;
using BuildingGame.Player;
using BuildingGame.Tools;
using BuildingGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuildingGame.Editor
{
    /// <summary>
    /// Builds the greybox yard so there is a playable map without hand-placing
    /// a hundred objects. This is a generator, not a live editor: running it
    /// again replaces the scene, so hand-made edits belong in a copy.
    ///
    /// Menu: Building Game -> Create Greybox Yard Scene
    /// </summary>
    public static class YardSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Yard.unity";
        private const string MaterialFolder = "Assets/_Project/Materials";
        private const string ToolPath = "Assets/_Project/Settings/Tool_HandSaw.asset";
        private const string ScrewdriverPath = "Assets/_Project/Settings/Tool_Screwdriver.asset";
        private const string MultimeterPath = "Assets/_Project/Settings/Tool_Multimeter.asset";
        private const string CableReelPath = "Assets/_Project/Settings/Tool_CableReel.asset";
        private const string HudUxmlPath = "Assets/_Project/UI/Hud/Hud.uxml";
        private const string CinematicUxmlPath = "Assets/_Project/UI/Cinematic/Cinematic.uxml";
        private const string PanelSettingsPath = "Assets/_Project/UI/Hud/HudPanelSettings.asset";

        [MenuItem("Building Game/Create Greybox Yard Scene")]
        public static void CreateYardScene()
        {
            bool exists = File.Exists(ScenePath);
            if (exists && !EditorUtility.DisplayDialog(
                    "Replace the yard scene?",
                    ScenePath + " already exists.\n\nReplacing it throws away anything you placed by hand.",
                    "Replace", "Cancel"))
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateSun();
            ApplyEnvironment();

            var yard = new GameObject("Yard").transform;
            CreateGround(yard);
            CreateFence(yard);
            var cabin = CreateCabinBlockout(yard);
            CreateWiringDemo(yard, cabin);

            CreatePatch(yard, "patch-01", new Vector3(-7f, 0f, -4f), 1, 40f, "branches", 12);
            CreatePatch(yard, "patch-02", new Vector3(7f, 0f, -4f), 2, 60f, "wood", 8);
            CreatePatch(yard, "patch-03", new Vector3(-7f, 0f, 6f), 3, 80f, "stone", 6);

            var player = CreatePlayer();
            var systems = CreateGameSystems();
            var hud = CreateHud(systems, player);
            CreateCinematic(player, hud);

            EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);

            Selection.activeGameObject = player;
            Debug.Log($"Greybox yard written to {ScenePath}. Press Play to walk around.");
        }

        [MenuItem("Building Game/Open Greybox Yard Scene")]
        public static void OpenYardScene()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("No yard scene yet",
                    "Run Building Game -> Create Greybox Yard Scene first.", "OK");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        // ------------------------------------------------------------------

        private static void CreateSun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.95f;
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.shadows = LightShadows.Soft;
            sun.transform.SetPositionAndRotation(new Vector3(0f, 12f, 0f), Quaternion.Euler(48f, -35f, 0f));
        }

        /// <summary>
        /// A little distance haze and a three-colour ambient. Without it the
        /// flat-lit greybox reads as a test scene no matter how it plays.
        /// </summary>
        private static void ApplyEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0065f;
            RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.80f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.46f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.22f, 0.18f);
        }

        private static void CreateGround(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            Paint(ground, Mat("Grass", new Color(0.30f, 0.36f, 0.26f)));
        }

        private static void CreateFence(Transform parent)
        {
            var fence = new GameObject("Fence");
            fence.transform.SetParent(parent, false);

            var material = Mat("Fence", new Color(0.42f, 0.34f, 0.24f));

            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? 1f : -1f;

                var alongX = GameObject.CreatePrimitive(PrimitiveType.Cube);
                alongX.name = "Fence_X" + (sign > 0f ? "_North" : "_South");
                alongX.transform.SetParent(fence.transform, false);
                alongX.transform.position = new Vector3(0f, 1f, 15f * sign);
                alongX.transform.localScale = new Vector3(30f, 2f, 0.3f);
                Paint(alongX, material);

                var alongZ = GameObject.CreatePrimitive(PrimitiveType.Cube);
                alongZ.name = "Fence_Z" + (sign > 0f ? "_East" : "_West");
                alongZ.transform.SetParent(fence.transform, false);
                alongZ.transform.position = new Vector3(15f * sign, 1f, 0f);
                alongZ.transform.localScale = new Vector3(0.3f, 2f, 30f);
                Paint(alongZ, material);
            }
        }

        private static GameObject CreateCabinBlockout(Transform parent)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Cabin_Blockout";
            body.transform.SetParent(parent, false);
            body.transform.position = new Vector3(0f, 1.6f, -10f);
            body.transform.localScale = new Vector3(8f, 3.2f, 7f);
            Paint(body, Mat("Cabin", new Color(0.55f, 0.50f, 0.44f)));

            // The cabin is one buildable section, so the demo wiring has a layer to fill.
            var section = body.AddComponent<BuildSection>();
            section.Configure("cabin-01", 56f, 3);

            return body;
        }

        private static void CreatePatch(Transform parent, string id, Vector3 position,
            int overgrowthLevel, float requiredWork, string dropId, int dropAmount)
        {
            var patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = "Patch_" + id;
            patch.transform.SetParent(parent, false);
            patch.transform.position = position + Vector3.up * 0.05f;
            patch.transform.localScale = new Vector3(4.5f, 0.1f, 4.5f);
            Paint(patch, Mat("Overgrowth", new Color(0.24f, 0.30f, 0.18f)));

            var clearable = patch.AddComponent<ClearablePatch>();
            var so = new SerializedObject(clearable);
            so.FindProperty("patchId").stringValue = id;
            so.FindProperty("overgrowthLevel").intValue = overgrowthLevel;
            so.FindProperty("requiredWork").floatValue = requiredWork;

            var drops = so.FindProperty("drops");
            drops.arraySize = 1;
            var drop = drops.GetArrayElementAtIndex(0);
            drop.FindPropertyRelative("materialId").stringValue = dropId;
            drop.FindPropertyRelative("amount").intValue = dropAmount;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.1f, 8f);
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 50f;
            controller.stepOffset = 0.35f;

            var cameraObject = new GameObject("PlayerCamera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            cameraObject.tag = "MainCamera";

            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 500f;
            camera.fieldOfView = GameConstants.FieldOfView;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<FirstPersonCameraRig>();

            player.AddComponent<MaterialInventory>();
            player.AddComponent<CableSpool>();
            player.AddComponent<FirstPersonMotor>();
            player.AddComponent<FirstPersonLook>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<ToolBelt>();
            player.AddComponent<InputSystemPlayerInput>();
            player.AddComponent<PlayerInputDriver>();

            EnsureStarterTools();

            var belt = player.GetComponent<ToolBelt>();
            if (belt != null)
            {
                belt.Configure(new[]
                {
                    GetOrCreateHandSaw(),
                    AssetDatabase.LoadAssetAtPath<ToolDefinition>(ScrewdriverPath),
                    AssetDatabase.LoadAssetAtPath<ToolDefinition>(CableReelPath),
                    AssetDatabase.LoadAssetAtPath<ToolDefinition>(MultimeterPath),
                });
            }

            var interactor = player.GetComponent<PlayerInteractor>();
            var so = new SerializedObject(interactor);
            so.FindProperty("heldTool").objectReferenceValue = GetOrCreateHandSaw();
            so.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static GameObject CreateGameSystems()
        {
            var systems = new GameObject("Game");
            var economy = systems.AddComponent<EconomyManager>();

            // A little working capital on top of the mandatory loan, so the first
            // month of a test session is not immediately bankrupt.
            var so = new SerializedObject(economy);
            var cash = so.FindProperty("cash");
            if (cash != null) cash.floatValue = 2000f;
            so.ApplyModifiedPropertiesWithoutUndo();

            return systems;
        }

        /// <summary>
        /// A working wiring example on the cabin: one panel, one breaker slot,
        /// one socket and the run between them. Enough to pull cable, land cores,
        /// screw the plate and test it with the multimeter.
        /// </summary>
        private static void CreateWiringDemo(Transform parent, GameObject cabin)
        {
            var section = cabin != null ? cabin.GetComponent<BuildSection>() : null;

            var panelObject = new GameObject("BreakerPanel_Main");
            panelObject.transform.SetParent(parent, false);
            panelObject.transform.position = new Vector3(-2.4f, 1.7f, -6.4f);
            panelObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var panelBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panelBody.name = "PanelBody";
            panelBody.transform.SetParent(panelObject.transform, false);
            panelBody.transform.localScale = new Vector3(0.5f, 0.65f, 0.12f);
            Paint(panelBody, Mat("PanelSteel", new Color(0.62f, 0.62f, 0.60f)));

            var panel = panelObject.AddComponent<BreakerPanel>();
            panel.SetSupply(GameConstants.SupplyKwTierOne, 6);

            var slot = CreateFixture(panelObject.transform, "panel-slot-01", FixtureKind.PanelSlot, Vector3.zero);
            var socket = CreateFixture(parent, "socket-01", FixtureKind.Socket, new Vector3(0.9f, 1.15f, -6.38f));

            var runObject = new GameObject("CableRun_Room01");
            runObject.transform.SetParent(parent, false);
            // CableRun first: CableRunRenderer requires it, and a [DisallowMultipleComponent]
            // script cannot be added twice.
            var run = runObject.AddComponent<CableRun>();
            runObject.AddComponent<CableRunRenderer>();
            run.SetEnds(panelObject.transform, socket.transform);

            var circuitObject = new GameObject("Circuit_Room01");
            circuitObject.transform.SetParent(parent, false);
            var circuit = circuitObject.AddComponent<ElectricalCircuit>();
            circuit.Configure("room-01", CircuitKind.Room, section, panel, run, new[] { slot, socket });

            var job = circuitObject.AddComponent<WiringJob>();
            job.Bind(section, circuit);
        }

        private static WiringFixture CreateFixture(Transform parent, string id, FixtureKind kind, Vector3 position)
        {
            var fixtureObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fixtureObject.name = "Fixture_" + id;

            if (parent != null)
            {
                fixtureObject.transform.SetParent(parent, false);
                fixtureObject.transform.localPosition = position;
            }
            else
            {
                fixtureObject.transform.position = position;
            }

            float size = kind == FixtureKind.PanelSlot ? 0.09f : 0.12f;
            fixtureObject.transform.localScale = new Vector3(size, size, 0.04f);
            Paint(fixtureObject, Mat("FixtureWhite", new Color(0.90f, 0.88f, 0.84f)));

            var fixture = fixtureObject.AddComponent<WiringFixture>();
            fixture.Configure(id, kind);
            return fixture;
        }

        /// <summary>
        /// Adds the HUD. Wrapped in a try/catch on purpose: a missing UI package
        /// or theme must never stop the greybox scene from being generated.
        /// </summary>
        private static UIDocument CreateHud(GameObject systems, GameObject player)
        {
            try
            {
                var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudUxmlPath);
                if (uxml == null)
                {
                    Debug.LogWarning("HUD: " + HudUxmlPath + " was not found, skipping the HUD.");
                    return null;
                }

                var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
                if (settings == null)
                {
                    EnsureFolder("Assets/_Project/UI/Hud");

                    settings = ScriptableObject.CreateInstance<PanelSettings>();
                    settings.name = "HudPanelSettings";
                    settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                    settings.referenceResolution = new Vector2Int(1920, 1080);
                    settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                    settings.match = 0.5f;
                    settings.themeStyleSheet = FindDefaultRuntimeTheme();
                    AssetDatabase.CreateAsset(settings, PanelSettingsPath);
                }

                if (settings.themeStyleSheet == null) settings.themeStyleSheet = FindDefaultRuntimeTheme();

                var hudObject = new GameObject("HUD");
                var document = hudObject.AddComponent<UIDocument>();
                document.panelSettings = settings;
                document.visualTreeAsset = uxml;

                hudObject.AddComponent<PaperGrid>();

                var controller = hudObject.AddComponent<HudController>();
                controller.Bind(
                    systems != null ? systems.GetComponent<EconomyManager>() : null,
                    player != null ? player.GetComponent<PlayerInteractor>() : null,
                    player != null ? player.GetComponent<MaterialInventory>() : null);

                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(settings);
                return document;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("HUD could not be created: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// The opening shot sequence. It owns its own UIDocument so the letterbox
        /// can sit over the HUD, and it hides the HUD while it plays.
        /// </summary>
        private static void CreateCinematic(GameObject player, UIDocument hud)
        {
            try
            {
                var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(CinematicUxmlPath);
                if (uxml == null)
                {
                    Debug.LogWarning("Cinematic: " + CinematicUxmlPath + " was not found, skipping the intro.");
                    return;
                }

                var cineObject = new GameObject("Cinematic");
                var document = cineObject.AddComponent<UIDocument>();
                document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
                document.visualTreeAsset = uxml;

                var overlay = cineObject.AddComponent<CinematicOverlay>();
                var cinematic = cineObject.AddComponent<OpeningCinematic>();

                var camera = player != null ? player.GetComponentInChildren<Camera>(true) : null;
                cinematic.Configure(camera,
                    player != null ? player.GetComponent<PlayerInputDriver>() : null,
                    hud, overlay);

                EditorUtility.SetDirty(overlay);
                EditorUtility.SetDirty(cinematic);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Cinematic could not be created: " + exception.Message);
            }
        }

        /// <summary>The runtime theme ships with the UI package, so find it instead of hard-coding a path.</summary>
        private static ThemeStyleSheet FindDefaultRuntimeTheme()
        {
            var guids = AssetDatabase.FindAssets("DefaultRuntimeTheme t:ThemeStyleSheet");
            if (guids == null || guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        // ------------------------------------------------------------------

        private static ToolDefinition GetOrCreateTool(string path, string displayName, ToolKind kind,
            float workRate, float qualityMultiplier = 1f, bool powerTool = false,
            float actionInterval = GameConstants.WorkSwingSeconds)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ToolDefinition>(path);
            if (existing != null)
            {
                // Keep assets made by an earlier run in step with the tuning here.
                existing.actionInterval = actionInterval;
                existing.powerTool = powerTool;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            EnsureFolder("Assets/_Project/Settings");

            var tool = ScriptableObject.CreateInstance<ToolDefinition>();
            tool.displayName = displayName;
            tool.kind = kind;
            tool.tier = 0;
            tool.workRate = workRate;
            tool.qualityMultiplier = qualityMultiplier;
            tool.powerTool = powerTool;
            tool.actionInterval = actionInterval;
            AssetDatabase.CreateAsset(tool, path);
            AssetDatabase.SaveAssets();
            return tool;
        }

        private static void EnsureStarterTools()
        {
            GetOrCreateTool(ScrewdriverPath, "Screwdriver", ToolKind.Screwdriver, 1f,
                1f, false, 0.85f);
            GetOrCreateTool(MultimeterPath, "Multimeter", ToolKind.Multimeter, 0f,
                1f, false, 0.4f);
            GetOrCreateTool(CableReelPath, "Cable Reel", ToolKind.CableReel, 2f,
                1f, false, 1.4f);
        }

        private static ToolDefinition GetOrCreateHandSaw()
        {
            return GetOrCreateTool(ToolPath, "Hand Saw", ToolKind.HandSaw, 2.5f);
        }

        private static Material Mat(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            var material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);

            EnsureFolder(MaterialFolder);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Paint(GameObject target, Material material)
        {
            if (material == null) return;

            var renderer = target.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;

            // Appended, never inserted: the main menu owns index 0.
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}

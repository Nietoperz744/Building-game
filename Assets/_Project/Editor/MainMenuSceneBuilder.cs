using System.Collections.Generic;
using System.IO;
using BuildingGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuildingGame.Editor
{
    /// <summary>
    /// Builds the title scene: a dim diorama of the plot behind the menu card,
    /// and the MainMenuController that starts the game.
    ///
    /// Menu: Building Game -> Create Main Menu Scene, or
    /// Building Game -> Build Game Scenes to rebuild the yard and the menu.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string YardScenePath = "Assets/_Project/Scenes/Yard.unity";
        private const string UxmlPath = "Assets/_Project/UI/Menu/MainMenu.uxml";
        private const string PanelSettingsPath = "Assets/_Project/UI/Hud/HudPanelSettings.asset";
        private const string MaterialFolder = "Assets/_Project/Materials";

        [MenuItem("Building Game/Create Main Menu Scene")]
        public static void CreateMenuScene()
        {
            bool exists = File.Exists(ScenePath);
            if (exists && !EditorUtility.DisplayDialog(
                    "Replace the main menu scene?",
                    ScenePath + " already exists.\n\nReplacing it throws away any hand edits.",
                    "Replace", "Cancel"))
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateSun();
            ApplyEnvironment();
            CreateBackdrop();

            var menuObject = new GameObject("MainMenu");
            var document = menuObject.AddComponent<UIDocument>();

            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.name = "HudPanelSettings";
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.referenceResolution = new Vector2Int(1920, 1080);
                settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                settings.match = 0.5f;
                settings.themeStyleSheet = FindDefaultRuntimeTheme();
                EnsureFolder("Assets/_Project/UI/Hud");
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            if (settings.themeStyleSheet == null) settings.themeStyleSheet = FindDefaultRuntimeTheme();
            document.panelSettings = settings;

            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (uxml == null)
            {
                Debug.LogWarning("Main menu: " + UxmlPath + " was not found, the menu will be empty.");
            }
            else
            {
                document.visualTreeAsset = uxml;
            }

            menuObject.AddComponent<PaperGrid>();
            menuObject.AddComponent<MainMenuController>();

            EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes(ScenePath);

            Debug.Log($"Main menu written to {ScenePath}. Press Play to see the title screen.");
        }

        [MenuItem("Building Game/Build Game Scenes")]
        public static void BuildGameScenes()
        {
            YardSceneBuilder.CreateYardScene();
            CreateMenuScene();
        }

        // ------------------------------------------------------------------

        private static void CreateBackdrop()
        {
            var yard = new GameObject("TitleDiorama").transform;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(yard, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            Paint(ground, Mat("Grass", new Color(0.30f, 0.36f, 0.26f)));

            var fence = new GameObject("Fence").transform;
            fence.SetParent(yard, false);
            var fenceMaterial = Mat("Fence", new Color(0.42f, 0.34f, 0.24f));

            for (int side = 0; side < 4; side++)
            {
                float sign = side % 2 == 0 ? 1f : -1f;
                bool alongX = side < 2;

                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "Fence_" + side;
                rail.transform.SetParent(fence, false);
                rail.transform.position = alongX
                    ? new Vector3(0f, 1f, 15f * sign)
                    : new Vector3(15f * sign, 1f, 0f);
                rail.transform.localScale = alongX
                    ? new Vector3(30f, 2f, 0.3f)
                    : new Vector3(0.3f, 2f, 30f);
                Paint(rail, fenceMaterial);
            }

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin_Blockout";
            cabin.transform.SetParent(yard, false);
            cabin.transform.position = new Vector3(0f, 1.6f, -6f);
            cabin.transform.localScale = new Vector3(8f, 3.2f, 7f);
            Paint(cabin, Mat("Cabin", new Color(0.55f, 0.50f, 0.44f)));

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Cabin_Roof";
            roof.transform.SetParent(yard, false);
            roof.transform.position = new Vector3(0f, 3.6f, -6f);
            roof.transform.localScale = new Vector3(9f, 0.4f, 8f);
            Paint(roof, Mat("Roof", new Color(0.33f, 0.28f, 0.24f)));

            CreatePatch(yard, new Vector3(-5.2f, 0.05f, 1.5f), 1);
            CreatePatch(yard, new Vector3(4.4f, 0.05f, 2.6f), 2);
            CreatePatch(yard, new Vector3(-2.8f, 0.05f, 7.2f), 3);

            CreateTree(yard, new Vector3(-9.5f, 0f, -9f), 5.4f);
            CreateTree(yard, new Vector3(9.5f, 0f, -10f), 6.2f);
            CreateTree(yard, new Vector3(-12f, 0f, 2f), 4.6f);
            CreateTree(yard, new Vector3(11.5f, 0f, 5f), 5f);
            CreateTree(yard, new Vector3(-10f, 0f, 11f), 6.6f);

            var cameraObject = new GameObject("MenuCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(12.5f, 6.2f, 13f);
            cameraObject.transform.LookAt(new Vector3(-0.5f, 1.6f, -1.5f));

            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.70f, 0.76f, 0.78f);
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreatePatch(Transform parent, Vector3 position, int seed)
        {
            var patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = "Patch_" + seed;
            patch.transform.SetParent(parent, false);
            patch.transform.position = position;
            patch.transform.localScale = new Vector3(4.5f, 0.1f, 4.5f);
            Paint(patch, Mat("Overgrowth", new Color(0.24f, 0.30f, 0.18f)));

            var debrisMaterial = Mat("Debris", new Color(0.38f, 0.33f, 0.26f));
            for (int i = 0; i < 3; i++)
            {
                float angle = seed * 1.7f + i * 2.1f;
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Debris_" + seed + "_" + i;
                piece.transform.SetParent(patch.transform, false);
                piece.transform.position = position + new Vector3(
                    Mathf.Cos(angle) * 0.9f,
                    0.18f,
                    Mathf.Sin(angle) * 0.9f);
                piece.transform.localScale = new Vector3(0.35f, 0.35f, 0.28f);
                piece.transform.rotation = Quaternion.Euler(0f, angle * 40f, 12f);
                Paint(piece, debrisMaterial);
            }
        }

        private static void CreateTree(Transform parent, Vector3 position, float height)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Tree_Trunk";
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = position + Vector3.up * (height * 0.22f);
            trunk.transform.localScale = new Vector3(0.32f, height * 0.22f, 0.32f);
            Paint(trunk, Mat("Bark", new Color(0.31f, 0.24f, 0.18f)));

            var foliage = Mat("Pine", new Color(0.18f, 0.26f, 0.19f));

            var lower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lower.name = "Tree_Lower";
            lower.transform.SetParent(parent, false);
            lower.transform.position = position + Vector3.up * (height * 0.55f);
            lower.transform.localScale = Vector3.one * (height * 0.42f);
            Paint(lower, foliage);

            var upper = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            upper.name = "Tree_Upper";
            upper.transform.SetParent(parent, false);
            upper.transform.position = position + Vector3.up * (height * 0.82f);
            upper.transform.localScale = Vector3.one * (height * 0.28f);
            Paint(upper, foliage);
        }

        private static void CreateSun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.95f;
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.shadows = LightShadows.Soft;
            sun.transform.SetPositionAndRotation(new Vector3(0f, 12f, 0f), Quaternion.Euler(48f, -35f, 0f));
        }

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

        // ------------------------------------------------------------------

        /// <summary>
        /// The menu must be scene 0 or the game boots straight into the yard.
        /// Keeps every other scene after it, in its existing order.
        /// </summary>
        private static void SetBuildScenes(string menuPath)
        {
            var scenes = new List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(menuPath, true));

            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == menuPath) continue;
                scenes.Add(scene);
            }

            if (File.Exists(YardScenePath) && !scenes.Exists(s => s.path == YardScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(YardScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static ThemeStyleSheet FindDefaultRuntimeTheme()
        {
            var guids = AssetDatabase.FindAssets("DefaultRuntimeTheme t:ThemeStyleSheet");
            if (guids == null || guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]));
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}

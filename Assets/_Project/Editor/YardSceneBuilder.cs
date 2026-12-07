using System.Collections.Generic;
using System.IO;
using BuildingGame.Field;
using BuildingGame.Player;
using BuildingGame.Tools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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

            var yard = new GameObject("Yard").transform;
            CreateGround(yard);
            CreateFence(yard);
            CreateCabinBlockout(yard);

            CreatePatch(yard, "patch-01", new Vector3(-7f, 0f, -4f), 1, 40f, "branches", 12);
            CreatePatch(yard, "patch-02", new Vector3(7f, 0f, -4f), 2, 60f, "wood", 8);
            CreatePatch(yard, "patch-03", new Vector3(-7f, 0f, 6f), 3, 80f, "stone", 6);

            var player = CreatePlayer();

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
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.SetPositionAndRotation(new Vector3(0f, 12f, 0f), Quaternion.Euler(48f, -35f, 0f));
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

        private static void CreateCabinBlockout(Transform parent)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Cabin_Blockout";
            body.transform.SetParent(parent, false);
            body.transform.position = new Vector3(0f, 1.6f, -10f);
            body.transform.localScale = new Vector3(8f, 3.2f, 7f);
            Paint(body, Mat("Cabin", new Color(0.55f, 0.50f, 0.44f)));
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
            cameraObject.AddComponent<AudioListener>();

            player.AddComponent<MaterialInventory>();
            player.AddComponent<FirstPersonMotor>();
            player.AddComponent<FirstPersonLook>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<InputSystemPlayerInput>();
            player.AddComponent<PlayerInputDriver>();

            var interactor = player.GetComponent<PlayerInteractor>();
            var so = new SerializedObject(interactor);
            so.FindProperty("heldTool").objectReferenceValue = GetOrCreateHandSaw();
            so.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        // ------------------------------------------------------------------

        private static ToolDefinition GetOrCreateHandSaw()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ToolDefinition>(ToolPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project/Settings");

            var tool = ScriptableObject.CreateInstance<ToolDefinition>();
            tool.displayName = "Hand Saw";
            tool.kind = ToolKind.HandSaw;
            tool.tier = 0;
            tool.workRate = 2.5f;
            tool.qualityMultiplier = 1f;
            AssetDatabase.CreateAsset(tool, ToolPath);
            AssetDatabase.SaveAssets();
            return tool;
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

            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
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

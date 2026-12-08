using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuildingGame.Editor
{
    /// <summary>
    /// Pressing Play in the editor starts whatever scene is open, which is why
    /// it could drop straight into the yard. This points the editor's play-mode
    /// start scene at the title screen, so Play always opens the menu no matter
    /// which scene tab has focus.
    ///
    /// Toggle: Building Game -> Play From Main Menu.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeStartup
    {
        private const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string MenuItemPath = "Building Game/Play From Main Menu";
        private const string PreferenceKey = "bg.playFromMainMenu";

        static PlayModeStartup()
        {
            // Assets and the scene manager are not reliably ready inside the
            // static constructor; one deferred call is enough.
            EditorApplication.delayCall += Apply;
        }

        private static void Apply()
        {
            bool useMenu = EditorPrefs.GetBool(PreferenceKey, true);
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);

            if (!useMenu)
            {
                if (EditorSceneManager.playModeStartScene == menu) EditorSceneManager.playModeStartScene = null;
                return;
            }

            if (menu == null)
            {
                Debug.LogWarning("Building Game: no main menu scene at " + MenuScenePath +
                                 ". Run Building Game -> Build Game Scenes.");
                return;
            }

            if (EditorSceneManager.playModeStartScene != menu)
            {
                EditorSceneManager.playModeStartScene = menu;
            }
        }

        [MenuItem(MenuItemPath, false, 20)]
        private static void TogglePlayFromMenu()
        {
            bool enabled = EditorPrefs.GetBool(PreferenceKey, true);
            EditorPrefs.SetBool(PreferenceKey, !enabled);
            Apply();
        }

        [MenuItem(MenuItemPath, true)]
        private static bool TogglePlayFromMenuValidate()
        {
            Menu.SetChecked(MenuItemPath, EditorPrefs.GetBool(PreferenceKey, true));
            return true;
        }
    }
}

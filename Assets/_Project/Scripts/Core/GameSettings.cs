using UnityEngine;

namespace BuildingGame.Core
{
    /// <summary>
    /// The preferences the title screen owns: look sensitivity, inverted
    /// vertical look and head bob. They live in PlayerPrefs for now and are
    /// read when the player spawns, so a menu change applies to the next load.
    /// One place, so a real save file can take over without touching the menu
    /// or the player scripts.
    /// </summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "bg.look.sensitivity";
        private const string InvertKey = "bg.look.invertY";
        private const string HeadBobKey = "bg.camera.headBob";

        private static bool loaded;
        private static float sensitivity = GameConstants.LookSensitivityDefault;
        private static bool invertY;
        private static bool headBob = true;

        public static float LookSensitivity
        {
            get
            {
                Load();
                return sensitivity;
            }
            set
            {
                Load();
                sensitivity = Mathf.Clamp(value,
                    GameConstants.LookSensitivityMin, GameConstants.LookSensitivityMax);
                PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
                PlayerPrefs.Save();
            }
        }

        public static bool InvertY
        {
            get
            {
                Load();
                return invertY;
            }
            set
            {
                Load();
                invertY = value;
                PlayerPrefs.SetInt(InvertKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool HeadBob
        {
            get
            {
                Load();
                return headBob;
            }
            set
            {
                Load();
                headBob = value;
                PlayerPrefs.SetInt(HeadBobKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;

            sensitivity = PlayerPrefs.GetFloat(SensitivityKey, GameConstants.LookSensitivityDefault);
            invertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            headBob = PlayerPrefs.GetInt(HeadBobKey, 1) == 1;
        }
    }
}

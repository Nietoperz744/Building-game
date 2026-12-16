using UnityEngine;

namespace BuildingGame.Core
{
    /// <summary>
    /// The preferences the title screen owns: look sensitivity, field of view,
    /// inverted vertical look and head bob. They live in PlayerPrefs for now and are
    /// read when the player spawns, so a menu change applies to the next load.
    /// One place, so a real save file can take over without touching the menu
    /// or the player scripts.
    /// </summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "bg.look.sensitivity";
        private const string InvertKey = "bg.look.invertY";
        private const string HeadBobKey = "bg.camera.headBob";
        private const string FieldOfViewKey = "bg.camera.fieldOfView";

        private static bool loaded;
        private static float sensitivity = GameConstants.LookSensitivityDefault;
        private static bool invertY;
        private static bool headBob = true;
        private static float fieldOfView = GameConstants.FieldOfView;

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

        public static float FieldOfView
        {
            get
            {
                Load();
                return fieldOfView;
            }
            set
            {
                Load();
                fieldOfView = Mathf.Clamp(value,
                    GameConstants.FieldOfViewMin, GameConstants.FieldOfViewMax);
                PlayerPrefs.SetFloat(FieldOfViewKey, fieldOfView);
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
            fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FieldOfViewKey, GameConstants.FieldOfView),
                GameConstants.FieldOfViewMin, GameConstants.FieldOfViewMax);
        }
    }
}

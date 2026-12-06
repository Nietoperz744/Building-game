using UnityEngine;

namespace BuildingGame.Cooking
{
    /// <summary>
    /// A pierogi recipe. Recipes unlock by *selling*, not by a level bar: the
    /// factory teaches itself (design doc 10.3).
    /// </summary>
    [CreateAssetMenu(menuName = "Building Game/Pierogi Recipe", fileName = "Pierogi_New")]
    public class PierogiRecipe : ScriptableObject
    {
        [Header("Identity")]
        public string recipeName = "Ruskie";

        [Tooltip("Display name for the menu, e.g. \"Pierogi ruskie\".")]
        public string displayName = "Pierogi ruskie";

        [Tooltip("2-3 ingredients, no more. Keeps the chain readable.")]
        public string[] ingredients = { "potato", "cheese", "onion", "dough" };

        [Header("Unlock")]
        [Tooltip("Career pierogi sold required before this recipe unlocks. 0 = from the start.")]
        public int unlockAtSold;

        [Header("Production")]
        public int pierogiPerBatch = 20;

        [Tooltip("Minutes of hand work per batch before any automation.")]
        public float handMinutesPerBatch = 3.5f;

        [Tooltip("Sale price per pierogi, before restaurant / wholesale margin.")]
        public float baseSalePrice = 2.4f;

        public bool IsUnlocked(int totalSold)
        {
            return totalSold >= unlockAtSold;
        }

        /// <summary>Hand-made pierogi per minute, used by the crafting station.</summary>
        public float HandRatePerMinute
        {
            get
            {
                if (handMinutesPerBatch <= 0f) return pierogiPerBatch;
                return pierogiPerBatch / handMinutesPerBatch;
            }
        }
    }
}

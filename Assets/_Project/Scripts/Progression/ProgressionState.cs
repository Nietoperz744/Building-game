using System.Collections.Generic;
using UnityEngine;
using BuildingGame.Contracts;
using BuildingGame.Core;
using BuildingGame.Cooking;
using BuildingGame.Tools;

namespace BuildingGame.Progression
{
    /// <summary>
    /// What the player has unlocked and how far into the career they are.
    /// Also the home of the rebirth maths: rebirth is a choice, never a wall
    /// (design doc section 11).
    /// </summary>
    public class ProgressionState : MonoBehaviour
    {
        [Header("Career")]
        [SerializeField] private int pierogiSoldTotal;
        [SerializeField] private int rebirthCount;
        [SerializeField] private SiteTier highestTierUnlocked = SiteTier.HolidayCabin;

        [Header("Unlocks")]
        [SerializeField] private List<ToolDefinition> unlockedTools = new List<ToolDefinition>();
        [SerializeField] private List<PierogiRecipe> unlockedRecipes = new List<PierogiRecipe>();

        public int PierogiSoldTotal => pierogiSoldTotal;
        public int RebirthCount => rebirthCount;
        public SiteTier HighestTierUnlocked => highestTierUnlocked;
        public IReadOnlyList<ToolDefinition> UnlockedTools => unlockedTools;
        public IReadOnlyList<PierogiRecipe> UnlockedRecipes => unlockedRecipes;

        // ------------------------------------------------------------------
        // Rebirth multipliers (design doc 11)
        // ------------------------------------------------------------------
        public float BuildSpeedMultiplier => 1f + GameConstants.RebirthBuildSpeedBonus * rebirthCount;

        public float MaterialYieldMultiplier => 1f + GameConstants.RebirthYieldBonus * rebirthCount;

        public float PierogiThroughputMultiplier => 1f + GameConstants.RebirthThroughputBonus * rebirthCount;

        /// <summary>Rushed work is less punishing after a rebirth: +5 quality points each.</summary>
        public int QualityFloor => GameConstants.RebirthQualityFloorBonus * rebirthCount;

        /// <summary>1M, 2M, 4M, 8M... each rebirth doubles the target.</summary>
        public int RebirthGoal => GameConstants.PierogiRebirthThreshold * (1 << rebirthCount);

        public bool CanRebirth => rebirthCount < GameConstants.MaxRebirths && pierogiSoldTotal >= RebirthGoal;

        /// <summary>Folds the rebirth quality floor into a raw 0..1 quality sample.</summary>
        public float ApplyQualityFloor(float rawQuality01)
        {
            return Mathf.Clamp01(rawQuality01 + QualityFloor / 100f);
        }

        public void RegisterPierogiSold(int amount)
        {
            if (amount <= 0) return;

            pierogiSoldTotal += amount;
        }

        public void UnlockTool(ToolDefinition tool)
        {
            if (tool == null || unlockedTools.Contains(tool)) return;
            unlockedTools.Add(tool);
        }

        public void UnlockTier(SiteTier tier)
        {
            if (tier <= highestTierUnlocked) return;
            highestTierUnlocked = tier;
        }

        public void UnlockRecipe(PierogiRecipe recipe)
        {
            if (recipe == null || unlockedRecipes.Contains(recipe)) return;
            if (!recipe.IsUnlocked(pierogiSoldTotal)) return;

            unlockedRecipes.Add(recipe);
        }

        /// <summary>
        /// Performs a rebirth: career counters reset, bonuses are kept and improved.
        /// Cash, plots and staff are the caller's job (they live in other systems).
        /// </summary>
        public bool TryRebirth()
        {
            if (!CanRebirth) return false;

            rebirthCount++;
            pierogiSoldTotal = 0;
            unlockedTools.Clear();
            unlockedRecipes.Clear();
            highestTierUnlocked = SiteTier.HolidayCabin;
            return true;
        }
    }
}

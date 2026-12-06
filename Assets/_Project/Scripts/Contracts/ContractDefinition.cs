using UnityEngine;

namespace BuildingGame.Contracts
{
    public enum SiteTier
    {
        HolidayCabin = 0,
        Guesthouse = 1,
        Hotel = 2,
        Resort = 3,
    }

    /// <summary>
    /// An investor contract: the limits the player designs inside. The contract
    /// never says *where* a room goes, only how much and how many (design doc 8.4).
    /// </summary>
    [CreateAssetMenu(menuName = "Building Game/Contract", fileName = "Contract_New")]
    public class ContractDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string contractName = "Holiday cabin";
        public SiteTier tier = SiteTier.HolidayCabin;

        [Tooltip("Optional soft requirement, e.g. \"rustic\", \"modern\".")]
        public string styleTag = string.Empty;

        [Header("Requirements")]
        public float minFloorArea = 40f;
        public float maxFloorArea = 80f;
        public int minRooms = 2;
        public int maxRooms = 4;
        public int minBathrooms = 1;

        [Tooltip("Stars the inspector has to award for a full reward.")]
        [Range(1, 5)]
        public int targetStars = 3;

        public float powerSupplyKw = 10f;

        [Header("Limits")]
        public float budget = 12000f;
        public int deadlineDays = 14;

        [Header("Reward")]
        public float reward = 4500f;
        public float rewardPerExtraStar = 600f;
        public float penaltyPerLateDay = 250f;

        [Header("Site")]
        [Tooltip("Clearable patches that must be cleared before building starts.")]
        public int patchesToClear = 3;

        public bool IsWithinArea(float floorArea)
        {
            return floorArea >= minFloorArea && floorArea <= maxFloorArea;
        }

        /// <summary>
        /// Payment for a finished contract. Placeholder arithmetic: bonuses for
        /// exceeding spec, penalties for being over budget or late.
        /// </summary>
        public float CalculatePayout(int achievedStars, float spent, int daysLate)
        {
            float payout = reward;
            payout += Mathf.Max(0, achievedStars - targetStars) * rewardPerExtraStar;
            payout -= Mathf.Max(0f, spent - budget);
            payout -= Mathf.Max(0, daysLate) * penaltyPerLateDay;
            return Mathf.Max(0f, payout);
        }
    }
}

using UnityEngine;
using BuildingGame.Building;

namespace BuildingGame.Economy
{
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3,
    }

    /// <summary>
    /// Money, the loan, the calendar and the heating bill.
    ///
    /// The heating bill is the cheapest "real consequence" in the game: it makes
    /// the insulation layer matter every single month, and it is computed from
    /// the actual built sections rather than a fake number.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        [Header("Money")]
        [SerializeField] private float cash;
        [SerializeField] private float loanBalance = 5000f;
        [SerializeField] private int monthsRemaining = 12;

        [Header("Clock")]
        [SerializeField] private int day = 1;
        [SerializeField] private Season season = Season.Spring;

        [Header("Reputation")]
        [Tooltip("0..100, feeds nightly rate and contract quality.")]
        [Range(0f, 100f)]
        [SerializeField] private float reputation = 50f;

        public float Cash => cash;
        public float LoanBalance => loanBalance;
        public int MonthsRemaining => monthsRemaining;
        public int Day => day;
        public Season CurrentSeason => season;
        public float Reputation => reputation;

        public float MonthlyInterest => loanBalance * Core.GameConstants.LoanAnnualInterestRate / 12f;

        public float MonthlyInstalment => monthsRemaining > 0 ? loanBalance / monthsRemaining : 0f;

        public void AddIncome(float amount)
        {
            if (amount <= 0f) return;
            cash += amount;
        }

        public bool TrySpend(float amount)
        {
            if (amount <= 0f) return true;
            if (cash < amount) return false;

            cash -= amount;
            return true;
        }

        public void AdjustReputation(float delta)
        {
            reputation = Mathf.Clamp(reputation + delta, 0f, 100f);
        }

        // ------------------------------------------------------------------
        // Heating (design doc 8.3)
        // ------------------------------------------------------------------

        public static float SeasonHeatingFactor(Season current)
        {
            switch (current)
            {
                case Season.Summer: return 0.15f;
                case Season.Autumn: return 1.2f;
                case Season.Winter: return 1.8f;
                default: return 1.0f;
            }
        }

        /// <summary>
        /// Monthly heating cost for the given sections, from their insulation
        /// quality. Perfect insulation costs almost nothing, none costs the most.
        /// </summary>
        public float CalculateHeatingBill(System.Collections.Generic.IReadOnlyList<BuildSection> sections)
        {
            if (sections == null) return 0f;

            float total = 0f;
            for (int i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                if (section == null) continue;

                float insulation = Mathf.Clamp01(section.LayerQuality01(BuildLayer.Insulation));
                total += section.FloorArea
                         * (1f - insulation)
                         * SeasonHeatingFactor(season)
                         * Core.GameConstants.HeatingRatePerSquareMeter;
            }

            return total;
        }

        // ------------------------------------------------------------------
        // Calendar
        // ------------------------------------------------------------------

        /// <summary>
        /// Advances one day, rolls the season, and returns true on a season change
        /// so the caller can run month-end / season-end logic.
        /// </summary>
        public bool AdvanceDay()
        {
            day++;
            if (day <= Core.GameConstants.DaysPerSeason) return false;

            day = 1;
            season = (Season)(((int)season + 1) % Core.GameConstants.SeasonsPerYear);
            return true;
        }

        /// <summary>
        /// Applies one month of costs. Call at month end with the player's built
        /// sections. Returns the net amount that was applied.
        /// </summary>
        public float ApplyMonthlyCosts(System.Collections.Generic.IReadOnlyList<BuildSection> sections, float income)
        {
            float heating = CalculateHeatingBill(sections);
            float interest = MonthlyInterest;
            float instalment = MonthlyInstalment;

            float net = income - heating - interest - instalment;
            cash += net;

            if (monthsRemaining > 0)
            {
                loanBalance = Mathf.Max(0f, loanBalance - instalment);
                monthsRemaining--;
            }

            return net;
        }

        /// <summary>Price a room per night from the property's star rating and reputation.</summary>
        public float NightlyRate(int stars)
        {
            float baseRate = 20f + 20f * Mathf.Clamp(stars, 1, 5);
            float reputationMultiplier = Mathf.Lerp(0.8f, 1.4f, reputation / 100f);
            return baseRate * reputationMultiplier;
        }
    }
}

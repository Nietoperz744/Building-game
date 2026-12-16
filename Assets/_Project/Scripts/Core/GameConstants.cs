namespace BuildingGame.Core
{
    /// <summary>
    /// Every tunable number in the game. Nothing is allowed to be magic-numbered
    /// inline; if a value is a design decision, it belongs here so we can playtest
    /// by editing one file.
    /// </summary>
    public static class GameConstants
    {
        // ------------------------------------------------------------------
        // Time
        // ------------------------------------------------------------------
        /// <summary>Real minutes per in-game day at default pace.</summary>
        public const int RealMinutesPerDay = 12;

        /// <summary>Days in each season (Spring, Summer, Autumn, Winter).</summary>
        public const int DaysPerSeason = 7;

        public const int SeasonsPerYear = 4;

        /// <summary>Work applied by one interaction ("hold to work" tick).</summary>
        public const float WorkSwingSeconds = 0.5f;

        // ------------------------------------------------------------------
        // Starting economy: the loan is mandatory, it is the opening pressure.
        // ------------------------------------------------------------------
        public const float StartingLoan = 5000f;
        public const float LoanAnnualInterestRate = 0.04f;
        public const int LoanRepaymentMonths = 12;

        /// <summary>Heating cost per m2 per month at zero insulation.</summary>
        public const float HeatingRatePerSquareMeter = 0.9f;

        // ------------------------------------------------------------------
        // Power (section 8.1 of the design doc)
        // ------------------------------------------------------------------
        public const float PowerRoomDrawKw = 1.2f;
        public const float PowerBathroomDrawKw = 1.5f;
        public const float PowerKitchenDrawKw = 6f;
        public const float PowerRestaurantDrawKw = 12f;
        public const float PowerElevatorDrawKw = 8f;
        public const float PowerLaundryDrawKw = 5f;
        public const float PowerPoolPumpDrawKw = 9f;

        // ------------------------------------------------------------------
        // Rating (section 8.2)
        // ------------------------------------------------------------------
        /// <summary>Rooms per bathroom required to reach a given star rating.</summary>
        public const float BathroomsPerRoomForThreeStars = 1f / 3f;
        public const float BathroomsPerRoomForFourStars = 1f / 2f;
        public const float BathroomsPerRoomForFiveStars = 1f / 1.5f;

        // ------------------------------------------------------------------
        // Pierogi / rebirth (sections 10.6 and 11)
        // ------------------------------------------------------------------
        public const int PierogiRebirthThreshold = 1_000_000;
        public const int MaxRebirths = 5;

        public const float RebirthBuildSpeedBonus = 0.10f;
        public const float RebirthYieldBonus = 0.10f;
        public const float RebirthThroughputBonus = 0.15f;
        public const int RebirthQualityFloorBonus = 5;

        // ------------------------------------------------------------------
        // Player movement (defaults; every value is also exposed on the component)
        // ------------------------------------------------------------------
        public const float WalkSpeed = 4.4f;
        public const float SprintSpeed = 7f;
        public const float GroundAcceleration = 42f;
        public const float GroundDeceleration = 38f;

        /// <summary>Air acceleration only steers; it never brakes, so jumps keep momentum.</summary>
        public const float AirAcceleration = 14f;

        /// <summary>Legacy factor kept for tuning comparisons; the motor uses AirAcceleration.</summary>
        public const float AirControlFactor = 0.3f;

        public const float Gravity = -24f;
        public const float MaxFallSpeed = 40f;
        public const float JumpHeight = 1.15f;
        public const float CoyoteTime = 0.12f;
        public const float JumpBufferTime = 0.12f;

        /// <summary>Ceiling on the visual offset used to smooth a stair step up.</summary>
        public const float StepSmoothingMaxStep = 0.5f;

        /// <summary>How fast the smoothed step offset returns to zero.</summary>
        public const float StepSmoothingRate = 12f;

        // ------------------------------------------------------------------
        // Look (design doc 12.2)
        //
        // Mouse movement arrives as a count, not as the gap between two frames.
        // 0.042 degrees per count is roughly one 180-degree turn per 21 cm of
        // mouse travel at 800 counts per inch; the old 2.2 per *pixel* turned
        // 180 degrees in about 8 cm. Sensitivity is a multiplier on top of this.
        // ------------------------------------------------------------------
        public const float LookDegreesPerCount = 0.042f;
        public const float LookSensitivityDefault = 1f;
        public const float LookSensitivityMin = 0.1f;
        public const float LookSensitivityMax = 4f;

        /// <summary>Sub-frame smoothing of the look delta; 0 is raw.</summary>
        public const float LookSmoothingSeconds = 0.03f;
        public const float MaxPitchAngle = 85f;

        // ------------------------------------------------------------------
        // Camera feel
        // ------------------------------------------------------------------
        public const float FieldOfView = 72f;
        public const float FieldOfViewMin = 60f;
        public const float FieldOfViewMax = 100f;
        public const float FieldOfViewStep = 2f;
        public const float SprintFieldOfView = 78f;
        public const float FieldOfViewLerpSeconds = 0.18f;
        public const float HeadBobAmplitude = 0.018f;
        public const float HeadBobFrequency = 9.5f;
        public const float HeadBobSideScale = 0.55f;
        public const float LandingDipScale = 0.012f;

        // ------------------------------------------------------------------
        // Wiring (design doc 12.4) - the identity mechanic
        // ------------------------------------------------------------------
        /// <summary>Screws per fixture. A three-socket room is ~18 screws in total.</summary>
        public const int ScrewsPerSocket = 2;
        public const int ScrewsPerSwitch = 2;
        public const int ScrewsPerLamp = 2;
        public const int ScrewsPerPanelSlot = 2;
        public const int ScrewsPerJunction = 2;

        /// <summary>Screws at the panel end of a run.</summary>
        public const int ScrewsPerTermination = 4;

        /// <summary>A run is measured, then this much is added for waste per cut.</summary>
        public const float CableWasteFactor = 1.06f;

        /// <summary>Cable on the reel the player starts with, in metres.</summary>
        public const float CableSpoolCapacityMetres = 100f;

        /// <summary>
        /// Below this work quality a landed core may be on the wrong terminal.
        /// Deterministic on purpose: same tool, same result, so bugs reproduce.
        /// </summary>
        public const float WireFaultQualityThreshold = 0.7f;

        /// <summary>Mains supply per site tier, kW (design doc 8.1).</summary>
        public const float SupplyKwTierOne = 10f;
        public const float SupplyKwTierTwo = 25f;
        public const float SupplyKwTierThree = 60f;
        public const float SupplyKwTierFour = 150f;

        /// <summary>Carried material units before the carry bar is full.</summary>
        public const float CarryCapacityUnits = 40f;

        // ------------------------------------------------------------------
        // Multiplayer
        // ------------------------------------------------------------------
        public const int MaxPlayers = 4;
    }
}

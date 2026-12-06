using System;
using System.Collections.Generic;
using UnityEngine;
using BuildingGame.Core;

namespace BuildingGame.Building
{
    /// <summary>The grade sheet a property gets after inspection.</summary>
    [Serializable]
    public struct PropertyRatingReport
    {
        public int Stars;

        /// <summary>0..100. Foundation, structure, roof, electrics, plumbing.</summary>
        public float Safety;

        /// <summary>0..100. Walls, plumbing, insulation.</summary>
        public float Comfort;

        /// <summary>0..100. Insulation quality - the inverse of the heating bill.</summary>
        public float Efficiency;

        /// <summary>0..100. Finishing quality - the biggest term in guest reviews.</summary>
        public float Finish;

        public int RoomsWithPower;
        public int Bathrooms;
        public int BathroomsRequired;

        public override string ToString()
        {
            return $"Stars {Stars}/5 | safety {Safety:0} comfort {Comfort:0} " +
                   $"efficiency {Efficiency:0} finish {Finish:0} | " +
                   $"powered rooms {RoomsWithPower} | bathrooms {Bathrooms}/{BathroomsRequired}";
        }
    }

    /// <summary>
    /// Turns built sections into a star rating. Deliberately pure maths over
    /// layer quality so it can be unit-tested without a scene.
    ///
    /// This is placeholder tuning: the weighting is the design decision, the
    /// thresholds are not.
    /// </summary>
    public static class PropertyRating
    {
        private static readonly BuildLayer[] SafetyLayers =
        {
            BuildLayer.Foundation,
            BuildLayer.Structure,
            BuildLayer.Roof,
            BuildLayer.Electrics,
            BuildLayer.Plumbing,
        };

        private static readonly BuildLayer[] ComfortLayers =
        {
            BuildLayer.Walls,
            BuildLayer.Plumbing,
            BuildLayer.Insulation,
        };

        /// <param name="sections">Built sections of the property (inspected ones count).</param>
        /// <param name="roomsWithPower">Rooms that actually have a circuit.</param>
        /// <param name="bathrooms">Bathrooms at full plumbing quality.</param>
        /// <param name="totalRooms">Rooms the buyer expects to use.</param>
        /// <param name="targetStars">Stars the contract asked for.</param>
        public static PropertyRatingReport Evaluate(
            IReadOnlyList<BuildSection> sections,
            int roomsWithPower,
            int bathrooms,
            int totalRooms,
            int targetStars)
        {
            var report = new PropertyRatingReport
            {
                RoomsWithPower = roomsWithPower,
                Bathrooms = bathrooms,
                BathroomsRequired = RequiredBathrooms(totalRooms, Mathf.Clamp(targetStars, 3, 5)),
            };

            if (sections == null || sections.Count == 0) return report;

            report.Safety = Average(sections, SafetyLayers);
            report.Comfort = Average(sections, ComfortLayers);
            report.Efficiency = Average(sections, new[] { BuildLayer.Insulation });
            report.Finish = Average(sections, new[] { BuildLayer.Finishing });

            // Inspected sections contribute their inspection quality too.
            float inspection = Average(sections, new[] { BuildLayer.Inspection });

            float score =
                0.25f * report.Safety +
                0.15f * report.Comfort +
                0.15f * report.Efficiency +
                0.30f * report.Finish +
                0.15f * inspection;

            int stars = Mathf.Clamp(Mathf.CeilToInt(score / 20f), 1, 5);

            // A property missing bathrooms or power cannot be sold as top tier.
            if (bathrooms < report.BathroomsRequired) stars = Mathf.Min(stars, 3);
            if (roomsWithPower <= 0) stars = 1;

            report.Stars = stars;
            return report;
        }

        public static int RequiredBathrooms(int rooms, int stars)
        {
            float perRoom;
            switch (stars)
            {
                case 5: perRoom = GameConstants.BathroomsPerRoomForFiveStars; break;
                case 4: perRoom = GameConstants.BathroomsPerRoomForFourStars; break;
                default: perRoom = GameConstants.BathroomsPerRoomForThreeStars; break;
            }

            return Mathf.Max(1, Mathf.CeilToInt(rooms * perRoom));
        }

        private static float Average(IReadOnlyList<BuildSection> sections, BuildLayer[] layers)
        {
            float total = 0f;
            int count = 0;

            for (int s = 0; s < sections.Count; s++)
            {
                var section = sections[s];
                if (section == null) continue;

                for (int i = 0; i < layers.Length; i++)
                {
                    total += section.LayerQuality01(layers[i]) * 100f;
                    count++;
                }
            }

            return count == 0 ? 0f : total / count;
        }
    }
}

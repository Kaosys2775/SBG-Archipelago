using System;
using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Works out which location checks a finished hole earns.
    /// </summary>
    internal static class HoleReport
    {
        internal const int MAX_TIER_COUNT = 5;

        /// <summary>
        /// How many score tiers (par, birdie, ...) a hole of this par can have in the seed. A tier that needs a hole in
        /// one is left out, because many holes cannot be holed in one, so a hole has tiers up to one under its par:
        /// par 3 has par and birdie, par 4 adds eagle, par 5 albatross and par 6 or higher condor.
        /// </summary>
        internal static int TiersForPar(int par)
        {
            return Math.Min(Math.Max(par - 1, 0), MAX_TIER_COUNT);
        }

        /// <summary>
        /// The locations to report for one finished hole.
        /// </summary>
        /// <param name="strokes">Strokes taken, including penalties.</param>
        /// <param name="par">The hole's par in the game right now, used to judge the score.</param>
        /// <param name="scoreNeeded">The score the base "complete the hole" check needs.</param>
        /// <param name="bonusTierLimit">How many bonus tiers the seed includes (the bonus_checks option value).</param>
        /// <param name="seedPar">
        /// The hole's par when the seed was made. It decides which bonus tiers exist for the hole, so a score the hole
        /// cannot have a location for is never reported.
        /// </param>
        /// <param name="holeLocationOffset">Added to the hole index for the base check's ID.</param>
        /// <param name="tierLocationOffsets">Added to the hole index for each tier's ID, starting with par.</param>
        /// <returns>The IDs earned, which can be none. Bonus checks do not depend on the base check's requirement.</returns>
        internal static IReadOnlyList<long> LocationsFor(
            int holeGlobalIndex,
            int strokes,
            int par,
            ScoreNeeded scoreNeeded,
            int bonusTierLimit,
            int seedPar,
            long holeLocationOffset,
            IReadOnlyList<long> tierLocationOffsets)
        {
            var earned = new List<long>();
            if (ScoreRule.IsMet(scoreNeeded, strokes, par))
            {
                earned.Add(holeLocationOffset + holeGlobalIndex);
            }

            int existingTiers = Math.Min(Math.Min(bonusTierLimit, TiersForPar(seedPar)), tierLocationOffsets.Count);
            for (int tier = 0; tier < existingTiers; tier++)
            {
                if (ScoreRule.MeetsTier(tier, strokes, par))
                {
                    earned.Add(tierLocationOffsets[tier] + holeGlobalIndex);
                }
            }

            return earned;
        }

        /// <summary>
        /// The location for a speedrun or chip-in, if the hole earned it and the seed has that check.
        /// </summary>
        /// <param name="isEarned">Whether the game judged this hole a speedrun (or chip-in).</param>
        /// <param name="isEnabledInSeed">Whether the seed has this kind of check at all.</param>
        /// <param name="locationOffset">Added to the hole index for the check's ID.</param>
        /// <returns>The location ID, or null when there is nothing to report.</returns>
        internal static long? StyleLocation(int holeGlobalIndex, bool isEarned, bool isEnabledInSeed, long locationOffset)
        {
            return isEarned && isEnabledInSeed ? locationOffset + holeGlobalIndex : (long?)null;
        }
    }
}

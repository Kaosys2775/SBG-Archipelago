using System;
using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Works out which location checks a finished hole earns. Pure logic with no game dependencies.
    /// </summary>
    internal static class HoleReport
    {
        // A condor is 4 under par: a hole in one on a par 5, which is not a fair check, so it only exists from par 6.
        internal const int CONDOR_MIN_PAR = 6;
        internal const int CONDOR_TIER_COUNT = 5;

        /// <summary>
        /// How many score tiers (par, birdie, ...) a hole of this par can have in the seed. A tier needs at least one
        /// stroke left at that many under par, and the condor tier is held back until par 6.
        /// </summary>
        internal static int TiersForPar(int par)
        {
            return par >= CONDOR_MIN_PAR ? CONDOR_TIER_COUNT : Math.Min(par, CONDOR_TIER_COUNT - 1);
        }

        /// <summary>
        /// The locations to report for one finished hole.
        /// </summary>
        /// <param name="holeGlobalIndex">The hole's global index.</param>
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
        /// <param name="holeGlobalIndex">The hole's global index.</param>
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

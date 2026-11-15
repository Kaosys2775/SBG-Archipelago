using System;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The goal YAML option. Values match the apworld's option values.
    /// </summary>
    internal enum GoalType
    {
        /// <summary>Every hole in the seed.</summary>
        AllHoles = 0,

        /// <summary>A set number of holes.</summary>
        HoleCount = 1,

        /// <summary>A total number of strokes under par across the best holes.</summary>
        UnderParTotal = 2,

        /// <summary>Every check on a set number of holes.</summary>
        AllChecks = 3,
    }

    /// <summary>
    /// Works out how many holes the goal needs and whether it is met. A hole counts towards the goal when it is finished
    /// at least as well as the goal score asks (see <see cref="ScoreRule.IsMet"/>). Pure logic with no game dependencies.
    /// </summary>
    internal static class GoalRule
    {
        /// <summary>
        /// How many qualifying holes the goal needs.
        /// </summary>
        /// <param name="goal">The goal type.</param>
        /// <param name="goalHoleCount">The hole_count goal's number of holes.</param>
        /// <param name="holesInSeed">How many holes the seed has locations for.</param>
        /// <returns>The count needed, never more than the holes there are and never less than one.</returns>
        internal static int RequiredHoles(GoalType goal, int goalHoleCount, int holesInSeed)
        {
            int required = goal == GoalType.AllHoles ? holesInSeed : Math.Min(goalHoleCount, holesInSeed);
            return Math.Max(required, 1);
        }

        /// <summary>
        /// The strokes under par of a player's best holes added up.
        /// </summary>
        /// <param name="bestUnderParPerHole">Each finished hole's best result, as strokes under par (negative when over).</param>
        /// <param name="holeCount">How many of the best holes to add up.</param>
        /// <returns>The total, or null while fewer than <paramref name="holeCount"/> holes have been finished.</returns>
        internal static int? BestHolesTotal(System.Collections.Generic.IEnumerable<int> bestUnderParPerHole, int holeCount)
        {
            var best = new System.Collections.Generic.List<int>(bestUnderParPerHole);
            if (best.Count < holeCount)
            {
                return null;
            }

            best.Sort((left, right) => right.CompareTo(left));
            int total = 0;
            for (int index = 0; index < holeCount; index++)
            {
                total += best[index];
            }

            return total;
        }

        /// <summary>
        /// Whether enough qualifying holes have been finished.
        /// </summary>
        internal static bool IsMet(int qualifyingHoles, int requiredHoles)
        {
            return qualifyingHoles >= requiredHoles;
        }
    }
}

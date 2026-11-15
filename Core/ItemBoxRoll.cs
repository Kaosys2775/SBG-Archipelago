using System;
using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Picks an item from a weighted list while ignoring entries that are not allowed. Pure logic with no game
    /// dependencies.
    /// </summary>
    internal static class ItemBoxRoll
    {
        /// <summary>
        /// Chooses among the allowed entries in proportion to their weights.
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="weightedEntries">Every entry with its weight.</param>
        /// <param name="isAllowed">Whether an entry may be chosen.</param>
        /// <param name="roll">A random number from 0 (inclusive) to 1 (exclusive).</param>
        /// <param name="fallback">Returned when no allowed entry has any weight.</param>
        /// <returns>The chosen entry, or the fallback.</returns>
        internal static T Pick<T>(
            IReadOnlyList<KeyValuePair<T, float>> weightedEntries,
            Func<T, bool> isAllowed,
            float roll,
            T fallback)
        {
            float totalWeight = 0f;
            foreach (KeyValuePair<T, float> entry in weightedEntries)
            {
                if (entry.Value > 0f && isAllowed(entry.Key))
                {
                    totalWeight += entry.Value;
                }
            }

            if (totalWeight <= 0f)
            {
                return fallback;
            }

            float target = Math.Max(0f, Math.Min(roll, 0.99999994f)) * totalWeight;
            float cumulative = 0f;
            T lastAllowed = fallback;
            foreach (KeyValuePair<T, float> entry in weightedEntries)
            {
                if (entry.Value <= 0f || !isAllowed(entry.Key))
                {
                    continue;
                }

                cumulative += entry.Value;
                lastAllowed = entry.Key;
                if (target < cumulative)
                {
                    return entry.Key;
                }
            }

            // Only reachable through floating point rounding at the very top of the range.
            return lastAllowed;
        }
    }
}

using System;
using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Restricts the aim angle to the unlocked set. Pure logic with no game dependencies.
    ///
    /// The game changes the angle in small steps, so rounding to the nearest unlocked angle would pin the player
    /// at 0 forever (1 degree rounds back to 0). Instead a change snaps to the next unlocked angle in the direction
    /// the player is moving, so each press steps from one unlocked angle to the next.
    /// </summary>
    internal static class AngleSnap
    {
        private const float MATCH_TOLERANCE = 0.01f;

        /// <summary>
        /// Picks the angle that should actually be used.
        /// </summary>
        /// <param name="requested">The angle the game is trying to set.</param>
        /// <param name="current">The angle currently set.</param>
        /// <param name="unlockedAscending">The unlocked angles in ascending order; must contain 0.</param>
        /// <returns>The requested angle if it is unlocked, otherwise the next unlocked one in the direction of travel.</returns>
        internal static float Snap(float requested, float current, IReadOnlyList<int> unlockedAscending)
        {
            if (unlockedAscending == null || unlockedAscending.Count == 0)
            {
                return requested;
            }

            foreach (int angle in unlockedAscending)
            {
                if (Math.Abs(angle - requested) <= MATCH_TOLERANCE)
                {
                    return requested;
                }
            }

            if (requested > current + MATCH_TOLERANCE)
            {
                return NextAtOrAbove(requested, unlockedAscending);
            }

            if (requested < current - MATCH_TOLERANCE)
            {
                return NextAtOrBelow(requested, unlockedAscending);
            }

            return Nearest(requested, unlockedAscending);
        }

        private static float NextAtOrAbove(float requested, IReadOnlyList<int> unlockedAscending)
        {
            foreach (int angle in unlockedAscending)
            {
                if (angle >= requested)
                {
                    return angle;
                }
            }

            // Nothing higher is unlocked, so stay at the highest one that is.
            return unlockedAscending[unlockedAscending.Count - 1];
        }

        private static float NextAtOrBelow(float requested, IReadOnlyList<int> unlockedAscending)
        {
            for (int index = unlockedAscending.Count - 1; index >= 0; index--)
            {
                if (unlockedAscending[index] <= requested)
                {
                    return unlockedAscending[index];
                }
            }

            return unlockedAscending[0];
        }

        // Used when the angle is not changing (for example a starting angle that is not unlocked); ties go lower.
        private static float Nearest(float requested, IReadOnlyList<int> unlockedAscending)
        {
            float best = unlockedAscending[0];
            foreach (int angle in unlockedAscending)
            {
                if (Math.Abs(angle - requested) < Math.Abs(best - requested))
                {
                    best = angle;
                }
            }

            return best;
        }
    }
}

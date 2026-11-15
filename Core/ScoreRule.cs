namespace SbgArchipelago.Core
{
    /// <summary>
    /// The score_needed YAML option: how well a hole must be played for its check to be sent.
    /// Values match the apworld's option values.
    /// </summary>
    internal enum ScoreNeeded
    {
        Any = 0,
        Par = 1,
        Birdie = 2,
        Eagle = 3,
    }

    /// <summary>
    /// Decides whether a finished hole is good enough to send its check. Pure logic with no game dependencies,
    /// so it can be unit tested.
    /// </summary>
    internal static class ScoreRule
    {
        // The game counts a hole finished in this many strokes or fewer as a hole in one, whatever the par.
        private const int HOLE_IN_ONE_MAX_STROKES = 1;

        /// <summary>
        /// Whether the finished hole satisfies the requirement.
        /// </summary>
        /// <param name="needed">The score the player must reach.</param>
        /// <param name="strokes">Strokes taken, including penalty strokes.</param>
        /// <param name="par">The hole's par.</param>
        /// <returns>True when the check should be sent.</returns>
        internal static bool IsMet(ScoreNeeded needed, int strokes, int par)
        {
            if (needed == ScoreNeeded.Any || strokes <= HOLE_IN_ONE_MAX_STROKES)
            {
                return true;
            }

            int strokesUnderPar = par - strokes;
            return strokesUnderPar >= RequiredStrokesUnderPar(needed);
        }

        /// <summary>
        /// Whether a finished hole reaches a score tier, counting from par.
        /// </summary>
        /// <param name="tier">Strokes under par the tier needs: 0 for par, 1 birdie, 2 eagle, 3 albatross, 4 condor.</param>
        /// <param name="strokes">Strokes taken, including penalty strokes.</param>
        /// <param name="par">The hole's par.</param>
        /// <returns>True at that many strokes under par or better. A hole in one reaches every tier.</returns>
        internal static bool MeetsTier(int tier, int strokes, int par)
        {
            return strokes <= HOLE_IN_ONE_MAX_STROKES || par - strokes >= tier;
        }

        private static int RequiredStrokesUnderPar(ScoreNeeded needed)
        {
            // Par is 0 strokes under par, a birdie 1, an eagle 2.
            return (int)needed - (int)ScoreNeeded.Par;
        }
    }
}

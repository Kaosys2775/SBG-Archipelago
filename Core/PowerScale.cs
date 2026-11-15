using System;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Converts the power cap percentage into the multiplier applied to swing speed. Pure logic with no game
    /// dependencies.
    /// </summary>
    internal static class PowerScale
    {
        private const int MIN_PERCENT = 1;
        private const int MAX_PERCENT = 100;
        private const float PERCENT_DIVISOR = 100f;

        /// <summary>
        /// The multiplier for a power cap.
        /// </summary>
        /// <param name="capPercent">The cap as a percent of full power.</param>
        /// <returns>A value from 0.01 to 1. The cap is never allowed to reach zero, which would make every shot impossible.</returns>
        internal static float Fraction(int capPercent)
        {
            return Math.Max(MIN_PERCENT, Math.Min(MAX_PERCENT, capPercent)) / PERCENT_DIVISOR;
        }
    }
}

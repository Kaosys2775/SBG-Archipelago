using System;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The limits the seed puts on the lobby's Player Speed and Wind rules. wind values are the game's
    /// WindManager.WindType numbers.
    /// </summary>
    internal static class RuleLimits
    {
        internal const int BASE_SPEED_PERCENT = 100;
        internal const int WIND_OFF = 0;
        internal const int WIND_LOW = 1;
        internal const int WIND_MODERATE = 2;
        internal const int WIND_HIGH = 3;
        internal const int WIND_ESCALATING = 4;

        private const float PERCENT_PER_UNIT = 100f;

        /// <summary>
        /// The highest player speed allowed, in percent.
        /// </summary>
        /// <param name="unlockedSteps">How many Progressive Player Speed items have arrived.</param>
        /// <param name="maxPercent">The speed once every item is found.</param>
        internal static int SpeedCapPercent(int unlockedSteps, int increment, int maxPercent)
        {
            return Math.Min(maxPercent, BASE_SPEED_PERCENT + unlockedSteps * increment);
        }

        /// <summary>
        /// Limits the lobby's player speed (1.0 = 100%) to the cap.
        /// </summary>
        internal static float ClampSpeed(float lobbyValue, int capPercent)
        {
            return Math.Min(lobbyValue, capPercent / PERCENT_PER_UNIT);
        }

        /// <summary>
        /// How many Progressive Wind items a wind setting needs: Low is always allowed, then Off, Moderate, High and
        /// Escalating each need one more.
        /// </summary>
        internal static int WindStepsNeeded(int windValue)
        {
            switch (windValue)
            {
                case WIND_OFF:
                    return 1;
                case WIND_MODERATE:
                    return 2;
                case WIND_HIGH:
                    return 3;
                case WIND_ESCALATING:
                    return 4;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Whether the wind setting may be used with this many Progressive Wind items.
        /// </summary>
        internal static bool IsWindAllowed(int windValue, int unlockedSteps)
        {
            return unlockedSteps >= WindStepsNeeded(windValue);
        }

        /// <summary>
        /// The lobby's wind if it is allowed, otherwise Low.
        /// </summary>
        internal static int ClampWind(int lobbyValue, int unlockedSteps)
        {
            return IsWindAllowed(lobbyValue, unlockedSteps) ? lobbyValue : WIND_LOW;
        }
    }
}

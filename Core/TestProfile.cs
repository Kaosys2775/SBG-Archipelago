using System;
using System.Collections.Generic;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// A fixed set of aim angles and a power cap used to play-test whether a hole can be finished with them, in place
    /// of what the seed has unlocked. Pure logic with no game dependencies.
    /// </summary>
    internal sealed class TestProfile
    {
        private const int PUTT_ANGLE = 0;
        private const int MAX_ANGLE = 60;
        private const int MIN_CAP_PERCENT = 1;
        private const int MAX_CAP_PERCENT = 100;
        private const string FREE_AIM_WORD = "free";

        private TestProfile(IReadOnlyList<int> angles, bool hasFreeAim, int powerCapPercent)
        {
            Angles = angles;
            HasFreeAim = hasFreeAim;
            PowerCapPercent = powerCapPercent;
        }

        /// <summary>The usable angles in ascending order; always includes putting (0).</summary>
        internal IReadOnlyList<int> Angles { get; }

        /// <summary>True when every angle may be used.</summary>
        internal bool HasFreeAim { get; }

        /// <summary>The power cap as a percent of full power.</summary>
        internal int PowerCapPercent { get; }

        /// <summary>
        /// Reads a profile from console text.
        /// </summary>
        /// <param name="anglesText">Comma separated angles such as "0,60", or "free" for every angle.</param>
        /// <param name="powerCapPercent">The power cap, 1 to 100.</param>
        /// <param name="profile">The profile when the text is valid.</param>
        /// <param name="error">What was wrong when it is not.</param>
        internal static bool TryParse(string anglesText, int powerCapPercent, out TestProfile profile, out string error)
        {
            profile = null;
            error = null;
            if (powerCapPercent < MIN_CAP_PERCENT || powerCapPercent > MAX_CAP_PERCENT)
            {
                error = $"The power cap must be {MIN_CAP_PERCENT} to {MAX_CAP_PERCENT}, not {powerCapPercent}.";
                return false;
            }

            string text = (anglesText ?? string.Empty).Trim().ToLowerInvariant();
            if (text == FREE_AIM_WORD)
            {
                profile = new TestProfile(new[] { PUTT_ANGLE }, true, powerCapPercent);
                return true;
            }

            var angles = new SortedSet<int> { PUTT_ANGLE };
            foreach (string part in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!int.TryParse(part.Trim(), out int angle) || angle < PUTT_ANGLE || angle > MAX_ANGLE)
                {
                    error = $"'{part.Trim()}' is not an angle from {PUTT_ANGLE} to {MAX_ANGLE}. Use for example 0,60 or free.";
                    return false;
                }

                angles.Add(angle);
            }

            profile = new TestProfile(angles.ToList(), false, powerCapPercent);
            return true;
        }

        /// <summary>
        /// A short description for logs, such as "angles 0,60, power cap 20%".
        /// </summary>
        internal string Describe()
        {
            string angleText = HasFreeAim ? "free aim" : "angles " + string.Join(",", Angles);
            return $"{angleText}, power cap {PowerCapPercent}%";
        }
    }
}

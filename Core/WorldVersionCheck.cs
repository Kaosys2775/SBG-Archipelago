using System;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Checks that the apworld which generated a seed is one this mod understands.
    /// </summary>
    internal static class WorldVersionCheck
    {
        // While the world is 0.x, any change to the minor version may change slot data or item names, so the mod
        // only accepts the exact major.minor it was built for. Patch versions are compatible.
        internal const int SUPPORTED_MAJOR = 0;
        internal const int SUPPORTED_MINOR = 11;

        /// <summary>
        /// Compares the seed's apworld version with the supported one.
        /// </summary>
        /// <param name="worldVersion">The "world_version" from slot data, such as "0.1.0".</param>
        /// <returns>Null when compatible, otherwise a message telling the player what to do.</returns>
        internal static string Check(string worldVersion)
        {
            string supported = $"{SUPPORTED_MAJOR}.{SUPPORTED_MINOR}.x";
            if (string.IsNullOrWhiteSpace(worldVersion) || !Version.TryParse(worldVersion, out Version version))
            {
                return $"The seed reports apworld version '{worldVersion ?? "none"}', which this mod cannot read. "
                    + $"This mod supports apworld {supported}; install the matching apworld and regenerate.";
            }

            if (version.Major == SUPPORTED_MAJOR && version.Minor == SUPPORTED_MINOR)
            {
                return null;
            }

            return $"This seed was generated with apworld {worldVersion}, but this mod supports {supported}. "
                + "Update the mod or the apworld so the versions match, then regenerate the seed.";
        }
    }
}

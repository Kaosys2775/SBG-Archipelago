using System.Collections.Generic;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Whether the game judged a player's finished hole a speedrun and a chip-in. The game works both out inside its
    /// scoring method and only shows the result as feed messages, so the patches on those messages record it here
    /// and the scoring postfix reads it right after. Kept per player because in a co-op lobby the host scores everyone.
    /// Main thread only.
    /// </summary>
    internal static class HoleStyleFlags
    {
        private static readonly HashSet<ulong> SpeedrunPlayers = new HashSet<ulong>();
        private static readonly HashSet<ulong> ChipInPlayers = new HashSet<ulong>();

        internal static void MarkSpeedrun(ulong playerGuid) => SpeedrunPlayers.Add(playerGuid);

        internal static void MarkChipIn(ulong playerGuid) => ChipInPlayers.Add(playerGuid);

        internal static bool IsSpeedrun(ulong playerGuid) => SpeedrunPlayers.Contains(playerGuid);

        internal static bool IsChipIn(ulong playerGuid) => ChipInPlayers.Contains(playerGuid);

        /// <summary>
        /// Forgets one player's previous result. Called just before that player's hole is scored.
        /// </summary>
        internal static void Reset(ulong playerGuid)
        {
            SpeedrunPlayers.Remove(playerGuid);
            ChipInPlayers.Remove(playerGuid);
        }
    }
}

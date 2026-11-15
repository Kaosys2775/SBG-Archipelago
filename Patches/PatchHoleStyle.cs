using HarmonyLib;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// The game decides speedrun and chip-in itself, and announces each with an info feed message for the player. The
    /// messages are shown even when the lobby has the matching score bonus switched off, so they are a reliable signal.
    /// They are recorded for whichever player earned them, because in a co-op lobby the host scores every player.
    /// </summary>
    [HarmonyPatch(typeof(InfoFeed), nameof(InfoFeed.ShowSpeedrunMessage))]
    internal static class PatchSpeedrunMessage
    {
        private static void Prefix(PlayerInfo player)
        {
            if (player != null)
            {
                HoleStyleFlags.MarkSpeedrun(player.PlayerId.Guid);
            }
        }
    }

    [HarmonyPatch(typeof(InfoFeed), nameof(InfoFeed.ShowChipInMessage))]
    internal static class PatchChipInMessage
    {
        private static void Prefix(PlayerInfo player)
        {
            if (player != null)
            {
                HoleStyleFlags.MarkChipIn(player.PlayerId.Guid);
            }
        }
    }
}

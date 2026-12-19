using HarmonyLib;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// The game decides speedrun and chip-in itself, and announces them in one info feed message for the player. The
    /// message carries both flags even when the lobby has the matching score bonus switched off, so it is a reliable signal.
    /// They are recorded for whichever player earned them, because in a co-op lobby the host scores every player.
    /// </summary>
    [HarmonyPatch(typeof(InfoFeed), nameof(InfoFeed.ShowFinishedHoleMessage))]
    internal static class PatchFinishedHoleMessage
    {
        private static void Prefix(PlayerInfo player, bool isChipIn, bool isSpeedrun)
        {
            if (player == null)
            {
                return;
            }

            if (isChipIn)
            {
                HoleStyleFlags.MarkChipIn(player.PlayerId.Guid);
            }

            if (isSpeedrun)
            {
                HoleStyleFlags.MarkSpeedrun(player.PlayerId.Guid);
            }
        }
    }
}

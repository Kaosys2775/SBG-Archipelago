using HarmonyLib;

using Mirror;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// A golfer being eliminated from a hole is a "death" for DeathLink, whoever in the host's lobby it is, so a teammate's
    /// death reaches the rest of the slot too. A timeout is not counted: running out of time is not dying, and it would make
    /// an idle player a hazard to everyone else.
    /// </summary>
    [HarmonyPatch(typeof(CourseManager), nameof(CourseManager.InformPlayerEliminated))]
    internal static class PatchDeathLinkSend
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Postfix(PlayerGolfer eliminatedPlayer, EliminationReason reason)
        {
            if (!NetworkServer.active || eliminatedPlayer == null || reason == EliminationReason.TimedOut)
            {
                return;
            }

            PlayerInfo player = eliminatedPlayer.PlayerInfo;
            if (player.AsSpectator.IsSpectating)
            {
                return;
            }

            DeathLinkHandler.OnPlayerEliminated(player.PlayerId.PlayerNameNoRichText, DescribeReason(reason));
        }

        private static string DescribeReason(EliminationReason reason)
        {
            switch (reason)
            {
                case EliminationReason.FellIntoWater: return "fell into the water";
                case EliminationReason.OutOfBounds: return "went out of bounds";
                default: return $"was eliminated ({reason})";
            }
        }
    }
}

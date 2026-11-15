using HarmonyLib;

using Mirror;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// The player being eliminated from a hole is their "death" for DeathLink. A timeout is not counted: running out
    /// of time is not dying, and it would make an idle player a hazard to everyone else.
    /// </summary>
    [HarmonyPatch(typeof(CourseManager), nameof(CourseManager.InformPlayerEliminated))]
    internal static class PatchDeathLinkSend
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Postfix(PlayerGolfer eliminatedPlayer, EliminationReason reason)
        {
            if (!NetworkServer.active || eliminatedPlayer == null || !eliminatedPlayer.isLocalPlayer || reason == EliminationReason.TimedOut)
            {
                return;
            }

            DeathLinkHandler.OnLocalPlayerEliminated(DescribeReason(reason));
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

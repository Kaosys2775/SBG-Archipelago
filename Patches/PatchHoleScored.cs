using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Sends location checks when a player holes out. The scoring method runs on the host for every player in the lobby,
    /// so the host reports for everyone: in a co-op lobby (everyone on one Archipelago slot) any teammate's result counts
    /// for the whole slot. Alone, the player is the host and it is just their own ball.
    /// </summary>
    [HarmonyPatch(typeof(CourseManager), "InformPlayerScoredInternal")]
    internal static class PatchHoleScored
    {
        // Parameter names must match the game's method so Harmony can bind them.
        // The game ignores a second scoring of the same player in the same match (it logs an error and returns), but
        // the postfix would still run, so remember beforehand whether this call is the first.
        private static void Prefix(CourseManager __instance, PlayerGolfer playerAsGolfer, out bool __state)
        {
            __state = playerAsGolfer != null && !__instance.matchScoredPlayers.Contains(playerAsGolfer);
            if (__state)
            {
                // The game announces a speedrun or chip-in while scoring; start clean so only this hole's count.
                HoleStyleFlags.Reset(playerAsGolfer.PlayerInfo.PlayerId.Guid);
            }
        }

        private static void Postfix(PlayerGolfer playerAsGolfer, bool __state)
        {
            if (!__state || playerAsGolfer == null)
            {
                return;
            }

            if (!CourseManager.TryGetPlayerState(playerAsGolfer.PlayerInfo, out CourseManager.PlayerState playerState))
            {
                Plugin.Log.LogWarning("[SBG-AP] A hole was scored but the player's state was not found; no check sent.");
                return;
            }

            ulong playerGuid = playerAsGolfer.PlayerInfo.PlayerId.Guid;
            HoleCompletion.Handle(
                Plugin.Client,
                new HoleResult(
                    SingletonBehaviour<DrivingRangeManager>.HasInstance,
                    CourseManager.CurrentHoleGlobalIndex,
                    playerState.matchStrokes,
                    CourseManager.GetCurrentHolePar(),
                    HoleStyleFlags.IsSpeedrun(playerGuid),
                    HoleStyleFlags.IsChipIn(playerGuid)));
        }
    }
}

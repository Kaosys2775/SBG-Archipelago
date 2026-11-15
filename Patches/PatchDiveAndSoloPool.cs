using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Diving is an ability the seed can make the player earn. Only the player's own deliberate dive is stopped; the
    /// dives the game forces (from a rocket driver miss, an elephant gun shot and so on) still happen.
    /// </summary>
    [HarmonyPatch(typeof(PlayerMovement), "TryDiveInternal")]
    internal static class PatchDive
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static bool Prefix(PlayerMovement __instance, DiveType type, ref bool __result)
        {
            if (type != DiveType.Regular || !UnlockGate.IsActive || !__instance.isLocalPlayer || UnlockGate.IsDiveAllowed)
            {
                return true;
            }

            ApOverlay.ShowOnce("dive-locked", "Diving is locked: find the Dive item (or wait out the Walking Only trap).");
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// Playing alone, the player is always the leader, which is the game's stingiest item pool. The seed names a better
    /// pool to use instead for item boxes on holes with one player. The pool for being ahead of the ball is left alone.
    /// </summary>
    [HarmonyPatch(typeof(ItemSpawnerSettings), "GetItemPoolFor")]
    internal static class PatchSoloItemPool
    {
        private static void Postfix(ItemSpawnerSettings __instance, ref ItemPool __result)
        {
            if (!UnlockGate.IsActive || !PlayState.IsHoleUnderWay || !PlayState.IsOnlyPlayerInMatch)
            {
                return;
            }

            var pools = __instance.ItemPools;
            int wanted = Mathf.Clamp(Plugin.Client.Settings.SoloItemPool, 1, pools.Count) - 1;
            bool isLeaderPool = pools.Count > 0 && __result == pools[0].pool;
            if (isLeaderPool && wanted > 0)
            {
                __result = pools[wanted].pool;
            }
        }
    }
}

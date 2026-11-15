using HarmonyLib;

using SbgArchipelago.Ap;

using UnityEngine;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// An item box rolls its item at the moment it is picked up, on the host. While item boxes are restricted to the
    /// unlocked items, a roll that lands on a locked item is redone among the unlocked items of the same pool, in
    /// proportion to the pool's weights. A roll that is already allowed is left alone, so with everything unlocked the
    /// game's own odds apply untouched.
    /// </summary>
    [HarmonyPatch(typeof(ItemSpawnerSettings), nameof(ItemSpawnerSettings.GetRandomItemFor))]
    internal static class PatchItemBoxRoll
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Postfix(ItemSpawnerSettings __instance, PlayerInfo player, ref ItemType __result)
        {
            if (!ItemBoxGate.IsRestricted || ItemBoxGate.IsAllowed(__result))
            {
                return;
            }

            ItemType original = __result;
            __result = ItemBoxGate.PickAllowed(__instance, __instance.GetItemPoolFor(player), Random.value);
            Plugin.Log.LogInfo($"[SBG-AP] Item box gave {__result} (the game rolled {original}, which is not unlocked).");
        }
    }

    /// <summary>
    /// The lobby's item odds list is built once, and refreshed whenever another item pool tab is chosen.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupRules), nameof(MatchSetupRules.Initialize))]
    internal static class PatchItemOddsInitialize
    {
        private static void Postfix(MatchSetupRules __instance)
        {
            ItemOddsGate.Apply(__instance);
            RulesGate.Apply(__instance);
        }
    }

    /// <summary>
    /// The pause menu's item probability tiles. The game fills in each tile's tooltip from the lobby's odds, which the
    /// restricted boxes ignore, so afterwards the tiles are corrected to show what a box can really give.
    /// </summary>
    [HarmonyPatch(typeof(PauseMenu), nameof(PauseMenu.UpdateItemProbabilites))]
    internal static class PatchPauseMenuItemOdds
    {
        private static void Postfix(PauseMenu __instance)
        {
            ItemOddsGate.ApplyToPauseMenu(__instance);
        }
    }

    [HarmonyPatch(typeof(MatchSetupRules), "UpdateCurrentItemPool")]
    internal static class PatchItemOddsPoolChanged
    {
        private static void Postfix(MatchSetupRules __instance)
        {
            ItemOddsGate.Apply(__instance);
        }
    }
}

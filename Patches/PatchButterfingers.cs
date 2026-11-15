using HarmonyLib;

using SbgArchipelago.Core;
using SbgArchipelago.Traps;
using SbgArchipelago.Ui;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Butterfingers: the swing after the trap fires is a forced fumble, the same maximum overcharge the game uses
    /// when a swing is knocked out of the player's hands. It only counts a swing that is actually being released,
    /// so merely holding the club does not use it up.
    /// </summary>
    [HarmonyPatch(typeof(PlayerGolfer), "ReleaseSwingChargeInternal")]
    internal static class PatchButterfingers
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Prefix(PlayerGolfer __instance, ref bool isForcedFumble)
        {
            if (!TrapEffects.ButterfingersArmed || isForcedFumble || !__instance.isLocalPlayer || !__instance.IsChargingSwing)
            {
                return;
            }

            TrapEffects.ButterfingersArmed = false;
            isForcedFumble = true;
            ApOverlay.Show("Butterfingers! The club slipped.", FeedTone.Trap);
        }
    }
}

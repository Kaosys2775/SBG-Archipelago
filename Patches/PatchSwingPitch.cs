using System;

using HarmonyLib;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Every aim-angle change (mouse wheel, keys, hotkey presets) ends in the golfer's private SetPitchInternal,
    /// so changing the requested angle here restricts all of them at once.
    /// </summary>
    [HarmonyPatch(typeof(PlayerGolfer), "SetPitchInternal")]
    internal static class PatchSetPitch
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Prefix(PlayerGolfer __instance, ref float pitch)
        {
            if (!UnlockGate.IsActive || !__instance.isLocalPlayer)
            {
                return;
            }

            pitch = UnlockGate.AllowedPitch(pitch, __instance.SwingPitch);
        }
    }

    /// <summary>
    /// The game starts each player at its own default angle without going through the player's input, which could
    /// be an angle that is still locked. Checking again as a swing starts means a locked angle can never be used.
    /// </summary>
    [HarmonyPatch(typeof(PlayerGolfer), nameof(PlayerGolfer.TryStartChargingSwing))]
    internal static class PatchStartChargingSwing
    {
        private const float CHANGE_TOLERANCE = 0.01f;

        private static void Prefix(PlayerGolfer __instance)
        {
            if (!UnlockGate.IsActive || !__instance.isLocalPlayer)
            {
                return;
            }

            float current = __instance.SwingPitch;
            float allowed = UnlockGate.AllowedPitch(current, current);
            if (Math.Abs(allowed - current) <= CHANGE_TOLERANCE)
            {
                return;
            }

            Plugin.Log.LogInfo($"[SBG-AP] Aim angle {current:0.#} is locked; using {allowed:0.#} instead.");
            __instance.SetPitch(allowed);
        }
    }
}

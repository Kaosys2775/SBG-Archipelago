using HarmonyLib;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Replaces the lobby rules the seed controls, as gameplay code reads them, while a seed is active. The values
    /// the host set in the lobby are ignored, so no lobby setting can get around the seed. The lobby menu reads
    /// rules through a different method, so the host's own settings are never overwritten and come back as soon as
    /// restrictions are off.
    ///
    /// Swing Power becomes exactly the power cap. That one number drives the host's hit speed for every swing type
    /// (regular, Rocket Driver, Jumbo Burger, putts), the flag and terrain markers on the power bar, and the lock-on
    /// range, so a capped shot, its preview and its markers all agree.
    ///
    /// Wind becomes Low, which is what the hole requirements are written for. (The High Wind trap sets the wind
    /// speed directly, so it is not affected by this.)
    ///
    /// This assumes a one-player lobby, where the host and the capped player are the same person.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupRules), nameof(MatchSetupRules.GetValue))]
    internal static class PatchLockedRules
    {
        private const float LOW_WIND = (float)WindManager.WindType.Low;

        // Parameter names must match the game's method so Harmony can bind them.
        private static void Postfix(MatchSetupRules.Rule rule, ref float __result)
        {
            if (!UnlockGate.IsActive)
            {
                return;
            }

            if (rule == MatchSetupRules.Rule.SwingPower)
            {
                __result = UnlockGate.PowerCapFraction;
            }
            else if (rule == MatchSetupRules.Rule.Wind)
            {
                __result = LOW_WIND;
            }
            else if (rule == MatchSetupRules.Rule.MaxTimeBasedOnPar)
            {
                __result = Plugin.Client.Settings.ParTime ? 1f : 0f;
            }
        }
    }

    /// <summary>
    /// The number on the power bar is the swing's power as a percent. The game computes it from the uncapped
    /// charge, so scale it too: at full charge with a 40% cap the bar reads 40, which is what the shot will be.
    /// The bar's fill and overcharge zone stay as they are, so timing is unchanged.
    /// </summary>
    [HarmonyPatch(typeof(SwingPowerBarUi), nameof(SwingPowerBarUi.SetNormalizedPower))]
    internal static class PatchPowerBarLabel
    {
        private static void Prefix(ref float labelNormalizedPower)
        {
            if (UnlockGate.IsActive)
            {
                labelNormalizedPower *= UnlockGate.PowerCapFraction;
            }
        }
    }
}

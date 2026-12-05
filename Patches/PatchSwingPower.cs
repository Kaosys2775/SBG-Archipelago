using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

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

            SlotSettings settings = Plugin.Client.Settings;
            switch (rule)
            {
                case MatchSetupRules.Rule.SwingPower:
                    __result = UnlockGate.SwingPowerFor(__result);
                    break;
                case MatchSetupRules.Rule.Wind:
                    __result = WindFor(settings, __result);
                    break;
                case MatchSetupRules.Rule.MaxTimeBasedOnPar:
                    __result = ParTimeFor(settings, __result);
                    break;
                case MatchSetupRules.Rule.PlayerSpeed:
                    __result = PlayerSpeedFor(settings, __result);
                    break;
                case MatchSetupRules.Rule.OverchargeSidespin:
                    __result = SidespinFor(settings, __result);
                    break;
            }
        }

        // Sidespin is a random penalty on an overcharged swing. It stays on until the seed's Overcharge Control item is
        // found, and from then the lobby decides, so it can be turned off.
        private static float SidespinFor(SlotSettings settings, float lobbyValue)
        {
            return UnlockGate.IsSidespinLocked ? 1f : lobbyValue;
        }

        private static float WindFor(SlotSettings settings, float lobbyValue)
        {
            switch (settings.WindMode)
            {
                case RuleMode.Locked:
                    return LOW_WIND;
                case RuleMode.Progressive:
                    return RuleLimits.ClampWind((int)lobbyValue, UnlockGate.WindSteps);
                default:
                    return lobbyValue;
            }
        }

        private static float ParTimeFor(SlotSettings settings, float lobbyValue)
        {
            switch (settings.ParTime)
            {
                case ParTimeMode.On:
                    return 1f;
                case ParTimeMode.Off:
                    return 0f;
                default:
                    return lobbyValue;
            }
        }

        private static float PlayerSpeedFor(SlotSettings settings, float lobbyValue)
        {
            switch (settings.PlayerSpeedMode)
            {
                case RuleMode.Locked:
                    return RuleLimits.BASE_SPEED_PERCENT / 100f;
                case RuleMode.Progressive:
                    return RuleLimits.ClampSpeed(lobbyValue, UnlockGate.PlayerSpeedCapPercent);
                default:
                    return lobbyValue;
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
            if (UnlockGate.IsPowerCapApplied)
            {
                labelNormalizedPower *= UnlockGate.PowerCapFraction;
            }
        }
    }
}

using SbgArchipelago.Core;
using SbgArchipelago.Traps;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Decides whether the player's unlocks restrict what they can do right now.
    /// </summary>
    internal static class UnlockGate
    {
        // Set by the apEnforce console command. Kept apart from the config entry on purpose: setting a BepInEx
        // config value saves it to disk, which would turn a one-session toggle into a permanent one.
        private static bool? sessionOverride;

        /// <summary>
        /// Whether restrictions are switched on: the config default unless apEnforce changed it this session.
        /// </summary>
        internal static bool IsEnabled => sessionOverride ?? Plugin.EnforceUnlocks.Value;

        /// <summary>
        /// True when an Archipelago seed is loaded (connected, or restored from the last session) and restrictions
        /// are switched on. With no seed the game plays as normal.
        /// </summary>
        internal static bool IsActive => IsEnabled && Plugin.Client.Settings != null;

        /// <summary>
        /// Switches restrictions on or off until the game closes, without changing the config file.
        /// </summary>
        internal static void SetEnabledForSession(bool enabled)
        {
            sessionOverride = enabled;
        }

        /// <summary>
        /// The current power cap as a percent of full power. Only meaningful while <see cref="IsActive"/>.
        /// </summary>
        internal static int PowerCapPercent
        {
            get
            {
                if (TestProfile != null)
                {
                    return TestProfile.PowerCapPercent;
                }

                SlotSettings settings = Plugin.Client.Settings;
                return Plugin.Client.Unlocks.PowerCapPercent(settings.StartingPowerCap, settings.PowerCapIncrement);
            }
        }

        /// <summary>
        /// Whether the player may dive: always when the seed lets them from the start, otherwise once the Dive item has
        /// arrived, and never while the Walking Only trap is on.
        /// </summary>
        internal static bool IsDiveAllowed =>
            !TrapState.IsWalkingOnly
            && (Plugin.Client.Settings.DiveMode == DiveMode.FromStart || Plugin.Client.Unlocks.HasDive);

        /// <summary>
        /// Whether the player may jump: always when the seed lets them from the start, otherwise once the Jump item has
        /// arrived.
        /// </summary>
        internal static bool IsJumpAllowed =>
            Plugin.Client.Settings.JumpMode == JumpMode.FromStart || Plugin.Client.Unlocks.HasJump;

        // A Power Surge buff makes shots twice as strong, as the lobby's 200% Swing Power would.
        private const float POWER_SURGE_FACTOR = 2f;

        /// <summary>
        /// The multiplier applied to swing power: the cap as a fraction of full power, doubled during a Power Surge.
        /// </summary>
        internal static float PowerCapFraction =>
            PowerScale.Fraction(PowerCapPercent) * (TrapState.IsPowerSurge ? POWER_SURGE_FACTOR : 1f);

        /// <summary>
        /// The angle the player may actually aim at, given what the game asked for.
        /// </summary>
        /// <param name="requested">The angle the game is trying to set.</param>
        /// <param name="current">The angle currently set.</param>
        /// <returns>The requested angle if allowed, otherwise the next unlocked one in the direction of travel.</returns>
        internal static float AllowedPitch(float requested, float current)
        {
            if (TestProfile != null)
            {
                return TestProfile.HasFreeAim ? requested : AngleSnap.Snap(requested, current, TestProfile.Angles);
            }

            if (TrapState.IsAngleLocked)
            {
                return TrapState.LockedAngle;
            }

            UnlockState unlocks = Plugin.Client.Unlocks;
            return unlocks.HasFreeAim
                ? requested
                : AngleSnap.Snap(requested, current, unlocks.UnlockedAngles());
        }

        /// <summary>
        /// Angles and power cap set by apTest to play-test a hole; replaces what the seed has unlocked for aiming and
        /// power while set. Null when not testing. Lasts until the game closes.
        /// </summary>
        internal static TestProfile TestProfile { get; set; }
    }
}

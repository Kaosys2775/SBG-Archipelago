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
        /// True when a seed is live (logged in this game session and not disconnected on purpose) and restrictions
        /// are switched on. Before the first connection, or after apDisconnect, the game plays as normal. A dropped
        /// connection keeps the rules, so unplugging the network is no way around them.
        /// </summary>
        internal static bool IsActive =>
            IsEnabled && Plugin.Client.Settings != null && Plugin.Client.HasLiveSeed;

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
        /// Whether the power cap is in force: the seed restricts power, or apTest is play-testing with a set cap.
        /// </summary>
        internal static bool IsPowerCapApplied =>
            IsActive && (Plugin.Client.Settings.RestrictPower || TestProfile != null);

        /// <summary>
        /// The Swing Power as gameplay should read it: the cap when power is restricted, otherwise the lobby's own
        /// value, and doubled by a Power Surge either way.
        /// </summary>
        internal static float SwingPowerFor(float lobbyValue)
        {
            if (IsPowerCapApplied)
            {
                return PowerCapFraction;
            }

            return TrapState.IsPowerSurge ? lobbyValue * POWER_SURGE_FACTOR : lobbyValue;
        }

        /// <summary>
        /// The highest player speed allowed, in percent. Only meaningful while a seed has progressive player speed.
        /// </summary>
        internal static int PlayerSpeedCapPercent
        {
            get
            {
                SlotSettings settings = Plugin.Client.Settings;
                return RuleLimits.SpeedCapPercent(
                    Plugin.Client.Unlocks.PlayerSpeedSteps, settings.PlayerSpeedIncrement, settings.MaxPlayerSpeed);
            }
        }

        /// <summary>
        /// True while the Overcharge Sidespin rule is held on: always in locked mode, and in item mode until the Overcharge
        /// Control item has been found.
        /// </summary>
        internal static bool IsSidespinLocked
        {
            get
            {
                SlotSettings settings = Plugin.Client.Settings;
                switch (settings.SidespinMode)
                {
                    case RuleMode.Locked:
                        return true;
                    case RuleMode.Progressive:
                        return !Plugin.Client.Unlocks.HasOvercharge;
                    default:
                        return false;
                }
            }
        }

        internal static int WindSteps => Plugin.Client.Unlocks.WindSteps;

        /// <summary>
        /// The multiplier applied to swing power: the cap as a fraction of full power, doubled during a Power Surge.
        /// </summary>
        internal static float PowerCapFraction =>
            PowerScale.Fraction(PowerCapPercent) * (TrapState.IsPowerSurge ? POWER_SURGE_FACTOR : 1f);

        /// <summary>
        /// The angle the player may actually aim at, given what the game asked for.
        /// </summary>
        /// <param name="requested">The angle the game is trying to set.</param>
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

            if (!Plugin.Client.Settings.RestrictAngles)
            {
                return requested;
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

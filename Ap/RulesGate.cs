using System.Collections.Generic;

using HarmonyLib;

using SbgArchipelago.Core;

using UnityEngine;
using UnityEngine.UI;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Locks the lobby rules the seed controls, so they cannot be used to get around it. The gameplay side already
    /// ignores the lobby's values while a seed is active (see PatchLockedRules and the item box patch); this makes
    /// the controls show that they are locked, or snap back to an allowed value, instead of silently doing nothing.
    /// A rule the seed leaves free is never touched.
    /// </summary>
    internal static class RulesGate
    {
        private const float FULL_SWING_POWER = 1f;
        private const float PERCENT_PER_UNIT = 100f;
        // On/off dropdowns list Off first, then On.
        private const int OFF_OPTION = 0;
        private const int ON_OPTION = 1;

        // Controls this class switched off, so it only ever switches those back on.
        private static readonly HashSet<Selectable> DisabledByGate = new HashSet<Selectable>();
        private static readonly HashSet<DropdownOption> DropdownsDisabledByGate = new HashSet<DropdownOption>();

        // Setting a control calls back into the rules, which calls Apply again; this stops that loop.
        private static bool isApplying;

        /// <summary>
        /// Locks (or unlocks) the controls. Call on the main thread whenever the seed or the setting changes.
        /// </summary>
        internal static void Apply(MatchSetupRules rules)
        {
            if (rules == null || isApplying)
            {
                return;
            }

            isApplying = true;
            try
            {
                ApplyLocks(rules);
            }
            finally
            {
                isApplying = false;
            }
        }

        /// <summary>
        /// Applies the lock to the open lobby settings, if there are any.
        /// </summary>
        internal static void RefreshAll()
        {
            if (SingletonNetworkBehaviour<MatchSetupRules>.HasInstance)
            {
                Apply(SingletonNetworkBehaviour<MatchSetupRules>.Instance);
            }
        }

        private static void ApplyLocks(MatchSetupRules rules)
        {
            DisabledByGate.RemoveWhere(selectable => selectable == null);
            WidenPlayerSpeedLimit(rules);
            bool isActive = UnlockGate.IsActive;
            SlotSettings settings = isActive ? Plugin.Client.Settings : null;
            if (isActive)
            {
                ResetLockedValues(rules, settings);
            }

            // The power cap replaces the lobby's Swing Power: it is the only way to change how hard a shot goes.
            SetSliderLocked(rules.swingPower != null ? rules.swingPower.Slider : null, isActive && settings.RestrictPower);
            SetDropdownLocked(rules.wind, isActive && settings.WindMode == RuleMode.Locked);
            SetDropdownLocked(rules.maxTimeBasedOnPar, isActive && settings.ParTime != ParTimeMode.Free);
            SetSliderLocked(rules.playerSpeed != null ? rules.playerSpeed.Slider : null, isActive && settings.PlayerSpeedMode == RuleMode.Locked);
            SetDropdownLocked(rules.overchargeSideSpin, isActive && UnlockGate.IsSidespinLocked);
        }

        /// <summary>
        /// The lobby's Player Speed slider stops at the game's own maximum (200%), so it is stretched to the seed's top speed
        /// before the speeds the player has unlocked above that can be chosen. Gameplay never reads more than the unlocked cap.
        /// </summary>
        internal static void WidenPlayerSpeedLimit(MatchSetupRules rules)
        {
            if (rules.playerSpeed == null || !UnlockGate.IsActive || Plugin.Client.Settings.PlayerSpeedMode != RuleMode.Progressive)
            {
                return;
            }

            float wanted = Plugin.Client.Settings.MaxPlayerSpeed / PERCENT_PER_UNIT;
            Slider slider = rules.playerSpeed.Slider;
            if (slider.maxValue < wanted)
            {
                rules.playerSpeed.SetLimits(slider.minValue, wanted);
            }
        }

        // Gameplay already ignores the lobby's values for these rules, but the lobby would still show whatever was
        // chosen before (a Swing Power of 200%, say). Put the controls at what is really in effect, through the same
        // call a click makes so the rule and the display stay in step. This changes the host's saved lobby setting.
        private static void ResetLockedValues(MatchSetupRules rules, SlotSettings settings)
        {
            if (!rules.isServer)
            {
                return;
            }

            if (settings.RestrictPower && rules.swingPower != null && !Mathf.Approximately(rules.swingPower.value, FULL_SWING_POWER))
            {
                rules.swingPower.SetValue(FULL_SWING_POWER);
            }

            ResetWind(rules, settings);
            ResetSidespin(rules);
            ResetParTime(rules, settings);
            ResetPlayerSpeed(rules, settings);
        }

        private static void ResetWind(MatchSetupRules rules, SlotSettings settings)
        {
            if (rules.wind == null || settings.WindMode == RuleMode.Free)
            {
                return;
            }

            int allowed = settings.WindMode == RuleMode.Locked
                ? RuleLimits.WIND_LOW
                : RuleLimits.ClampWind(rules.wind.value, UnlockGate.WindSteps);
            if (rules.wind.value != allowed)
            {
                rules.wind.SetValue(allowed);
            }
        }

        // Sidespin is held on until the Overcharge Control item is found.
        private static void ResetSidespin(MatchSetupRules rules)
        {
            if (rules.overchargeSideSpin != null && UnlockGate.IsSidespinLocked && rules.overchargeSideSpin.value != ON_OPTION)
            {
                rules.overchargeSideSpin.SetValue(ON_OPTION);
            }
        }

        private static void ResetParTime(MatchSetupRules rules, SlotSettings settings)
        {
            if (rules.maxTimeBasedOnPar == null || settings.ParTime == ParTimeMode.Free)
            {
                return;
            }

            int option = settings.ParTime == ParTimeMode.On ? ON_OPTION : OFF_OPTION;
            if (rules.maxTimeBasedOnPar.value != option)
            {
                rules.maxTimeBasedOnPar.SetValue(option);
            }
        }

        private static void ResetPlayerSpeed(MatchSetupRules rules, SlotSettings settings)
        {
            if (rules.playerSpeed == null || settings.PlayerSpeedMode == RuleMode.Free)
            {
                return;
            }

            int capPercent = settings.PlayerSpeedMode == RuleMode.Locked
                ? RuleLimits.BASE_SPEED_PERCENT
                : UnlockGate.PlayerSpeedCapPercent;
            bool isAboveCap = rules.playerSpeed.value > capPercent / PERCENT_PER_UNIT + Mathf.Epsilon;
            if (isAboveCap || settings.PlayerSpeedMode == RuleMode.Locked)
            {
                rules.playerSpeed.SetValue(capPercent / PERCENT_PER_UNIT);
            }
        }

        private static void SetSliderLocked(Selectable selectable, bool locked)
        {
            if (selectable == null)
            {
                return;
            }

            if (locked && selectable.interactable)
            {
                selectable.interactable = false;
                DisabledByGate.Add(selectable);
            }
            else if (!locked && DisabledByGate.Remove(selectable))
            {
                selectable.interactable = true;
            }
        }

        // Dropdowns (wind, par time) are not sliders; the game gives each an Interactable switch of its own.
        private static void SetDropdownLocked(DropdownOption dropdown, bool locked)
        {
            if (dropdown == null)
            {
                return;
            }

            if (locked && dropdown.Interactable)
            {
                dropdown.Interactable = false;
                DropdownsDisabledByGate.Add(dropdown);
            }
            else if (!locked && DropdownsDisabledByGate.Remove(dropdown))
            {
                dropdown.Interactable = true;
            }
        }
    }

    /// <summary>
    /// The Player Speed slider is built when the rules start, so its limit is raised first, before its saved value is applied.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupRules), nameof(MatchSetupRules.Initialize))]
    internal static class PatchRulesInitializeLimits
    {
        private static void Prefix(MatchSetupRules __instance)
        {
            RulesGate.WidenPlayerSpeedLimit(__instance);
        }
    }

    /// <summary>
    /// Whenever a lobby rule is set, puts the Wind, Par Time and Player Speed controls back inside what the seed allows,
    /// so a click on a setting that is not unlocked yet snaps straight back.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupRules), "SetValue", typeof(MatchSetupRules.Rule), typeof(float))]
    internal static class PatchRuleChanged
    {
        private static void Postfix(MatchSetupRules __instance, MatchSetupRules.Rule rule)
        {
            bool isSeedRule = rule == MatchSetupRules.Rule.Wind
                || rule == MatchSetupRules.Rule.PlayerSpeed
                || rule == MatchSetupRules.Rule.MaxTimeBasedOnPar
                || rule == MatchSetupRules.Rule.OverchargeSidespin;
            if (isSeedRule && UnlockGate.IsActive)
            {
                RulesGate.Apply(__instance);
            }
        }
    }
}

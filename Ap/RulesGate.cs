using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Locks the lobby rules the seed controls, so they cannot be used to get around it. The gameplay side already
    /// ignores the lobby's values while a seed is active (see PatchLockedRules and the item box patch); this makes
    /// the controls show that they are locked instead of silently doing nothing.
    /// </summary>
    internal static class RulesGate
    {
        private const float FULL_SWING_POWER = 1f;
        private const int LOW_WIND_OPTION = (int)WindManager.WindType.Low;
        // On/off dropdowns list Off first, then On.
        private const int OFF_OPTION = 0;
        private const int ON_OPTION = 1;

        // Controls this class switched off, so it only ever switches those back on.
        private static readonly HashSet<Selectable> DisabledByGate = new HashSet<Selectable>();
        private static readonly HashSet<DropdownOption> DropdownsDisabledByGate = new HashSet<DropdownOption>();

        /// <summary>
        /// Locks (or unlocks) the controls. Call on the main thread whenever the seed or the setting changes.
        /// </summary>
        internal static void Apply(MatchSetupRules rules)
        {
            if (rules == null)
            {
                return;
            }

            DisabledByGate.RemoveWhere(selectable => selectable == null);
            bool locked = UnlockGate.IsActive;
            if (locked)
            {
                ResetLockedValues(rules);
            }

            // The power cap replaces the lobby's Swing Power: it is the only way to change how hard a shot goes.
            SetSliderLocked(rules.swingPower != null ? rules.swingPower.Slider : null, locked);
            SetDropdownLocked(rules.wind, locked);
            SetDropdownLocked(rules.maxTimeBasedOnPar, locked);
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

        // Gameplay already ignores the lobby's values for these rules, but the lobby would still show whatever was
        // chosen before (a Swing Power of 200%, say). Put the controls at what is really in effect, through the same
        // call a click makes so the rule and the display stay in step. This changes the host's saved lobby setting.
        private static void ResetLockedValues(MatchSetupRules rules)
        {
            if (!rules.isServer)
            {
                return;
            }

            if (rules.swingPower != null && !Mathf.Approximately(rules.swingPower.value, FULL_SWING_POWER))
            {
                rules.swingPower.SetValue(FULL_SWING_POWER);
            }

            if (rules.wind != null && rules.wind.value != LOW_WIND_OPTION)
            {
                rules.wind.SetValue(LOW_WIND_OPTION);
            }

            int parTimeOption = Plugin.Client.Settings.ParTime ? ON_OPTION : OFF_OPTION;
            if (rules.maxTimeBasedOnPar != null && rules.maxTimeBasedOnPar.value != parTimeOption)
            {
                rules.maxTimeBasedOnPar.SetValue(parTimeOption);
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
}

using System.Collections.Generic;
using System.Linq;

using Mirror;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;
using UnityEngine.UI;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Keeps the match setup menu in step with the player's unlocks: locked holes are dimmed and cannot be added,
    /// a course that is only partly unlocked becomes a custom list of its unlocked holes, and a match cannot start
    /// while its course contains a locked hole.
    /// </summary>
    internal static class MatchSetupGate
    {
        private const float DIM_FACTOR = 0.45f;
        private const int CUSTOM_COURSE_INDEX = -1;

        // Selectables this class switched off, so it only ever switches those back on and never overrides the game's
        // own reasons for a control being disabled (for example, non-hosts cannot edit the course).
        private static readonly HashSet<Selectable> DisabledByGate = new HashSet<Selectable>();
        private static readonly Dictionary<Graphic, Color> OriginalColors = new Dictionary<Graphic, Color>();

        /// <summary>
        /// Whether the player may play a hole. Everything is allowed while no seed is loaded or restrictions are off.
        /// </summary>
        internal static bool IsHoleUnlocked(int holeGlobalIndex)
        {
            if (!UnlockGate.IsActive)
            {
                return true;
            }

            SlotSettings settings = Plugin.Client.Settings;
            if (!settings.RestrictHoles)
            {
                return true;
            }

            return HoleGate.IsHoleUnlocked(holeGlobalIndex, settings.CourseOfHole, settings.IncludedCourses, IsUnlockedByItems);
        }

        // What the received items unlock depends on the seed's unlock mode.
        private static bool IsUnlockedByItems(int holeGlobalIndex, string course)
        {
            SlotSettings settings = Plugin.Client.Settings;
            UnlockState unlocks = Plugin.Client.Unlocks;
            if (settings.UnlockMode == UnlockMode.WholeCourses)
            {
                return unlocks.IsCourseUnlocked(course);
            }

            bool hasItemName = holeGlobalIndex >= 0 && holeGlobalIndex < settings.HoleAccessItems.Count;
            return hasItemName && unlocks.IsHoleAccessUnlocked(settings.HoleAccessItems[holeGlobalIndex]);
        }

        /// <summary>
        /// Re-applies the gate to the open menu. Call on the main thread after the unlocks or the setting change.
        /// </summary>
        internal static void RefreshAll()
        {
            // The lobby's rules list lives on a different object but changes with the same unlocks.
            ItemOddsGate.RefreshAll();
            RulesGate.RefreshAll();

            if (!SingletonNetworkBehaviour<MatchSetupMenu>.HasInstance)
            {
                return;
            }

            MatchSetupMenu menu = SingletonNetworkBehaviour<MatchSetupMenu>.Instance;
            Apply(menu);
            // Re-evaluates the Start button, which switches it off again through the patch if still blocked.
            menu.RefreshStartMatchButton();
        }

        /// <summary>
        /// Dims and disables the locked course buttons and hole entries.
        /// </summary>
        internal static void Apply(MatchSetupMenu menu)
        {
            if (menu == null)
            {
                return;
            }

            ForgetDestroyedObjects();
            ApplyToCourseButtons(menu);
            ApplyToHoles(menu);
        }

        /// <summary>
        /// If the chosen premade course has locked holes but also unlocked ones, switches to a custom course
        /// holding just the unlocked ones, so a partly unlocked course stays usable.
        /// </summary>
        /// <param name="courseIndex">The premade course the player picked; set to the custom course when redirected.</param>
        /// <returns>True when the choice was redirected.</returns>
        internal static bool TryRedirectToUnlockedHoles(ref int courseIndex)
        {
            IReadOnlyList<CourseData> courses = GameManager.AllCourses.Courses;
            if (!UnlockGate.IsActive || !NetworkServer.active || courseIndex < 0 || courseIndex >= courses.Count)
            {
                return false;
            }

            HoleData[] allHoles = courses[courseIndex].Holes;
            HoleData[] unlockedHoles = allHoles.Where(hole => IsHoleUnlocked(hole.GlobalIndex)).ToArray();
            if (unlockedHoles.Length == allHoles.Length || unlockedHoles.Length == 0)
            {
                return false;
            }

            MatchSetupMenu.CustomCourseData.OverrideHoles(unlockedHoles);
            courseIndex = CUSTOM_COURSE_INDEX;
            ApOverlay.Show($"Archipelago: {unlockedHoles.Length} of {allHoles.Length} holes are unlocked, so only those were added.");
            return true;
        }

        /// <summary>
        /// Why a match cannot start with the course currently chosen, or null when it can.
        /// </summary>
        internal static string GetStartBlockReason(MatchSetupMenu menu)
        {
            if (!UnlockGate.IsActive || !SingletonBehaviour<DrivingRangeManager>.HasInstance)
            {
                return null;
            }

            CourseData course = menu.GetCurrentCourseData();
            if (course == null)
            {
                return null;
            }

            SlotSettings settings = Plugin.Client.Settings;
            IReadOnlyList<int> lockedHoles = HoleGate.LockedHoles(
                course.Holes.Select(hole => hole.GlobalIndex),
                settings.CourseOfHole,
                settings.IncludedCourses,
                IsUnlockedByItems);
            return lockedHoles.Count == 0 ? null : HoleGate.DescribeBlocked(LabelsFor(lockedHoles, settings));
        }

        /// <summary>
        /// Switches the Start buttons off while the chosen course is blocked, and says why while the menu is open.
        /// </summary>
        internal static void ApplyStartBlock(MatchSetupMenu menu)
        {
            string reason = GetStartBlockReason(menu);
            if (reason == null)
            {
                return;
            }

            foreach (Button button in menu.startMatchButtons)
            {
                button.interactable = false;
            }

            if (menu.isEnabled)
            {
                ApOverlay.ShowOnce(reason, reason);
            }
        }

        // Whole-course seeds list course names; per-hole seeds list the holes themselves.
        private static List<string> LabelsFor(IReadOnlyList<int> lockedHoles, SlotSettings settings)
        {
            if (settings.UnlockMode == UnlockMode.WholeCourses)
            {
                return lockedHoles.Select(index => HoleGate.CourseOf(index, settings.CourseOfHole) ?? "unknown").Distinct().ToList();
            }

            List<HoleData> allHoles = GameManager.AllCourses.allHoles;
            return lockedHoles
                .Select(index => index >= 0 && index < allHoles.Count ? allHoles[index].LocalizedName.GetLocalizedString() : "unknown")
                .ToList();
        }

        private static void ApplyToCourseButtons(MatchSetupMenu menu)
        {
            IReadOnlyList<CourseData> courses = GameManager.AllCourses.Courses;
            // The last button is the custom hole list, which is never locked itself.
            for (int index = 0; index < courses.Count && index < menu.cachedCourseButtons.Count; index++)
            {
                MatchSetupMenuCourseButton courseButton = menu.cachedCourseButtons[index];
                if (courseButton == null)
                {
                    continue;
                }

                int unlockedCount = courses[index].Holes.Count(hole => IsHoleUnlocked(hole.GlobalIndex));
                // A partly unlocked course stays clickable (it becomes a list of its unlocked holes) but is dimmed.
                SetBlocked(courseButton.button, unlockedCount == 0);
                SetDimmed(courseButton.icon, unlockedCount < courses[index].Holes.Length);
            }
        }

        private static void ApplyToHoles(MatchSetupMenu menu)
        {
            foreach (MatchSetupHole hole in menu.holes)
            {
                if (hole == null)
                {
                    continue;
                }

                bool unlocked = IsHoleUnlocked(hole.holeData.GlobalIndex);
                // A locked hole already in the active list stays clickable so the player can take it back out.
                bool inActiveList = hole.GetComponentInParent<ReorderableList>() == menu.activeHoles;
                if (hole.TryGetComponent(out Button button))
                {
                    SetBlocked(button, !unlocked && !inActiveList);
                }

                SetDimmed(hole.background, !unlocked);
            }
        }

        private static void SetBlocked(Selectable selectable, bool blocked)
        {
            if (selectable == null)
            {
                return;
            }

            if (blocked && selectable.interactable)
            {
                selectable.interactable = false;
                DisabledByGate.Add(selectable);
            }
            else if (!blocked && DisabledByGate.Remove(selectable))
            {
                selectable.interactable = true;
            }
        }

        private static void SetDimmed(Graphic graphic, bool dimmed)
        {
            if (graphic == null)
            {
                return;
            }

            if (dimmed && !OriginalColors.ContainsKey(graphic))
            {
                Color original = graphic.color;
                OriginalColors[graphic] = original;
                graphic.color = new Color(original.r * DIM_FACTOR, original.g * DIM_FACTOR, original.b * DIM_FACTOR, original.a);
            }
            else if (!dimmed && OriginalColors.TryGetValue(graphic, out Color saved))
            {
                graphic.color = saved;
                OriginalColors.Remove(graphic);
            }
        }

        // The menu is rebuilt when the scene changes; drop references to the old controls.
        private static void ForgetDestroyedObjects()
        {
            DisabledByGate.RemoveWhere(selectable => selectable == null);
            foreach (Graphic dead in OriginalColors.Keys.Where(graphic => graphic == null).ToList())
            {
                OriginalColors.Remove(dead);
            }
        }
    }
}

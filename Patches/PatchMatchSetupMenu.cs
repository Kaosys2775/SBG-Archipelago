using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Ui;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// The course buttons and hole entries are created once, when the menu starts.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "InitializeCourses")]
    internal static class PatchMenuInitializeCourses
    {
        private static void Postfix(MatchSetupMenu __instance)
        {
            MatchSetupGate.Apply(__instance);
        }
    }

    /// <summary>
    /// Choosing a course moves holes between the active and inactive lists.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "UpdateCourses")]
    internal static class PatchMenuUpdateCourses
    {
        private static void Postfix(MatchSetupMenu __instance)
        {
            MatchSetupGate.Apply(__instance);
        }
    }

    /// <summary>
    /// Picking a premade course that is only partly unlocked switches to a custom list of its unlocked holes. The
    /// game builds both lists from the course it is given, so overriding the custom course's holes and choosing
    /// the custom course (index -1) is all it takes.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "SetCourse")]
    internal static class PatchMenuSetCourse
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static void Prefix(ref int courseIndex, bool fromSerialization)
        {
            if (!fromSerialization)
            {
                MatchSetupGate.TryRedirectToUnlockedHoles(ref courseIndex);
            }
        }
    }

    /// <summary>
    /// Dragging or clicking a hole between the lists.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "OnHoleOrderChanged")]
    internal static class PatchMenuHoleOrderChanged
    {
        private static void Postfix(MatchSetupMenu __instance)
        {
            MatchSetupGate.Apply(__instance);
        }
    }

    /// <summary>
    /// The game re-evaluates the Start button whenever anything relevant changes; this runs after it so the
    /// locked-hole rule has the last word.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "RefreshStartMatchButton")]
    internal static class PatchMenuRefreshStartButton
    {
        private static void Postfix(MatchSetupMenu __instance)
        {
            MatchSetupGate.ApplyStartBlock(__instance);
        }
    }

    /// <summary>
    /// Opening the menu: show the reason straight away if the starting course is already blocked.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), nameof(MatchSetupMenu.SetEnabled))]
    internal static class PatchMenuSetEnabled
    {
        private static void Postfix(MatchSetupMenu __instance, bool enabled)
        {
            if (!enabled)
            {
                return;
            }

            // The menu opens on whichever course was chosen last time; if that is partly locked, trim it now.
            int courseIndex = __instance.activeCourse;
            if (MatchSetupGate.TryRedirectToUnlockedHoles(ref courseIndex))
            {
                __instance.SetCourse(courseIndex);
            }

            MatchSetupGate.Apply(__instance);
            MatchSetupGate.ApplyStartBlock(__instance);
        }
    }

    /// <summary>
    /// The backstop: even if something other than the greyed-out button triggers the start (a controller
    /// shortcut, another mod), a match with locked holes does not begin.
    /// </summary>
    [HarmonyPatch(typeof(MatchSetupMenu), nameof(MatchSetupMenu.StartOrCancelMatch))]
    internal static class PatchMenuStartOrCancelMatch
    {
        private static bool Prefix(MatchSetupMenu __instance)
        {
            string reason = MatchSetupGate.GetStartBlockReason(__instance);
            if (reason == null)
            {
                return true;
            }

            Plugin.Log.LogInfo($"[SBG-AP] Match start refused: {reason}");
            ApOverlay.Show(reason);
            return false;
        }
    }
}

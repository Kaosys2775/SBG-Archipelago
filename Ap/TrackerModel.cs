using System;
using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    internal enum TrackerRowKind
    {
        Header,

        Info,

        Progress,
    }

    /// <summary>
    /// Which page of the in-game tracker is showing. Each is a tab of the Achievements menu.
    /// </summary>
    internal enum TrackerView
    {
        /// <summary>Win conditions, unlocks and a summary of each course.</summary>
        Overview,

        /// <summary>The holes still to finish, with every check of each.</summary>
        Holes,

        Hints,
    }

    /// <summary>
    /// One line of the in-game tracker. The view only draws these; every decision about what to show is made here.
    /// </summary>
    internal sealed class TrackerRow
    {
        internal TrackerRow(TrackerRowKind kind, string title, string detail, int current, int required)
        {
            Kind = kind;
            Title = title;
            Detail = detail;
            Current = current;
            Required = required;
        }

        internal TrackerRowKind Kind { get; }

        internal string Title { get; }

        /// <summary>The second line, which may contain TextMeshPro colour tags.</summary>
        internal string Detail { get; }

        internal int Current { get; }

        internal int Required { get; }

        internal bool IsDone => Kind == TrackerRowKind.Progress && Required > 0 && Current >= Required;
    }

    /// <summary>
    /// Builds the tracker's rows from the seed, what has been unlocked, which checks are done and the hints.
    /// </summary>
    internal static class TrackerModel
    {
        internal const string DONE_COLOR = "#6CE07A";
        internal const string MISSING_COLOR = "#8A8A8A";

        private static readonly string[] TierNames = { "Par", "Birdie", "Eagle", "Albatross", "Condor" };
        private static readonly string[] WindNames = { "Off", "Moderate", "High", "Escalating" };
        private const string COMPLETE_NAME = "Complete";
        private const string SPEEDRUN_NAME = "Speedrun";
        private const string CHIP_IN_NAME = "Chip-in";

        /// <summary>
        /// The rows of one page.
        /// </summary>
        /// <param name="isChecked">Whether a location has been checked.</param>
        /// <param name="goals">Progress on each win condition.</param>
        internal static IReadOnlyList<TrackerRow> Build(
            TrackerView view,
            SlotSettings settings,
            UnlockState unlocks,
            Func<long, bool> isChecked,
            Func<int, bool> isHoleUnlocked,
            IReadOnlyList<GoalProgress> goals,
            IReadOnlyList<HintEntry> hints)
        {
            var rows = new List<TrackerRow>();
            switch (view)
            {
                case TrackerView.Holes:
                    AddHoles(rows, settings, isChecked, isHoleUnlocked);
                    break;
                case TrackerView.Hints:
                    AddHints(rows, hints);
                    break;
                default:
                    AddGoals(rows, settings, goals);
                    AddUnlocks(rows, settings, unlocks);
                    AddCourseSummaries(rows, settings, isChecked, isHoleUnlocked);
                    break;
            }

            return rows;
        }

        /// <summary>
        /// True for a hint that is not worth a line: filler, consumables, buffs and traps, which come by the hundred.
        /// </summary>
        internal static bool IsNoiseItem(string itemName)
        {
            ItemKind kind = ItemNames.Classify(itemName);
            return kind == ItemKind.Filler || kind == ItemKind.Buff || kind == ItemKind.Trap;
        }

        // ------------------------------------------------------------------ overview

        private static void AddGoals(List<TrackerRow> rows, SlotSettings settings, IReadOnlyList<GoalProgress> goals)
        {
            rows.Add(Header("Win conditions"));
            foreach (GoalProgress goal in goals ?? new List<GoalProgress>())
            {
                bool isUnderPar = goal.Goal == GoalType.UnderParTotal;
                int current = isUnderPar ? goal.UnderParTotal ?? 0 : goal.HolesDone;
                int required = isUnderPar ? settings.GoalUnderPar : goal.HolesRequired;
                string detail = FeedText.ForGoalProgress(
                    goal.Goal, goal.HolesDone, goal.HolesRequired, goal.UnderParTotal, settings.GoalUnderPar, settings.GoalScore);
                rows.Add(new TrackerRow(TrackerRowKind.Progress, GoalTitle(goal.Goal), detail, Math.Max(0, current), required));
            }
        }

        private static string GoalTitle(GoalType goal)
        {
            switch (goal)
            {
                case GoalType.AllHoles: return "Every hole";
                case GoalType.HoleCount: return "A number of holes";
                case GoalType.UnderParTotal: return "Strokes under par";
                case GoalType.AllChecks: return "Every check on a number of holes";
                default: return goal.ToString();
            }
        }

        private static void AddUnlocks(List<TrackerRow> rows, SlotSettings settings, UnlockState unlocks)
        {
            rows.Add(Header("Unlocks"));
            rows.Add(Info("Aim angles", settings.RestrictAngles ? AnglesText(unlocks) : "all angles (not restricted)"));
            rows.Add(Info("Power cap", PowerText(settings, unlocks)));
            rows.Add(Info("Player speed", SpeedText(settings, unlocks)));
            rows.Add(Info("Wind", WindText(settings, unlocks)));
            rows.Add(Info("Overcharge sidespin", SidespinText(settings, unlocks)));
            rows.Add(Info("Dive", settings.DiveMode == DiveMode.FromStart || unlocks.HasDive ? "unlocked" : "locked"));
            rows.Add(Info("Jump", settings.JumpMode == JumpMode.FromStart || unlocks.HasJump ? "unlocked" : "locked"));
            rows.Add(Info("Item boxes", BoxLockText(settings, unlocks)));
        }

        private static string AnglesText(UnlockState unlocks)
        {
            if (unlocks.HasFreeAim)
            {
                return "free aim (any angle)";
            }

            return string.Join(", ", unlocks.UnlockedAngles().Select(angle => angle + "°"));
        }

        private static string PowerText(SlotSettings settings, UnlockState unlocks)
        {
            return settings.RestrictPower
                ? unlocks.PowerCapPercent(settings.StartingPowerCap, settings.PowerCapIncrement) + "%"
                : "free (not restricted)";
        }

        private static string SpeedText(SlotSettings settings, UnlockState unlocks)
        {
            switch (settings.PlayerSpeedMode)
            {
                case RuleMode.Free:
                    return "free (not restricted)";
                case RuleMode.Locked:
                    return "100% (locked)";
                default:
                    return "up to " + RuleLimits.SpeedCapPercent(unlocks.PlayerSpeedSteps, settings.PlayerSpeedIncrement, settings.MaxPlayerSpeed) + "%";
            }
        }

        private static string WindText(SlotSettings settings, UnlockState unlocks)
        {
            switch (settings.WindMode)
            {
                case RuleMode.Free:
                    return "free (not restricted)";
                case RuleMode.Locked:
                    return "Low (locked)";
                default:
                    var names = new List<string> { "Low" };
                    for (int step = 0; step < WindNames.Length && step < unlocks.WindSteps; step++)
                    {
                        names.Add(WindNames[step]);
                    }

                    return string.Join(", ", names);
            }
        }

        private static string SidespinText(SlotSettings settings, UnlockState unlocks)
        {
            switch (settings.SidespinMode)
            {
                case RuleMode.Free:
                    return "free (the lobby decides)";
                case RuleMode.Locked:
                    return "always on";
                default:
                    return unlocks.HasOvercharge ? "can be turned off" : "on (find Overcharge Control)";
            }
        }

        private static string BoxLockText(SlotSettings settings, UnlockState unlocks)
        {
            if (settings.BoxLockMode == BoxLockMode.Off)
            {
                return "always work";
            }

            List<string> items = settings.HoleBoxItems.Where(item => !string.IsNullOrEmpty(item)).Distinct().ToList();
            int unlocked = items.Count(unlocks.IsBoxLockUnlocked);
            string what = settings.BoxLockMode == BoxLockMode.PerCourse ? "courses" : "holes";
            return $"unlocked on {unlocked} of {items.Count} {what}";
        }

        private static void AddCourseSummaries(
            List<TrackerRow> rows, SlotSettings settings, Func<long, bool> isChecked, Func<int, bool> isHoleUnlocked)
        {
            rows.Add(Header("Courses"));
            foreach (IGrouping<string, int> course in settings.HolesWithLocations.GroupBy(hole => CourseOf(settings, hole)))
            {
                int holes = 0;
                int unlockedHoles = 0;
                int finishedHoles = 0;
                int checksDone = 0;
                int checksTotal = 0;
                foreach (int hole in course)
                {
                    IReadOnlyList<long> ids = settings.ExpectedLocationsFor(hole);
                    int done = ids.Count(isChecked);
                    holes++;
                    unlockedHoles += isHoleUnlocked(hole) ? 1 : 0;
                    finishedHoles += done == ids.Count ? 1 : 0;
                    checksDone += done;
                    checksTotal += ids.Count;
                }

                string detail = $"{unlockedHoles} of {holes} holes unlocked, {finishedHoles} fully checked";
                rows.Add(new TrackerRow(TrackerRowKind.Progress, course.Key, detail, checksDone, checksTotal));
            }

            if (settings.IncludeDrivingRange)
            {
                bool done = isChecked(settings.DrivingRangeLocationId);
                rows.Add(new TrackerRow(TrackerRowKind.Progress, "Driving range", Colored(COMPLETE_NAME, done), done ? 1 : 0, 1));
            }
        }

        // ------------------------------------------------------------------ hints

        private static void AddHints(List<TrackerRow> rows, IReadOnlyList<HintEntry> hints)
        {
            List<HintEntry> useful = (hints ?? new List<HintEntry>()).Where(hint => !IsNoiseItem(hint.ItemName)).ToList();
            int hidden = (hints?.Count ?? 0) - useful.Count;
            List<HintEntry> open = useful.Where(hint => !hint.IsFound).OrderBy(hint => hint.ItemName, StringComparer.Ordinal).ToList();
            int found = useful.Count - open.Count;

            rows.Add(Header("Hints still to find"));
            if (open.Count == 0)
            {
                rows.Add(Info("No open hints", "Type !hint followed by an item name in the chat to ask for one."));
            }

            foreach (HintEntry hint in open)
            {
                string where = $"{hint.LocationName} in {hint.FindingPlayer}'s world";
                string entrance = string.IsNullOrEmpty(hint.Entrance) ? string.Empty : $" (via {hint.Entrance})";
                rows.Add(new TrackerRow(TrackerRowKind.Progress, hint.ItemName, Colored($"{where}{entrance}, for {hint.ReceivingPlayer}", false), 0, 1));
            }

            if (found > 0)
            {
                rows.Add(Info("Found", $"{found} hinted item{(found == 1 ? string.Empty : "s")} found"));
            }

            if (hidden > 0)
            {
                rows.Add(Info("Not shown", $"{hidden} hint{(hidden == 1 ? string.Empty : "s")} for filler, buffs and traps"));
            }
        }

        // ------------------------------------------------------------------ holes

        private static void AddHoles(List<TrackerRow> rows, SlotSettings settings, Func<long, bool> isChecked, Func<int, bool> isHoleUnlocked)
        {
            if (settings.IncludeDrivingRange && !isChecked(settings.DrivingRangeLocationId))
            {
                rows.Add(Header("Driving range"));
                rows.Add(new TrackerRow(TrackerRowKind.Progress, "Driving range", Colored(COMPLETE_NAME, false), 0, 1));
            }

            foreach (IGrouping<string, int> course in settings.HolesWithLocations.GroupBy(hole => CourseOf(settings, hole)))
            {
                int finished = 0;
                int locked = 0;
                var open = new List<TrackerRow>();
                foreach (int hole in course)
                {
                    TrackerRow row = HoleRow(settings, hole, isChecked, isHoleUnlocked(hole));
                    if (row.IsDone)
                    {
                        finished++;
                    }
                    else if (row.Title.EndsWith(LOCKED_SUFFIX))
                    {
                        locked++;
                    }
                    else
                    {
                        open.Add(row);
                    }
                }

                rows.Add(Header(course.Key));
                rows.AddRange(open);
                rows.Add(Info("Everything else", $"{finished} finished, {locked} locked"));
            }
        }

        private const string LOCKED_SUFFIX = " - locked";

        private static string CourseOf(SlotSettings settings, int hole)
        {
            return hole >= 0 && hole < settings.CourseOfHole.Count ? settings.CourseOfHole[hole] : "Holes";
        }

        private static TrackerRow HoleRow(SlotSettings settings, int hole, Func<long, bool> isChecked, bool isUnlocked)
        {
            IReadOnlyList<long> ids = settings.ExpectedLocationsFor(hole);
            List<string> names = CheckNames(settings, ids.Count);
            var parts = new List<string>();
            int done = 0;
            for (int index = 0; index < ids.Count; index++)
            {
                bool isDone = isChecked(ids[index]);
                done += isDone ? 1 : 0;
                parts.Add(Colored(names[index], isDone));
            }

            string title = HoleTitle(settings, hole);
            int par = hole < settings.HolePars.Count ? settings.HolePars[hole] : 0;
            string heading = par > 0 ? $"{title} (par {par})" : title;
            string detail = isUnlocked ? string.Join("   ", parts) : "Locked. " + string.Join("   ", parts);
            return new TrackerRow(TrackerRowKind.Progress, isUnlocked ? heading : heading + LOCKED_SUFFIX, detail, done, ids.Count);
        }

        // The label for each expected location, in the order SlotSettings.ExpectedLocationsFor lists them.
        private static List<string> CheckNames(SlotSettings settings, int count)
        {
            var names = new List<string> { COMPLETE_NAME };
            int styleCount = (settings.SpeedrunChecks ? 1 : 0) + (settings.ChipInChecks ? 1 : 0);
            int tierCount = count - 1 - styleCount;
            for (int tier = 0; tier < tierCount && tier < TierNames.Length; tier++)
            {
                names.Add(TierNames[tier]);
            }

            if (settings.SpeedrunChecks)
            {
                names.Add(SPEEDRUN_NAME);
            }

            if (settings.ChipInChecks)
            {
                names.Add(CHIP_IN_NAME);
            }

            return names;
        }

        private static string HoleTitle(SlotSettings settings, int hole)
        {
            bool hasName = hole >= 0 && hole < settings.HoleAccessItems.Count;
            return hasName ? ItemNames.HoleFromAccessItem(settings.HoleAccessItems[hole]) : $"Hole {hole + 1}";
        }

        private static string Colored(string text, bool isDone)
        {
            return $"<color={(isDone ? DONE_COLOR : MISSING_COLOR)}>{text}</color>";
        }

        private static TrackerRow Header(string title)
        {
            return new TrackerRow(TrackerRowKind.Header, title, string.Empty, 0, 0);
        }

        private static TrackerRow Info(string title, string detail)
        {
            return new TrackerRow(TrackerRowKind.Info, title, detail, 0, 0);
        }
    }
}

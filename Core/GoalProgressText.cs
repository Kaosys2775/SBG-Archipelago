using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The text the mod publishes in Archipelago's data storage so the tracker can show each win condition's progress.
    /// One entry per goal, joined with semicolons: <c>name=value/target:met</c>, for example
    /// <c>all_holes=12/81:0;total_under_par=9/9:1</c>. Pure logic with no game dependencies.
    /// </summary>
    internal static class GoalProgressText
    {
        private const char ENTRY_SEPARATOR = ';';

        /// <summary>
        /// The name a goal has in the YAML and in the published text.
        /// </summary>
        internal static string NameOf(GoalType goal)
        {
            switch (goal)
            {
                case GoalType.AllHoles: return "all_holes";
                case GoalType.HoleCount: return "hole_count";
                case GoalType.UnderParTotal: return "total_under_par";
                case GoalType.AllChecks: return "all_checks";
                default: return goal.ToString();
            }
        }

        /// <summary>
        /// One goal's entry.
        /// </summary>
        /// <param name="goal">Which win condition.</param>
        /// <param name="value">How far along it is: holes counted, or strokes under par.</param>
        /// <param name="target">What it needs: holes, or strokes under par.</param>
        /// <param name="isMet">Whether the goal is met.</param>
        internal static string Entry(GoalType goal, int value, int target, bool isMet)
        {
            return $"{NameOf(goal)}={value}/{target}:{(isMet ? 1 : 0)}";
        }

        /// <summary>
        /// All entries as the one string that is published.
        /// </summary>
        internal static string Join(IEnumerable<string> entries)
        {
            return string.Join(ENTRY_SEPARATOR.ToString(), entries);
        }
    }
}

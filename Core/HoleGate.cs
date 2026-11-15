using System;
using System.Collections.Generic;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Decides which holes the player may play. Pure logic with no game dependencies; the course of each hole comes
    /// from the seed's slot data so it does not depend on the game's display language.
    ///
    /// What counts as "unlocked by items" depends on the unlock mode (a hole's own item, or its course's item), so the
    /// caller supplies that as a function of the hole index and its course.
    /// </summary>
    internal static class HoleGate
    {
        private const int MAX_LISTED_LABELS = 5;

        /// <summary>
        /// The course a hole belongs to.
        /// </summary>
        /// <param name="holeGlobalIndex">The hole's global index in the game.</param>
        /// <param name="courseOfHole">Course names indexed by global index, from the slot data.</param>
        /// <returns>The course name, or null for an index the seed does not know about.</returns>
        internal static string CourseOf(int holeGlobalIndex, IReadOnlyList<string> courseOfHole)
        {
            bool known = courseOfHole != null && holeGlobalIndex >= 0 && holeGlobalIndex < courseOfHole.Count;
            return known ? courseOfHole[holeGlobalIndex] : null;
        }

        /// <summary>
        /// Whether a hole belongs to a course that is part of the seed, so it has a location.
        /// </summary>
        internal static bool IsHoleInSeed(int holeGlobalIndex, IReadOnlyList<string> courseOfHole, ISet<string> includedCourses)
        {
            string course = CourseOf(holeGlobalIndex, courseOfHole);
            return course != null && includedCourses.Contains(course);
        }

        /// <summary>
        /// Whether the player may play a hole right now.
        /// </summary>
        /// <param name="holeGlobalIndex">The hole's global index.</param>
        /// <param name="courseOfHole">Course names indexed by global index.</param>
        /// <param name="includedCourses">Courses that are part of the seed.</param>
        /// <param name="isUnlockedByItems">Given a hole index and its course, whether the received items unlock it.</param>
        /// <returns>
        /// True for holes the items unlock and for holes of courses left out of the seed (free play, no checks).
        /// False for everything else, including holes this seed has never heard of.
        /// </returns>
        internal static bool IsHoleUnlocked(
            int holeGlobalIndex,
            IReadOnlyList<string> courseOfHole,
            ISet<string> includedCourses,
            Func<int, string, bool> isUnlockedByItems)
        {
            string course = CourseOf(holeGlobalIndex, courseOfHole);
            if (course == null)
            {
                return false;
            }

            return !includedCourses.Contains(course) || isUnlockedByItems(holeGlobalIndex, course);
        }

        /// <summary>
        /// The distinct locked holes among the given ones, in the order they were given.
        /// </summary>
        internal static IReadOnlyList<int> LockedHoles(
            IEnumerable<int> holeGlobalIndices,
            IReadOnlyList<string> courseOfHole,
            ISet<string> includedCourses,
            Func<int, string, bool> isUnlockedByItems)
        {
            return holeGlobalIndices
                .Distinct()
                .Where(index => !IsHoleUnlocked(index, courseOfHole, includedCourses, isUnlockedByItems))
                .ToList();
        }

        /// <summary>
        /// A short explanation for why a match cannot start.
        /// </summary>
        /// <param name="lockedLabels">Readable names of what is locked: hole names, or course names.</param>
        internal static string DescribeBlocked(IReadOnlyList<string> lockedLabels)
        {
            string listed = string.Join(", ", lockedLabels.Take(MAX_LISTED_LABELS));
            int hidden = lockedLabels.Count - MAX_LISTED_LABELS;
            string more = hidden > 0 ? $" and {hidden} more" : string.Empty;
            return $"Archipelago: this course includes locked holes ({listed}{more}). "
                + "Remove them or pick holes you have unlocked.";
        }
    }
}

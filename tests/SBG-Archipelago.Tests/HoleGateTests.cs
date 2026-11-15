using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class HoleGateTests
    {
        // Holes 0-1 Coast, 2-3 Forest, 4 Desert.
        private static readonly string[] CourseOfHole = { "Coast", "Coast", "Forest", "Forest", "Desert" };

        private static readonly HashSet<string> AllCourses = new HashSet<string> { "Coast", "Forest", "Desert" };

        // Unlock a whole course at a time.
        private static bool CoastCourseOnly(int hole, string course) => course == "Coast";

        // Unlock individual holes: only holes 1 and 3.
        private static bool HolesOneAndThree(int hole, string course) => hole == 1 || hole == 3;

        [Fact]
        public void IsHoleUnlocked_CourseModeAndCourseUnlocked_ReturnsTrue()
        {
            Assert.True(HoleGate.IsHoleUnlocked(1, CourseOfHole, AllCourses, CoastCourseOnly));
        }

        [Fact]
        public void IsHoleUnlocked_CourseModeAndCourseLocked_ReturnsFalse()
        {
            Assert.False(HoleGate.IsHoleUnlocked(2, CourseOfHole, AllCourses, CoastCourseOnly));
        }

        [Fact]
        public void IsHoleUnlocked_IndividualModeOnlyOwnHoleCounts_ReturnsTrueOnlyForThatHole()
        {
            Assert.True(HoleGate.IsHoleUnlocked(1, CourseOfHole, AllCourses, HolesOneAndThree));
            Assert.False(HoleGate.IsHoleUnlocked(0, CourseOfHole, AllCourses, HolesOneAndThree));
            Assert.True(HoleGate.IsHoleUnlocked(3, CourseOfHole, AllCourses, HolesOneAndThree));
            Assert.False(HoleGate.IsHoleUnlocked(2, CourseOfHole, AllCourses, HolesOneAndThree));
        }

        [Fact]
        public void IsHoleUnlocked_CourseLeftOutOfTheSeed_IsFreePlay()
        {
            var onlyCoastInSeed = new HashSet<string> { "Coast" };

            Assert.True(HoleGate.IsHoleUnlocked(4, CourseOfHole, onlyCoastInSeed, (hole, course) => false));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(5)]
        [InlineData(999)]
        public void IsHoleUnlocked_IndexTheSeedDoesNotKnow_IsLocked(int index)
        {
            Assert.False(HoleGate.IsHoleUnlocked(index, CourseOfHole, AllCourses, (hole, course) => true));
        }

        [Fact]
        public void IsHoleUnlocked_NoCourseTable_IsLocked()
        {
            Assert.False(HoleGate.IsHoleUnlocked(0, null, AllCourses, (hole, course) => true));
        }

        [Fact]
        public void IsHoleInSeed_IncludedAndExcludedCourses_Differ()
        {
            var onlyCoastInSeed = new HashSet<string> { "Coast" };

            Assert.True(HoleGate.IsHoleInSeed(0, CourseOfHole, onlyCoastInSeed));
            Assert.False(HoleGate.IsHoleInSeed(2, CourseOfHole, onlyCoastInSeed));
            Assert.False(HoleGate.IsHoleInSeed(77, CourseOfHole, onlyCoastInSeed));
        }

        [Fact]
        public void LockedHoles_IndividualMode_ListsEachLockedHoleOnceInOrder()
        {
            IReadOnlyList<int> locked = HoleGate.LockedHoles(new[] { 4, 1, 0, 3, 0 }, CourseOfHole, AllCourses, HolesOneAndThree);

            Assert.Equal(new[] { 4, 0 }, locked);
        }

        [Fact]
        public void LockedHoles_OnlyUnlockedHoles_ReturnsEmpty()
        {
            Assert.Empty(HoleGate.LockedHoles(new[] { 1, 3 }, CourseOfHole, AllCourses, HolesOneAndThree));
        }

        [Fact]
        public void LockedHoles_UnknownHole_IsReportedLocked()
        {
            Assert.Equal(new[] { 42 }, HoleGate.LockedHoles(new[] { 42 }, CourseOfHole, AllCourses, HolesOneAndThree));
        }

        [Fact]
        public void DescribeBlocked_FewLabels_NamesThemAll()
        {
            string message = HoleGate.DescribeBlocked(new[] { "Cove", "Atoll" });

            Assert.Contains("Cove, Atoll", message);
            Assert.DoesNotContain("more", message);
        }

        [Fact]
        public void DescribeBlocked_ManyLabels_ShortensTheListAndCountsTheRest()
        {
            string message = HoleGate.DescribeBlocked(Enumerable.Range(1, 8).Select(number => $"Hole{number}").ToList());

            Assert.Contains("and 3 more", message);
            Assert.DoesNotContain("Hole8", message);
        }
    }
}

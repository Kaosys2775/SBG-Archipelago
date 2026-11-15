using System.Collections.Generic;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class HoleReportTests
    {
        private const long HOLE_OFFSET = 1000L;
        private const int HOLE = 5;
        private const int PAR_FOUR = 4;
        private const int ALL_TIERS = 5;

        // Par, birdie, eagle, albatross and condor offsets.
        private static readonly long[] TierOffsets = { 2000L, 3000L, 4000L, 5000L, 6000L };

        private static IReadOnlyList<long> Earn(int strokes, ScoreNeeded needed, int tierLimit, int par = PAR_FOUR)
        {
            return HoleReport.LocationsFor(HOLE, strokes, par, needed, tierLimit, par, HOLE_OFFSET, TierOffsets);
        }

        [Theory]
        [InlineData(3, 3)]
        [InlineData(4, 4)]
        [InlineData(5, 4)]
        [InlineData(6, 5)]
        [InlineData(7, 5)]
        public void TiersForPar_EachPar_HoldsCondorBackUntilParSix(int par, int expectedTiers)
        {
            Assert.Equal(expectedTiers, HoleReport.TiersForPar(par));
        }

        [Fact]
        public void LocationsFor_HoleInOneOnAParFive_HasNoCondorCheck()
        {
            // Par, birdie, eagle and albatross only: a condor on a par 5 would be a hole in one.
            Assert.Equal(new long[] { 1005, 2005, 3005, 4005, 5005 }, Earn(1, ScoreNeeded.Any, ALL_TIERS, par: 5));
        }

        [Fact]
        public void StyleLocation_EarnedAndEnabled_ReportsOffsetPlusHole()
        {
            Assert.Equal(7005L, HoleReport.StyleLocation(HOLE, true, true, 7000L));
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public void StyleLocation_NotEarnedOrNotInSeed_ReportsNothing(bool isEarned, bool isEnabled)
        {
            Assert.Null(HoleReport.StyleLocation(HOLE, isEarned, isEnabled, 7000L));
        }

        [Fact]
        public void LocationsFor_NoBonusAndAnyScore_ReportsOnlyTheBaseCheck()
        {
            Assert.Equal(new long[] { 1005 }, Earn(7, ScoreNeeded.Any, 0));
        }

        [Fact]
        public void LocationsFor_ParFinishWithAllTiers_ReportsBaseAndParOnly()
        {
            Assert.Equal(new long[] { 1005, 2005 }, Earn(4, ScoreNeeded.Any, ALL_TIERS));
        }

        [Fact]
        public void LocationsFor_Bogey_ReportsOnlyTheBaseCheck()
        {
            Assert.Equal(new long[] { 1005 }, Earn(5, ScoreNeeded.Any, ALL_TIERS));
        }

        [Fact]
        public void LocationsFor_BirdieFinish_AddsTheBirdieTier()
        {
            Assert.Equal(new long[] { 1005, 2005, 3005 }, Earn(3, ScoreNeeded.Any, ALL_TIERS));
        }

        [Fact]
        public void LocationsFor_EagleFinish_AddsEveryTierUpToEagle()
        {
            Assert.Equal(new long[] { 1005, 2005, 3005, 4005 }, Earn(2, ScoreNeeded.Any, ALL_TIERS));
        }

        [Fact]
        public void LocationsFor_TierLimitBelowTheScore_StopsAtTheLimit()
        {
            // An eagle, but the seed only has par and birdie bonuses.
            Assert.Equal(new long[] { 1005, 2005, 3005 }, Earn(2, ScoreNeeded.Any, 2));
        }

        [Fact]
        public void LocationsFor_HoleInOneOnAParFour_ReportsEveryTierThatExistsOnIt()
        {
            // A par 4 has par, birdie, eagle and albatross; a condor is not possible, so there is no condor check.
            Assert.Equal(new long[] { 1005, 2005, 3005, 4005, 5005 }, Earn(1, ScoreNeeded.Any, ALL_TIERS));
        }

        [Fact]
        public void LocationsFor_HoleInOneOnAParSix_ReportsAllFiveTiers()
        {
            Assert.Equal(new long[] { 1005, 2005, 3005, 4005, 5005, 6005 }, Earn(1, ScoreNeeded.Any, ALL_TIERS, par: 6));
        }

        [Fact]
        public void LocationsFor_HoleInOneOnAParThree_StopsAtEagle()
        {
            Assert.Equal(new long[] { 1005, 2005, 3005, 4005 }, Earn(1, ScoreNeeded.Any, ALL_TIERS, par: 3));
        }

        [Fact]
        public void LocationsFor_SeedParDiffersFromTheGamePar_FollowsTheSeedForWhichTiersExist()
        {
            // The game now says par 5 but the seed was made when this hole was par 3: only three tiers have locations.
            IReadOnlyList<long> earned = HoleReport.LocationsFor(HOLE, 1, 5, ScoreNeeded.Any, ALL_TIERS, 3, HOLE_OFFSET, TierOffsets);

            Assert.Equal(new long[] { 1005, 2005, 3005, 4005 }, earned);
        }

        [Fact]
        public void LocationsFor_HoleTheSeedHasNoParFor_ReportsNoBonusTiers()
        {
            IReadOnlyList<long> earned = HoleReport.LocationsFor(HOLE, 1, 4, ScoreNeeded.Any, ALL_TIERS, 0, HOLE_OFFSET, TierOffsets);

            Assert.Equal(new long[] { 1005 }, earned);
        }

        [Fact]
        public void LocationsFor_StrictBaseRequirementNotMetButBonusIs_ReportsOnlyTheBonus()
        {
            // Birdie needed for the base check; a par finish misses it but still earns the par bonus.
            Assert.Equal(new long[] { 2005 }, Earn(4, ScoreNeeded.Birdie, 1));
        }

        [Fact]
        public void LocationsFor_NothingEarned_ReturnsEmpty()
        {
            Assert.Empty(Earn(9, ScoreNeeded.Par, ALL_TIERS));
        }
    }
}

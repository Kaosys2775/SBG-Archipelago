using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class ScoreRuleTests
    {
        private const int PAR_FOUR = 4;

        [Theory]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(9)]
        public void IsMet_AnyNeeded_AlwaysTrue(int strokes)
        {
            Assert.True(ScoreRule.IsMet(ScoreNeeded.Any, strokes, PAR_FOUR));
        }

        [Theory]
        [InlineData(4, true)]
        [InlineData(3, true)]
        [InlineData(5, false)]
        public void IsMet_ParNeeded_RequiresParOrBetter(int strokes, bool expected)
        {
            Assert.Equal(expected, ScoreRule.IsMet(ScoreNeeded.Par, strokes, PAR_FOUR));
        }

        [Theory]
        [InlineData(3, true)]
        [InlineData(2, true)]
        [InlineData(4, false)]
        public void IsMet_BirdieNeeded_RequiresBirdieOrBetter(int strokes, bool expected)
        {
            Assert.Equal(expected, ScoreRule.IsMet(ScoreNeeded.Birdie, strokes, PAR_FOUR));
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        public void IsMet_EagleNeeded_RequiresEagleOrBetter(int strokes, bool expected)
        {
            Assert.Equal(expected, ScoreRule.IsMet(ScoreNeeded.Eagle, strokes, PAR_FOUR));
        }

        // The enum is internal to the mod, so the theory passes its numeric value (Par=1, Birdie=2, Eagle=3).
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void IsMet_HoleInOneOnParThree_SatisfiesEveryRequirement(int neededValue)
        {
            const int parThree = 3;
            Assert.True(ScoreRule.IsMet((ScoreNeeded)neededValue, 1, parThree));
        }

        [Fact]
        public void IsMet_EagleNeededOnParThreeWithTwoStrokes_ReturnsFalse()
        {
            // An eagle on a par 3 would be a hole in one, so two strokes is only a birdie.
            Assert.False(ScoreRule.IsMet(ScoreNeeded.Eagle, 2, 3));
        }

        [Theory]
        [InlineData(0, 4, true)]
        [InlineData(0, 5, false)]
        [InlineData(1, 3, true)]
        [InlineData(1, 4, false)]
        [InlineData(2, 2, true)]
        [InlineData(2, 3, false)]
        [InlineData(3, 1, true)]
        [InlineData(4, 1, true)]
        public void MeetsTier_StrokesOnAParFour_ReachesTheExpectedTiers(int tier, int strokes, bool expected)
        {
            Assert.Equal(expected, ScoreRule.MeetsTier(tier, strokes, PAR_FOUR));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(4)]
        public void MeetsTier_HoleInOne_ReachesEveryTier(int tier)
        {
            Assert.True(ScoreRule.MeetsTier(tier, 1, 3));
        }

        [Fact]
        public void MeetsTier_AlbatrossOnAParFiveInTwoStrokes_ReachesAlbatrossButNotCondor()
        {
            Assert.True(ScoreRule.MeetsTier(3, 2, 5));
            Assert.False(ScoreRule.MeetsTier(4, 2, 5));
        }

        [Fact]
        public void IsMet_PenaltyStrokesPushPastPar_ReturnsFalse()
        {
            // Four swings plus one penalty stroke is five strokes: over par on a par four.
            Assert.False(ScoreRule.IsMet(ScoreNeeded.Par, 5, PAR_FOUR));
        }
    }
}

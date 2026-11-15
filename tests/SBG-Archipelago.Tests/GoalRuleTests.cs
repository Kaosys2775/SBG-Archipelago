using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class GoalRuleTests
    {
        [Fact]
        public void RequiredHoles_AllHoles_IsEveryHoleInTheSeed()
        {
            Assert.Equal(81, GoalRule.RequiredHoles(GoalType.AllHoles, 40, 81));
        }

        [Fact]
        public void RequiredHoles_HoleCount_IsTheChosenNumber()
        {
            Assert.Equal(40, GoalRule.RequiredHoles(GoalType.HoleCount, 40, 81));
        }

        [Fact]
        public void RequiredHoles_HoleCountAboveThePool_IsClampedToTheHolesThereAre()
        {
            Assert.Equal(9, GoalRule.RequiredHoles(GoalType.HoleCount, 40, 9));
        }

        [Fact]
        public void RequiredHoles_EmptySeed_IsAtLeastOne()
        {
            Assert.Equal(1, GoalRule.RequiredHoles(GoalType.AllHoles, 40, 0));
        }

        [Theory]
        [InlineData(9, 10, false)]
        [InlineData(10, 10, true)]
        [InlineData(11, 10, true)]
        public void IsMet_Count_ComparedToRequired(int done, int required, bool expected)
        {
            Assert.Equal(expected, GoalRule.IsMet(done, required));
        }
    }
}

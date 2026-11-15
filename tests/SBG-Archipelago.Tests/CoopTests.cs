using SbgArchipelago.Ap;
using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class CoopTests
    {
        private const ulong HOST = 1UL;
        private const ulong TEAMMATE = 2UL;

        [Fact]
        public void HoleStyleFlags_AreKeptPerPlayer()
        {
            HoleStyleFlags.Reset(HOST);
            HoleStyleFlags.Reset(TEAMMATE);

            HoleStyleFlags.MarkSpeedrun(TEAMMATE);

            Assert.True(HoleStyleFlags.IsSpeedrun(TEAMMATE));
            Assert.False(HoleStyleFlags.IsSpeedrun(HOST));
            Assert.False(HoleStyleFlags.IsChipIn(TEAMMATE));
        }

        [Fact]
        public void HoleStyleFlags_Reset_ForgetsOnlyThatPlayer()
        {
            HoleStyleFlags.MarkChipIn(HOST);
            HoleStyleFlags.MarkChipIn(TEAMMATE);

            HoleStyleFlags.Reset(HOST);

            Assert.False(HoleStyleFlags.IsChipIn(HOST));
            Assert.True(HoleStyleFlags.IsChipIn(TEAMMATE));
            HoleStyleFlags.Reset(TEAMMATE);
        }

        [Theory]
        [InlineData(false, 5, true)]
        [InlineData(false, 0, false)]
        [InlineData(true, 5, false)]
        [InlineData(true, 0, false)]
        public void ShouldSkipBacklog_OnlyAFreshMachineJoiningAGameInProgress(bool hasSave, int checkedLocations, bool expected)
        {
            Assert.Equal(expected, LateJoinPolicy.ShouldSkipBacklog(hasSave, checkedLocations));
        }
    }
}

using System.Linq;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class TestProfileTests
    {
        [Fact]
        public void TryParse_AnglesAndCap_SortsAndAlwaysIncludesPutting()
        {
            bool ok = TestProfile.TryParse("60, 30", 20, out TestProfile profile, out string error);

            Assert.True(ok);
            Assert.Null(error);
            Assert.Equal(new[] { 0, 30, 60 }, profile.Angles.ToArray());
            Assert.Equal(20, profile.PowerCapPercent);
            Assert.False(profile.HasFreeAim);
        }

        [Fact]
        public void TryParse_Free_AllowsEveryAngle()
        {
            bool ok = TestProfile.TryParse("FREE", 100, out TestProfile profile, out _);

            Assert.True(ok);
            Assert.True(profile.HasFreeAim);
        }

        [Theory]
        [InlineData("61", 50)]
        [InlineData("abc", 50)]
        [InlineData("0,60", 0)]
        [InlineData("0,60", 101)]
        public void TryParse_BadInput_ReturnsFalseWithAnError(string angles, int cap)
        {
            bool ok = TestProfile.TryParse(angles, cap, out TestProfile profile, out string error);

            Assert.False(ok);
            Assert.Null(profile);
            Assert.False(string.IsNullOrEmpty(error));
        }

        [Fact]
        public void Describe_FixedAngles_ListsAnglesAndCap()
        {
            TestProfile.TryParse("0,60", 20, out TestProfile profile, out _);

            Assert.Equal("angles 0,60, power cap 20%", profile.Describe());
        }
    }
}

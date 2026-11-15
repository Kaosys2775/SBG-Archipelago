using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class WorldVersionCheckTests
    {
        [Theory]
        [InlineData("0.9.0")]
        [InlineData("0.9.7")]
        public void Check_SameMajorAndMinor_IsCompatible(string version)
        {
            Assert.Null(WorldVersionCheck.Check(version));
        }

        [Theory]
        [InlineData("0.8.0")]
        [InlineData("0.10.0")]
        [InlineData("1.9.0")]
        public void Check_DifferentMajorOrMinor_ExplainsTheMismatch(string version)
        {
            string message = WorldVersionCheck.Check(version);

            Assert.NotNull(message);
            Assert.Contains(version, message);
            Assert.Contains("0.9.x", message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("banana")]
        public void Check_UnreadableVersion_ReturnsAMessage(string version)
        {
            Assert.NotNull(WorldVersionCheck.Check(version));
        }
    }
}

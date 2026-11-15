using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class PowerScaleTests
    {
        [Theory]
        [InlineData(100, 1f)]
        [InlineData(40, 0.4f)]
        [InlineData(10, 0.1f)]
        public void Fraction_NormalCap_IsPercentOverOneHundred(int percent, float expected)
        {
            Assert.Equal(expected, PowerScale.Fraction(percent), 4);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Fraction_ZeroOrNegative_NeverReachesZero(int percent)
        {
            Assert.Equal(0.01f, PowerScale.Fraction(percent), 4);
        }

        [Fact]
        public void Fraction_AboveFullPower_IsCappedAtOne()
        {
            Assert.Equal(1f, PowerScale.Fraction(250), 4);
        }
    }
}

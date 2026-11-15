using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class NewAbilityTests
    {
        [Fact]
        public void Classify_DiveItem_IsDive()
        {
            Assert.Equal(ItemKind.Dive, ItemNames.Classify("Dive"));
        }

        [Fact]
        public void Apply_DiveItem_UnlocksDive()
        {
            var state = new UnlockState();
            Assert.False(state.HasDive);

            state.Apply("Dive");

            Assert.True(state.HasDive);
        }

        [Theory]
        [InlineData("Walking Only Trap", (int)TrapKind.WalkingOnly)]
        [InlineData("Pickpocket Trap", (int)TrapKind.Pickpocket)]
        [InlineData("Angle Lock Trap", (int)TrapKind.AngleLock)]
        public void TryFromItemName_NewTraps_AreRecognised(string name, int expected)
        {
            Assert.True(TrapKinds.TryFromItemName(name, out TrapKind kind));
            Assert.Equal((TrapKind)expected, kind);
            Assert.Equal(ItemKind.Trap, ItemNames.Classify(name));
        }

        [Fact]
        public void ForReceived_Dive_SaysItIsUnlocked()
        {
            Assert.Equal("Dive unlocked", FeedText.ForReceived(ItemKind.Dive, "Dive", "Me", true, 0));
        }
    }
}

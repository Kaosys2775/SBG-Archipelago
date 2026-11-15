using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class UnlockStateTests
    {
        private const int STARTING_CAP = 40;
        private const int INCREMENT = 10;

        [Fact]
        public void IsAngleUnlocked_NothingReceived_OnlyPuttingIsAllowed()
        {
            var state = new UnlockState();

            Assert.True(state.IsAngleUnlocked(0));
            Assert.False(state.IsAngleUnlocked(45));
        }

        [Fact]
        public void Apply_AngleItem_UnlocksThatAngleOnly()
        {
            var state = new UnlockState();

            state.Apply("Angle 45");

            Assert.True(state.IsAngleUnlocked(45));
            Assert.False(state.IsAngleUnlocked(30));
        }

        [Fact]
        public void Apply_FreeAim_UnlocksEveryAngle()
        {
            var state = new UnlockState();

            state.Apply("Free Aim");

            Assert.True(state.IsAngleUnlocked(37));
            Assert.True(state.HasFreeAim);
        }

        [Fact]
        public void PowerCapPercent_ThreeSteps_AddsIncrementPerStep()
        {
            var state = new UnlockState();
            for (int step = 0; step < 3; step++)
            {
                state.Apply("Progressive Power Cap");
            }

            Assert.Equal(70, state.PowerCapPercent(STARTING_CAP, INCREMENT));
        }

        [Fact]
        public void PowerCapPercent_ManySteps_NeverExceedsFullPower()
        {
            var state = new UnlockState();
            for (int step = 0; step < 20; step++)
            {
                state.Apply("Progressive Power Cap");
            }

            Assert.Equal(100, state.PowerCapPercent(STARTING_CAP, INCREMENT));
        }

        [Fact]
        public void Apply_CourseAndBoxItems_AreTrackedByName()
        {
            var state = new UnlockState();

            state.Apply("Coast Access");
            state.Apply("Item Box: Landmine");

            Assert.True(state.IsCourseUnlocked("Coast"));
            Assert.False(state.IsCourseUnlocked("Snow"));
            Assert.True(state.IsBoxItemUnlocked("Landmine"));
            Assert.False(state.IsBoxItemUnlocked("Railgun"));
        }

        [Fact]
        public void Apply_HoleAccessItem_UnlocksOnlyThatHole()
        {
            var state = new UnlockState();

            state.Apply("Hole Access: Coast 1 - Twin Beach");

            Assert.True(state.IsHoleAccessUnlocked("Hole Access: Coast 1 - Twin Beach"));
            Assert.False(state.IsHoleAccessUnlocked("Hole Access: Coast 2 - Long Beach"));
        }

        [Fact]
        public void IsCourseUnlocked_OnlyHoleItemsReceived_StaysLocked()
        {
            var state = new UnlockState();

            state.Apply("Hole Access: Coast 1 - Twin Beach");

            Assert.False(state.IsCourseUnlocked("Coast"));
        }

        [Fact]
        public void Apply_SameItemListTwice_GivesTheSameState()
        {
            string[] items = { "Angle 10", "Progressive Power Cap", "Progressive Power Cap", "Coast Access", "Free Aim" };
            var once = new UnlockState();
            foreach (string item in items)
            {
                once.Apply(item);
            }

            // A reconnect builds a fresh state from the full list, so replaying must not double count anything.
            var replayed = new UnlockState();
            foreach (string item in items)
            {
                replayed.Apply(item);
            }

            Assert.Equal(once.Summary(STARTING_CAP, INCREMENT), replayed.Summary(STARTING_CAP, INCREMENT));
            Assert.Equal(60, replayed.PowerCapPercent(STARTING_CAP, INCREMENT));
        }

        [Theory]
        [InlineData("Ice Block Trap")]
        [InlineData("Item Box Pickup")]
        [InlineData("Something New")]
        public void Apply_TrapFillerOrUnknown_ChangesNoState(string itemName)
        {
            var state = new UnlockState();
            string before = state.Summary(STARTING_CAP, INCREMENT);

            state.Apply(itemName);

            Assert.Equal(before, state.Summary(STARTING_CAP, INCREMENT));
        }
    }
}

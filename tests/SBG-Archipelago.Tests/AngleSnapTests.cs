using System.Collections.Generic;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class AngleSnapTests
    {
        private static readonly IReadOnlyList<int> PuttAndSixty = new[] { 0, 60 };
        private static readonly IReadOnlyList<int> Spread = new[] { 0, 10, 45, 60 };

        [Theory]
        [InlineData(60f, 0f)]
        [InlineData(0f, 60f)]
        public void Snap_RequestedAngleIsUnlocked_IsKeptAsIs(float requested, float current)
        {
            Assert.Equal(requested, AngleSnap.Snap(requested, current, PuttAndSixty));
        }

        [Fact]
        public void Snap_StepUpFromPutt_JumpsToNextUnlockedAngle()
        {
            // One degree up from 0 must not round back to 0, or 60 could never be reached.
            Assert.Equal(60f, AngleSnap.Snap(1f, 0f, PuttAndSixty));
        }

        [Fact]
        public void Snap_StepDownFromSixty_DropsToPutt()
        {
            Assert.Equal(0f, AngleSnap.Snap(59f, 60f, PuttAndSixty));
        }

        [Fact]
        public void Snap_SteppingUpThroughASpread_VisitsEachUnlockedAngleInOrder()
        {
            Assert.Equal(10f, AngleSnap.Snap(1f, 0f, Spread));
            Assert.Equal(45f, AngleSnap.Snap(11f, 10f, Spread));
            Assert.Equal(60f, AngleSnap.Snap(46f, 45f, Spread));
        }

        [Fact]
        public void Snap_SteppingDownThroughASpread_VisitsEachUnlockedAngleInOrder()
        {
            Assert.Equal(45f, AngleSnap.Snap(59f, 60f, Spread));
            Assert.Equal(10f, AngleSnap.Snap(44f, 45f, Spread));
            Assert.Equal(0f, AngleSnap.Snap(9f, 10f, Spread));
        }

        [Fact]
        public void Snap_PresetJumpToLockedAngleGoingUp_LandsOnNextUnlocked()
        {
            // The 45 preset is locked; from putting the player ends up on the next unlocked angle above it.
            Assert.Equal(60f, AngleSnap.Snap(45f, 0f, PuttAndSixty));
        }

        [Fact]
        public void Snap_PresetJumpToLockedAngleGoingDown_LandsOnNextUnlocked()
        {
            Assert.Equal(0f, AngleSnap.Snap(45f, 60f, PuttAndSixty));
        }

        [Fact]
        public void Snap_RequestAboveEveryUnlockedAngle_StaysAtTheHighest()
        {
            Assert.Equal(10f, AngleSnap.Snap(30f, 10f, new[] { 0, 10 }));
        }

        [Fact]
        public void Snap_AngleNotChangingButLocked_FallsToNearestUnlocked()
        {
            // For example the game's starting angle is 45 but only 0 and 60 are unlocked: nearest wins.
            Assert.Equal(60f, AngleSnap.Snap(45f, 45f, PuttAndSixty));
            Assert.Equal(0f, AngleSnap.Snap(20f, 20f, PuttAndSixty));
        }

        [Fact]
        public void Snap_TieBetweenTwoUnlockedAngles_GoesLower()
        {
            Assert.Equal(0f, AngleSnap.Snap(30f, 30f, PuttAndSixty));
        }

        [Fact]
        public void Snap_EmptyUnlockedList_ReturnsRequestedUnchanged()
        {
            Assert.Equal(25f, AngleSnap.Snap(25f, 0f, new int[0]));
        }
    }
}

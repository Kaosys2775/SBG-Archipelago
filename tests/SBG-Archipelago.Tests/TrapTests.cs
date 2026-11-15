using System;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class TrapKindsTests
    {
        [Theory]
        [InlineData("Ice Block Trap", "IceBlock")]
        [InlineData("Penalty Stroke Trap", "PenaltyStroke")]
        [InlineData("Ball Reset Trap", "BallReset")]
        [InlineData("Butterfingers Trap", "Butterfingers")]
        [InlineData("Mine Field Trap", "MineField")]
        [InlineData("High Wind Trap", "HighWind")]
        [InlineData("Flashbang Trap", "Flashbang")]
        public void TryFromItemName_KnownTrap_ReturnsItsKind(string itemName, string expectedKind)
        {
            Assert.True(TrapKinds.TryFromItemName(itemName, out TrapKind kind));
            Assert.Equal(expectedKind, kind.ToString());
        }

        [Theory]
        [InlineData("Banana Trap")]
        [InlineData("Item Box Pickup")]
        [InlineData("")]
        [InlineData(null)]
        public void TryFromItemName_UnknownName_ReturnsFalse(string itemName)
        {
            Assert.False(TrapKinds.TryFromItemName(itemName, out _));
        }

        [Fact]
        public void TryFromItemName_EveryTrapKind_HasAnItemName()
        {
            // Guards against adding a TrapKind without wiring up its item name.
            foreach (TrapKind kind in Enum.GetValues(typeof(TrapKind)))
            {
                // A buff's item name is its display name; a trap's has " Trap" on the end.
                string itemName = TrapKinds.DisplayName(kind) + (TrapKinds.IsBuff(kind) ? string.Empty : " Trap");
                Assert.True(TrapKinds.TryFromItemName(itemName, out TrapKind roundTrip), itemName);
                Assert.Equal(kind, roundTrip);
            }
        }

        [Theory]
        [InlineData("Ice Block Trap")]
        [InlineData("Flashbang Trap")]
        public void Classify_TrapItemName_IsATrapItem(string itemName)
        {
            Assert.Equal("Trap", ItemNames.Classify(itemName).ToString());
        }
    }

    public class TrapQueueTests
    {
        private const float GAP = 4f;
        private const int MAX_ATTEMPTS = 3;

        private static TrapQueue NewQueue() => new TrapQueue(GAP, MAX_ATTEMPTS);

        [Fact]
        public void TryTakeNext_EmptyQueue_ReturnsFalse()
        {
            Assert.False(NewQueue().TryTakeNext(100f, true, out _));
        }

        [Fact]
        public void TryTakeNext_GameNotReady_KeepsTheTrapWaiting()
        {
            TrapQueue queue = NewQueue();
            queue.Enqueue(TrapKind.IceBlock, "Ann");

            Assert.False(queue.TryTakeNext(10f, false, out _));
            Assert.Equal(1, queue.Count);
        }

        [Fact]
        public void TryTakeNext_ReadyGame_ReturnsTrapsInArrivalOrder()
        {
            TrapQueue queue = NewQueue();
            queue.Enqueue(TrapKind.IceBlock, "Ann");
            queue.Enqueue(TrapKind.Flashbang, "Bob");

            Assert.True(queue.TryTakeNext(10f, true, out PendingTrap first));
            Assert.True(queue.TryTakeNext(20f, true, out PendingTrap second));

            Assert.Equal(TrapKind.IceBlock, first.Kind);
            Assert.Equal("Ann", first.Sender);
            Assert.Equal(TrapKind.Flashbang, second.Kind);
        }

        [Fact]
        public void TryTakeNext_TwoTrapsCloseTogether_SpacesThemOut()
        {
            TrapQueue queue = NewQueue();
            queue.Enqueue(TrapKind.IceBlock, "Ann");
            queue.Enqueue(TrapKind.Flashbang, "Bob");

            Assert.True(queue.TryTakeNext(10f, true, out _));
            Assert.False(queue.TryTakeNext(11f, true, out _));
            Assert.False(queue.TryTakeNext(13.9f, true, out _));
            Assert.True(queue.TryTakeNext(14f, true, out _));
        }

        [Fact]
        public void Requeue_FailedTrap_GoesBackToTheFrontWithAnAttemptCounted()
        {
            TrapQueue queue = NewQueue();
            queue.Enqueue(TrapKind.BallReset, "Ann");
            queue.Enqueue(TrapKind.Flashbang, "Bob");
            queue.TryTakeNext(10f, true, out PendingTrap failed);

            Assert.True(queue.Requeue(failed));
            Assert.True(queue.TryTakeNext(20f, true, out PendingTrap retried));

            Assert.Equal(TrapKind.BallReset, retried.Kind);
            Assert.Equal(1, retried.Attempts);
        }

        [Fact]
        public void Requeue_TooManyFailures_DropsTheTrap()
        {
            TrapQueue queue = NewQueue();
            queue.Enqueue(TrapKind.IceBlock, "Ann");
            queue.TryTakeNext(0f, true, out PendingTrap trap);

            Assert.True(queue.Requeue(trap));
            queue.TryTakeNext(10f, true, out trap);
            Assert.True(queue.Requeue(trap));
            queue.TryTakeNext(20f, true, out trap);
            Assert.False(queue.Requeue(trap));
            Assert.Equal(0, queue.Count);
        }
    }
}

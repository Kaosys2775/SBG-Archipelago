using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class FeedTextTests
    {
        [Fact]
        public void ForReceived_HoleAccessFromSelf_NamesTheHole()
        {
            Assert.Equal(
                "Hole unlocked: Coast 3 - Cove",
                FeedText.ForReceived(ItemKind.HoleAccess, "Hole Access: Coast 3 - Cove", "Tester", true, 0));
        }

        [Fact]
        public void ForReceived_ItemFromAnotherPlayer_AddsWhoSentIt()
        {
            string text = FeedText.ForReceived(ItemKind.FreeAim, "Free Aim", "Ann", false, 0);

            Assert.Equal("Free Aim unlocked: aim at any angle (from Ann)", text);
        }

        [Fact]
        public void ForReceived_Angle_ShowsDegrees()
        {
            Assert.Equal("Aim angle unlocked: 45°", FeedText.ForReceived(ItemKind.Angle, "Angle 45", "T", true, 0));
        }

        [Fact]
        public void ForReceived_PowerCap_ShowsTheNewCap()
        {
            Assert.Equal("Power cap raised to 30%", FeedText.ForReceived(ItemKind.PowerCap, "Progressive Power Cap", "T", true, 30));
        }

        [Fact]
        public void ForReceived_BoxItem_UsesReadableItemName()
        {
            Assert.Equal(
                "Item boxes can now give: Rocket Launcher",
                FeedText.ForReceived(ItemKind.BoxItem, "Item Box: RocketLauncher", "T", true, 0));
        }

        [Fact]
        public void ForReceived_Course_NamesTheCourse()
        {
            Assert.Equal("Course unlocked: Snow", FeedText.ForReceived(ItemKind.Course, "Snow Access", "T", true, 0));
        }

        [Theory]
        [InlineData("Filler", "Item Box Pickup")]
        [InlineData("Trap", "Ice Block Trap")]
        public void ForReceived_FillerAndTraps_AnnounceThemselvesLaterSoThereIsNoFeedLine(string kindName, string itemName)
        {
            ItemKind kind = kindName == "Filler" ? ItemKind.Filler : ItemKind.Trap;

            Assert.Null(FeedText.ForReceived(kind, itemName, "T", true, 0));
        }

        [Fact]
        public void ForReceived_UnknownItem_StillSaysSomething()
        {
            Assert.Equal("Received: Banana", FeedText.ForReceived(ItemKind.Unknown, "Banana", "T", true, 0));
        }

        [Theory]
        [InlineData("Coffee", "Coffee")]
        [InlineData("RocketLauncher", "Rocket Launcher")]
        [InlineData("JumboBurger", "Jumbo Burger")]
        [InlineData("FlashCamera", "Flash Camera")]
        [InlineData("", "")]
        public void FriendlyItemType_SplitsCamelCaseIntoWords(string input, string expected)
        {
            Assert.Equal(expected, FeedText.FriendlyItemType(input));
        }

        // The enums are internal, so the theory data carries them as ints.
        [Theory]
        [InlineData((int)ItemKind.HoleAccess, (int)FeedTone.Hole)]
        [InlineData((int)ItemKind.Course, (int)FeedTone.Hole)]
        [InlineData((int)ItemKind.Angle, (int)FeedTone.Item)]
        [InlineData((int)ItemKind.PowerCap, (int)FeedTone.Item)]
        [InlineData((int)ItemKind.BoxItem, (int)FeedTone.Item)]
        [InlineData((int)ItemKind.Trap, (int)FeedTone.Trap)]
        [InlineData((int)ItemKind.Filler, (int)FeedTone.Info)]
        public void ToneFor_EachKind_GetsItsColourGroup(int kind, int expected)
        {
            Assert.Equal((FeedTone)expected, FeedText.ToneFor((ItemKind)kind));
        }

        [Fact]
        public void ForSent_NamesTheItemAndTheReceiver()
        {
            Assert.Equal("Sent Power Cap to Ann", FeedText.ForSent("Power Cap", "Ann"));
        }

        [Fact]
        public void ForBatch_ReportsTheCount()
        {
            Assert.Contains("23", FeedText.ForBatch(23));
        }
    }

    public class DeathLinkPolicyTests
    {
        private const float COOLDOWN = 5f;
        private const float SUPPRESS = 8f;

        private static DeathLinkPolicy NewPolicy() => new DeathLinkPolicy(COOLDOWN, SUPPRESS);

        [Fact]
        public void TryAcceptReceived_AnotherPlayersDeath_IsAccepted()
        {
            Assert.True(NewPolicy().TryAcceptReceived(10f, "Ann", "Tester"));
        }

        [Fact]
        public void TryAcceptReceived_OwnDeathComingBack_IsIgnored()
        {
            Assert.False(NewPolicy().TryAcceptReceived(10f, "Tester", "Tester"));
        }

        [Fact]
        public void TryAcceptReceived_TwoInQuickSuccession_OnlyTheFirstCounts()
        {
            DeathLinkPolicy policy = NewPolicy();

            Assert.True(policy.TryAcceptReceived(10f, "Ann", "Tester"));
            Assert.False(policy.TryAcceptReceived(12f, "Bob", "Tester"));
            Assert.True(policy.TryAcceptReceived(15.1f, "Bob", "Tester"));
        }

        [Fact]
        public void TryAcceptSend_FirstDeath_IsSent()
        {
            Assert.True(NewPolicy().TryAcceptSend(10f));
        }

        [Fact]
        public void TryAcceptSend_TwoDeathsWithinTheCooldown_OnlyTheFirstIsSent()
        {
            DeathLinkPolicy policy = NewPolicy();

            Assert.True(policy.TryAcceptSend(10f));
            Assert.False(policy.TryAcceptSend(14f));
            Assert.True(policy.TryAcceptSend(15f));
        }

        [Fact]
        public void TryAcceptSend_RightAfterActingOnAReceivedDeathLink_IsSuppressed()
        {
            DeathLinkPolicy policy = NewPolicy();
            policy.TryAcceptReceived(10f, "Ann", "Tester");

            // The respawn this caused must not be broadcast back.
            Assert.False(policy.TryAcceptSend(12f));
            Assert.False(policy.TryAcceptSend(17.9f));
            Assert.True(policy.TryAcceptSend(18f));
        }
    }
}

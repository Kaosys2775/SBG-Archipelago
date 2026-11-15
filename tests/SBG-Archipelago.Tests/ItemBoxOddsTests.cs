using System.Linq;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class ItemBoxOddsTests
    {
        private static readonly bool[] AllUnlocked = { true, true, true, true };

        [Fact]
        public void EffectiveWeights_EverythingUnlocked_IsThePoolUnchanged()
        {
            float[] pool = { 30f, 30f, 30f, 30f };

            var weights = ItemBoxOdds.EffectiveWeights(pool, AllUnlocked, new float[] { 1f, 1f, 1f, 1f });

            Assert.Equal(pool, weights.ToArray());
            Assert.Equal(25f, ItemBoxOdds.PercentOf(weights, 0));
        }

        [Fact]
        public void EffectiveWeights_SomeLocked_RenormalisesOverTheUnlockedOnes()
        {
            float[] pool = { 60f, 20f, 15f, 5f };
            bool[] allowed = { true, true, false, false };

            var weights = ItemBoxOdds.EffectiveWeights(pool, allowed, null);

            Assert.Equal(75f, ItemBoxOdds.PercentOf(weights, 0));
            Assert.Equal(25f, ItemBoxOdds.PercentOf(weights, 1));
            Assert.Equal(0f, ItemBoxOdds.PercentOf(weights, 2));
        }

        [Fact]
        public void EffectiveWeights_UnlockedItemsAreNotInThisPool_UsesTheOtherPoolsInstead()
        {
            // This pool only has items 0 and 1, but the player only unlocked items 2 and 3, which other pools hold.
            float[] pool = { 50f, 50f, 0f, 0f };
            float[] allPools = { 100f, 100f, 30f, 10f };
            bool[] allowed = { false, false, true, true };

            var weights = ItemBoxOdds.EffectiveWeights(pool, allowed, allPools);

            Assert.Equal(75f, ItemBoxOdds.PercentOf(weights, 2));
            Assert.Equal(25f, ItemBoxOdds.PercentOf(weights, 3));
        }

        [Fact]
        public void EffectiveWeights_NoFallbackAndNothingUnlockedInThePool_GivesNothing()
        {
            float[] pool = { 50f, 50f, 0f, 0f };
            bool[] allowed = { false, false, true, true };

            var weights = ItemBoxOdds.EffectiveWeights(pool, allowed, null);

            Assert.All(Enumerable.Range(0, 4), index => Assert.Equal(0f, ItemBoxOdds.PercentOf(weights, index)));
        }

        [Fact]
        public void EffectiveWeights_UnlockedItemsAreInNoPoolAtAll_GivesNothing()
        {
            float[] pool = { 50f, 50f, 0f, 0f };
            float[] allPools = { 100f, 100f, 0f, 0f };
            bool[] allowed = { false, false, true, true };

            var weights = ItemBoxOdds.EffectiveWeights(pool, allowed, allPools);

            Assert.Equal(0f, ItemBoxOdds.PercentOf(weights, 2));
        }
    }
}

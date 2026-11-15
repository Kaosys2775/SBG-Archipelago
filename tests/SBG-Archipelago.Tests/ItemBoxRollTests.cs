using System.Collections.Generic;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class ItemBoxRollTests
    {
        private const string FALLBACK = "Coffee";

        private static List<KeyValuePair<string, float>> Pool(params (string Item, float Weight)[] entries)
        {
            var list = new List<KeyValuePair<string, float>>();
            foreach ((string item, float weight) in entries)
            {
                list.Add(new KeyValuePair<string, float>(item, weight));
            }

            return list;
        }

        [Fact]
        public void Pick_EverythingAllowed_FollowsTheWeights()
        {
            List<KeyValuePair<string, float>> pool = Pool(("A", 1f), ("B", 3f));

            // Total weight 4: rolls below 0.25 land on A, the rest on B.
            Assert.Equal("A", ItemBoxRoll.Pick(pool, _ => true, 0.24f, FALLBACK));
            Assert.Equal("B", ItemBoxRoll.Pick(pool, _ => true, 0.26f, FALLBACK));
            Assert.Equal("B", ItemBoxRoll.Pick(pool, _ => true, 0.99f, FALLBACK));
        }

        [Fact]
        public void Pick_LockedEntries_AreNeverChosen()
        {
            List<KeyValuePair<string, float>> pool = Pool(("A", 5f), ("B", 1f), ("C", 1f));

            for (float roll = 0f; roll < 1f; roll += 0.05f)
            {
                Assert.NotEqual("A", ItemBoxRoll.Pick(pool, item => item != "A", roll, FALLBACK));
            }
        }

        [Fact]
        public void Pick_LockedEntries_ShareTheOddsOfTheRemainingOnesByWeight()
        {
            List<KeyValuePair<string, float>> pool = Pool(("A", 5f), ("B", 1f), ("C", 3f));

            // Without A the weights are B=1, C=3, so B covers the first quarter of the range.
            Assert.Equal("B", ItemBoxRoll.Pick(pool, item => item != "A", 0.2f, FALLBACK));
            Assert.Equal("C", ItemBoxRoll.Pick(pool, item => item != "A", 0.3f, FALLBACK));
        }

        [Fact]
        public void Pick_NothingAllowed_ReturnsTheFallback()
        {
            Assert.Equal(FALLBACK, ItemBoxRoll.Pick(Pool(("A", 1f), ("B", 1f)), _ => false, 0.5f, FALLBACK));
        }

        [Fact]
        public void Pick_EmptyPool_ReturnsTheFallback()
        {
            Assert.Equal(FALLBACK, ItemBoxRoll.Pick(Pool(), _ => true, 0.5f, FALLBACK));
        }

        [Fact]
        public void Pick_ZeroWeightEntries_AreSkippedEvenWhenAllowed()
        {
            Assert.Equal("B", ItemBoxRoll.Pick(Pool(("A", 0f), ("B", 1f)), _ => true, 0.0f, FALLBACK));
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(1f)]
        [InlineData(7f)]
        public void Pick_RollOutsideTheRange_StillReturnsAnAllowedEntry(float roll)
        {
            string picked = ItemBoxRoll.Pick(Pool(("A", 1f), ("B", 1f)), _ => true, roll, FALLBACK);

            Assert.Contains(picked, new[] { "A", "B" });
        }
    }
}

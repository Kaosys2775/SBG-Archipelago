using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using SbgArchipelago.Ap;

using Xunit;

namespace SbgArchipelago.Tests
{
    public sealed class ApSaveStoreTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "sbg-ap-tests-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        private static ApSave SampleSave(string seed = "seed123", string slot = "Tester")
        {
            return new ApSave
            {
                Seed = seed,
                Slot = slot,
                ProcessedItemCount = 5,
                ReceivedItems = new List<string> { "Angle 60", "Coast Access" },
                PendingLocations = new List<long> { 5988352, 5988400 },
                SlotData = new Dictionary<string, object> { ["score_needed"] = 1L, ["world_version"] = "0.1.0" },
            };
        }

        [Fact]
        public void Load_NothingSaved_ReturnsNull()
        {
            Assert.Null(new ApSaveStore(folder).Load("seed123", "Tester"));
        }

        [Fact]
        public void Save_ThenLoad_RoundTripsEveryField()
        {
            var store = new ApSaveStore(folder);

            store.Save(SampleSave());
            ApSave loaded = store.Load("seed123", "Tester");

            Assert.NotNull(loaded);
            Assert.Equal(5, loaded.ProcessedItemCount);
            Assert.Equal(new[] { "Angle 60", "Coast Access" }, loaded.ReceivedItems);
            Assert.Equal(new long[] { 5988352, 5988400 }, loaded.PendingLocations);
            Assert.Equal(1L, Convert.ToInt64(loaded.SlotData["score_needed"]));
        }

        [Fact]
        public void Load_DifferentSeedOrSlot_DoesNotSeeOtherSaves()
        {
            var store = new ApSaveStore(folder);
            store.Save(SampleSave());

            Assert.Null(store.Load("otherseed", "Tester"));
            Assert.Null(store.Load("seed123", "Someone Else"));
        }

        [Fact]
        public void LoadLastSession_AfterTwoSaves_ReturnsTheMostRecent()
        {
            var store = new ApSaveStore(folder);
            store.Save(SampleSave("seedA", "Tester"));
            store.Save(SampleSave("seedB", "Tester"));

            Assert.Equal("seedB", store.LoadLastSession().Seed);
        }

        [Fact]
        public void LoadLastSession_NoSessions_ReturnsNull()
        {
            Assert.Null(new ApSaveStore(folder).LoadLastSession());
        }

        [Fact]
        public void Save_SlotNameWithIllegalFileCharacters_StillSavesAndLoads()
        {
            var store = new ApSaveStore(folder);

            store.Save(SampleSave("seed123", "Player: <One>/Two?"));

            Assert.NotNull(store.Load("seed123", "Player: <One>/Two?"));
        }

        [Fact]
        public void Load_DamagedFile_ReturnsNullInsteadOfThrowing()
        {
            var store = new ApSaveStore(folder);
            store.Save(SampleSave());
            string path = Directory.GetFiles(folder, "seed123_Tester.json").Single();
            File.WriteAllText(path, "{ this is not json");

            Assert.Null(store.Load("seed123", "Tester"));
        }

        [Fact]
        public void Save_Overwrite_LeavesNoTemporaryFiles()
        {
            var store = new ApSaveStore(folder);

            store.Save(SampleSave());
            store.Save(SampleSave());

            Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        }
    }
}

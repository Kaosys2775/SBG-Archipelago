using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class GoalAndBuffTests
    {
        [Fact]
        public void BestHolesTotal_FewerHolesThanNeeded_IsNull()
        {
            Assert.Null(GoalRule.BestHolesTotal(new[] { 2, 1 }, 3));
        }

        [Fact]
        public void BestHolesTotal_MoreHolesThanNeeded_AddsOnlyTheBest()
        {
            // The best three of -1, 2, 3, 0, 1 are 3 + 2 + 1.
            Assert.Equal(6, GoalRule.BestHolesTotal(new[] { -1, 2, 3, 0, 1 }, 3));
        }

        [Fact]
        public void BestHolesTotal_OverParHolesAreCounted_WhenTheyAreAmongTheBest()
        {
            Assert.Equal(-3, GoalRule.BestHolesTotal(new[] { -1, -2 }, 2));
        }

        [Theory]
        [InlineData((int)GoalType.UnderParTotal, 18, 81, 18)]
        [InlineData((int)GoalType.AllChecks, 36, 81, 36)]
        [InlineData((int)GoalType.AllChecks, 36, 20, 20)]
        public void RequiredHoles_CountGoals_UseTheChosenNumberClampedToThePool(int goal, int count, int pool, int expected)
        {
            Assert.Equal(expected, GoalRule.RequiredHoles((GoalType)goal, count, pool));
        }

        [Fact]
        public void Join_SeveralGoals_MakesTheStringTheTrackerParses()
        {
            string text = GoalProgressText.Join(new[]
            {
                GoalProgressText.Entry(GoalType.AllHoles, 12, 81, false),
                GoalProgressText.Entry(GoalType.UnderParTotal, 9, 9, true),
            });

            Assert.Equal("all_holes=12/81:0;total_under_par=9/9:1", text);
        }

        [Theory]
        [InlineData((int)GoalType.AllHoles, "all_holes")]
        [InlineData((int)GoalType.HoleCount, "hole_count")]
        [InlineData((int)GoalType.UnderParTotal, "total_under_par")]
        [InlineData((int)GoalType.AllChecks, "all_checks")]
        public void NameOf_EachGoal_MatchesTheYamlName(int goal, string expected)
        {
            Assert.Equal(expected, GoalProgressText.NameOf((GoalType)goal));
        }

        [Fact]
        public void Classify_BuffNames_AreBuffs()
        {
            foreach (string name in new[] { "Mulligan", "Speed Boost", "Magnet Shield", "Power Surge", "Giant Burger" })
            {
                Assert.Equal(ItemKind.Buff, ItemNames.Classify(name));
                Assert.True(TrapKinds.TryFromItemName(name, out TrapKind kind));
                Assert.True(TrapKinds.IsBuff(kind), name);
            }
        }

        [Theory]
        [InlineData("Inverse Controls Trap")]
        [InlineData("Inverted Mouse Trap")]
        [InlineData("Flipped Meter Trap")]
        public void TryFromItemName_ControlTraps_AreTrapsNotBuffs(string name)
        {
            Assert.True(TrapKinds.TryFromItemName(name, out TrapKind kind));
            Assert.False(TrapKinds.IsBuff(kind));
            Assert.Equal(ItemKind.Trap, ItemNames.Classify(name));
        }

        [Fact]
        public void Apply_JumpItem_UnlocksJump()
        {
            var state = new UnlockState();
            Assert.False(state.HasJump);

            state.Apply("Jump");

            Assert.True(state.HasJump);
            Assert.Equal(ItemKind.Jump, ItemNames.Classify("Jump"));
        }

        [Fact]
        public void ExpectedLocationsFor_DefaultStyleSeed_ListsHoleTiersSpeedrunAndChipIn()
        {
            SlotSettings settings = SlotSettings.Parse(Slot(parOfHoleOne: 4, bonusChecks: 4, speedrun: true, chipIn: true));

            // Hole 1 is a par 4: the hole, 4 score tiers, a speedrun and a chip-in.
            IReadOnlyList<long> expected = settings.ExpectedLocationsFor(1);

            Assert.Equal(new long[] { 1001, 2001, 3001, 4001, 5001, 7001, 8001 }, expected.ToArray());
        }

        [Fact]
        public void ExpectedLocationsFor_ParFiveWithoutCondorOrStyleChecks_HasNoCondor()
        {
            SlotSettings settings = SlotSettings.Parse(Slot(parOfHoleOne: 5, bonusChecks: 5, speedrun: false, chipIn: false));

            // A par 5 has no condor even though the seed allows every tier.
            Assert.Equal(new long[] { 1001, 2001, 3001, 4001, 5001 }, settings.ExpectedLocationsFor(1).ToArray());
        }

        private static Dictionary<string, object> Slot(int parOfHoleOne, int bonusChecks, bool speedrun, bool chipIn) => new Dictionary<string, object>
        {
            ["world_version"] = "0.8.0",
            ["score_needed"] = 0L,
            ["driving_range_location_id"] = 999L,
            ["hole_location_id_offset"] = 1000L,
            ["include_driving_range"] = true,
            ["starting_power_cap"] = 20L,
            ["power_cap_increment"] = 10L,
            ["course_of_hole"] = new List<string> { "Coast", "Coast" },
            ["included_courses"] = new List<string> { "Coast" },
            ["unlock_mode"] = 0L,
            ["item_box_mode"] = 1L,
            ["death_link"] = false,
            ["bonus_checks"] = (long)bonusChecks,
            ["bonus_tier_id_offsets"] = new List<long> { 2000L, 3000L, 4000L, 5000L, 6000L },
            ["hole_pars"] = new List<long> { 4L, parOfHoleOne },
            ["jump_unlock"] = 0L,
            ["control_trap_seconds"] = 45L,
            ["power_surge_seconds"] = 30L,
            ["goal_under_par"] = 9L,
            ["dive_unlock"] = 0L,
            ["par_time"] = true,
            ["solo_item_pool"] = 3L,
            ["walking_only_trap_seconds"] = 60L,
            ["angle_lock_trap_seconds"] = 60L,
            ["goals"] = new List<long> { 0L },
            ["goal_progress_key"] = "sbg_goal_progress_1",
            ["goal_hole_count"] = 40L,
            ["goal_score"] = 1L,
            ["speedrun_checks"] = speedrun,
            ["chip_in_checks"] = chipIn,
            ["speedrun_location_id_offset"] = 7000L,
            ["chip_in_location_id_offset"] = 8000L,
            ["hole_access_items"] = new List<string> { "a", "b" },
        };
    }
}

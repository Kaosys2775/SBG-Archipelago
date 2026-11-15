using System;
using System.Collections.Generic;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class SlotSettingsTests
    {
        // Slot data arrives as parsed JSON, so integers are long and booleans are bool.
        private static Dictionary<string, object> ValidSlotData() => new Dictionary<string, object>
        {
            ["world_version"] = "0.1.0",
            ["score_needed"] = 2L,
            ["driving_range_location_id"] = 6004736L,
            ["hole_location_id_offset"] = 6004737L,
            ["include_driving_range"] = true,
            ["starting_power_cap"] = 40L,
            ["power_cap_increment"] = 10L,
            ["course_of_hole"] = new List<string> { "Coast", "Coast", "Forest" },
            ["included_courses"] = new List<string> { "Coast", "Forest" },
            ["unlock_mode"] = 0L,
            ["item_box_mode"] = 1L,
            ["death_link"] = true,
            ["bonus_checks"] = 5L,
            ["bonus_tier_id_offsets"] = new List<long> { 7000L, 8000L, 9000L, 10000L, 11000L },
            ["hole_pars"] = new List<long> { 4L, 5L, 3L },
            ["jump_unlock"] = 0L,
            ["control_trap_seconds"] = 45L,
            ["power_surge_seconds"] = 30L,
            ["goal_under_par"] = 9L,
            ["dive_unlock"] = 1L,
            ["par_time"] = true,
            ["solo_item_pool"] = 3L,
            ["walking_only_trap_seconds"] = 60L,
            ["angle_lock_trap_seconds"] = 45L,
            ["goals"] = new List<long> { 1L, 2L },
            ["goal_progress_key"] = "sbg_goal_progress_1",
            ["goal_hole_count"] = 2L,
            ["goal_score"] = 1L,
            ["speedrun_checks"] = true,
            ["chip_in_checks"] = false,
            ["speedrun_location_id_offset"] = 6000000L,
            ["chip_in_location_id_offset"] = 6001000L,
            ["hole_access_items"] = new List<string> { "Hole Access: Coast 1 - A", "Hole Access: Coast 2 - B", "Hole Access: Forest 1 - C" },
        };

        [Fact]
        public void Parse_ValidSlotData_ReadsEveryValue()
        {
            SlotSettings settings = SlotSettings.Parse(ValidSlotData());

            Assert.Equal("0.1.0", settings.WorldVersion);
            Assert.Equal(ScoreNeeded.Birdie, settings.ScoreNeeded);
            Assert.Equal(6004736L, settings.DrivingRangeLocationId);
            Assert.Equal(6004737L, settings.HoleLocationIdOffset);
            Assert.True(settings.IncludeDrivingRange);
            Assert.Equal(40, settings.StartingPowerCap);
            Assert.Equal(10, settings.PowerCapIncrement);
            Assert.Equal(new[] { "Coast", "Coast", "Forest" }, settings.CourseOfHole);
            Assert.Contains("Forest", settings.IncludedCourses);
            Assert.Equal(UnlockMode.IndividualHoles, settings.UnlockMode);
            Assert.Equal(ItemBoxMode.UnlockedOnly, settings.ItemBoxMode);
            Assert.True(settings.DeathLink);
            Assert.Equal(BonusChecks.Condor, settings.BonusChecks);
            Assert.Equal(new long[] { 7000L, 8000L, 9000L, 10000L, 11000L }, settings.BonusTierIdOffsets);
            Assert.Equal(new[] { 4, 5, 3 }, settings.HolePars);
            Assert.Equal(JumpMode.FromStart, settings.JumpMode);
            Assert.Equal(45, settings.ControlTrapSeconds);
            Assert.Equal(30, settings.PowerSurgeSeconds);
            Assert.Equal(9, settings.GoalUnderPar);
            Assert.Equal(DiveMode.AsItem, settings.DiveMode);
            Assert.True(settings.ParTime);
            Assert.Equal(3, settings.SoloItemPool);
            Assert.Equal(60, settings.WalkingOnlyTrapSeconds);
            Assert.Equal(45, settings.AngleLockTrapSeconds);
            Assert.Equal(new[] { GoalType.HoleCount, GoalType.UnderParTotal }, settings.Goals);
            Assert.Equal("sbg_goal_progress_1", settings.GoalProgressKey);
            Assert.Equal(ScoreNeeded.Par, settings.GoalScore);
            Assert.Equal(3, settings.HolesInSeed);
            Assert.Equal(2, settings.RequiredHolesFor(GoalType.HoleCount));
            Assert.Equal(3, settings.RequiredHolesFor(GoalType.AllHoles));
            Assert.True(settings.SpeedrunChecks);
            Assert.False(settings.ChipInChecks);
            Assert.Equal(6000000L, settings.SpeedrunLocationIdOffset);
            Assert.Equal(6001000L, settings.ChipInLocationIdOffset);
            Assert.Equal("Hole Access: Coast 2 - B", settings.HoleAccessItems[1]);
        }

        [Fact]
        public void Parse_WholeCoursesValue_ReadsTheMode()
        {
            Dictionary<string, object> slotData = ValidSlotData();
            slotData["unlock_mode"] = 1L;

            Assert.Equal(UnlockMode.WholeCourses, SlotSettings.Parse(slotData).UnlockMode);
        }

        [Fact]
        public void Parse_ListsReadBackFromJson_WorkLikePlainLists()
        {
            // A save file round trip turns lists into JSON arrays; they must parse the same way.
            string json = "{\"world_version\":\"0.1.0\",\"score_needed\":0,\"driving_range_location_id\":1,"
                + "\"hole_location_id_offset\":2,\"include_driving_range\":true,\"starting_power_cap\":20,"
                + "\"power_cap_increment\":10,\"course_of_hole\":[\"Coast\",\"Snow\"],\"included_courses\":[\"Coast\"],"
                + "\"unlock_mode\":1,\"item_box_mode\":0,\"death_link\":false,\"bonus_checks\":2,\"bonus_tier_id_offsets\":[5988352,5989352],"
                + "\"hole_pars\":[4,5],\"jump_unlock\":0,\"control_trap_seconds\":45,\"power_surge_seconds\":30,\"goal_under_par\":9,\"dive_unlock\":1,\"par_time\":true,\"solo_item_pool\":3,"
                + "\"walking_only_trap_seconds\":60,\"angle_lock_trap_seconds\":60,\"goals\":[0],\"goal_progress_key\":\"sbg_goal_progress_1\",\"goal_hole_count\":40,\"goal_score\":1,\"speedrun_checks\":true,\"chip_in_checks\":true,"
                + "\"speedrun_location_id_offset\":6000000,\"chip_in_location_id_offset\":6001000,\"hole_access_items\":[\"a\",\"b\"]}";
            var slotData = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(json);

            SlotSettings settings = SlotSettings.Parse(slotData);

            Assert.Equal(new[] { "Coast", "Snow" }, settings.CourseOfHole);
            Assert.Single(settings.IncludedCourses);
        }

        [Theory]
        [InlineData("score_needed")]
        [InlineData("driving_range_location_id")]
        [InlineData("hole_location_id_offset")]
        [InlineData("include_driving_range")]
        [InlineData("starting_power_cap")]
        [InlineData("power_cap_increment")]
        [InlineData("course_of_hole")]
        [InlineData("included_courses")]
        [InlineData("unlock_mode")]
        [InlineData("item_box_mode")]
        [InlineData("death_link")]
        [InlineData("bonus_checks")]
        [InlineData("bonus_tier_id_offsets")]
        [InlineData("hole_pars")]
        [InlineData("jump_unlock")]
        [InlineData("control_trap_seconds")]
        [InlineData("power_surge_seconds")]
        [InlineData("goal_under_par")]
        [InlineData("dive_unlock")]
        [InlineData("par_time")]
        [InlineData("solo_item_pool")]
        [InlineData("walking_only_trap_seconds")]
        [InlineData("angle_lock_trap_seconds")]
        [InlineData("goals")]
        [InlineData("goal_progress_key")]
        [InlineData("goal_hole_count")]
        [InlineData("goal_score")]
        [InlineData("speedrun_checks")]
        [InlineData("chip_in_checks")]
        [InlineData("speedrun_location_id_offset")]
        [InlineData("chip_in_location_id_offset")]
        [InlineData("hole_access_items")]
        public void Parse_MissingRequiredKey_ThrowsWithKeyNameInMessage(string key)
        {
            Dictionary<string, object> slotData = ValidSlotData();
            slotData.Remove(key);

            var exception = Assert.Throws<InvalidOperationException>(() => SlotSettings.Parse(slotData));
            Assert.Contains(key, exception.Message);
        }

        [Fact]
        public void Parse_MissingWorldVersion_StillParses()
        {
            Dictionary<string, object> slotData = ValidSlotData();
            slotData.Remove("world_version");

            Assert.Null(SlotSettings.Parse(slotData).WorldVersion);
        }
    }
}

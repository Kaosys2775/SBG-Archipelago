using System;
using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// The seed's settings, read from the slot data the apworld sends on login.
    /// </summary>
    internal sealed class SlotSettings
    {
        private const string KEY_WORLD_VERSION = "world_version";
        private const string KEY_SCORE_NEEDED = "score_needed";
        private const string KEY_DRIVING_RANGE_ID = "driving_range_location_id";
        private const string KEY_HOLE_ID_OFFSET = "hole_location_id_offset";
        private const string KEY_INCLUDE_DRIVING_RANGE = "include_driving_range";
        private const string KEY_STARTING_POWER_CAP = "starting_power_cap";
        private const string KEY_POWER_CAP_INCREMENT = "power_cap_increment";
        private const string KEY_COURSE_OF_HOLE = "course_of_hole";
        private const string KEY_INCLUDED_COURSES = "included_courses";
        private const string KEY_DEATH_LINK = "death_link";
        private const string KEY_BONUS_CHECKS = "bonus_checks";

        internal bool DeathLink { get; private set; }
        private const string KEY_BONUS_TIER_OFFSETS = "bonus_tier_id_offsets";
        private const string KEY_HOLE_PARS = "hole_pars";
        private const string KEY_JUMP_UNLOCK = "jump_unlock";
        private const string KEY_CONTROL_TRAP_SECONDS = "control_trap_seconds";
        private const string KEY_POWER_SURGE_SECONDS = "power_surge_seconds";
        private const string KEY_GOAL_UNDER_PAR = "goal_under_par";
        private const string KEY_DIVE_UNLOCK = "dive_unlock";

        /// <summary>
        /// Whether jumping is available from the start or has to be unlocked with the Jump item.
        /// </summary>
        internal JumpMode JumpMode { get; private set; }

        /// <summary>
        /// How long the Inverse Controls, Inverted Mouse and Flipped Meter traps last, in seconds.
        /// </summary>
        internal int ControlTrapSeconds { get; private set; }

        /// <summary>
        /// How long a Power Surge buff lasts, in seconds.
        /// </summary>
        internal int PowerSurgeSeconds { get; private set; }

        internal int GoalUnderPar { get; private set; }

        /// <summary>
        /// Every location a hole has in this seed: the hole itself, its score tiers and, if the seed has them, its speedrun
        /// and chip-in checks. This is what "all checks on a hole" means for the all_checks goal.
        /// </summary>
        internal IReadOnlyList<long> ExpectedLocationsFor(int holeGlobalIndex)
        {
            var ids = new List<long> { HoleLocationIdOffset + holeGlobalIndex };
            int seedPar = holeGlobalIndex >= 0 && holeGlobalIndex < HolePars.Count ? HolePars[holeGlobalIndex] : 0;
            int tiers = Math.Min(Math.Min((int)BonusChecks, HoleReport.TiersForPar(seedPar)), BonusTierIdOffsets.Count);
            for (int tier = 0; tier < tiers; tier++)
            {
                ids.Add(BonusTierIdOffsets[tier] + holeGlobalIndex);
            }

            if (SpeedrunChecks)
            {
                ids.Add(SpeedrunLocationIdOffset + holeGlobalIndex);
            }

            if (ChipInChecks)
            {
                ids.Add(ChipInLocationIdOffset + holeGlobalIndex);
            }

            return ids;
        }
        private const string KEY_PAR_TIME = "par_time";
        private const string KEY_SIDESPIN_MODE = "sidespin_mode";
        private const string KEY_BOX_LOCK_MODE = "box_lock_mode";
        private const string KEY_BOX_ITEM_TYPES = "box_item_types";

        // Game 1.5.0 types. Apworlds older than 0.11.3 have no unlock item for them.
        private static readonly string[] LaterBoxTypes = { "Fireball", "Switcheroo", "Wall" };
        private const string KEY_HOLE_BOX_ITEMS = "hole_box_items";
        private const string KEY_SOLO_ITEM_WEIGHTS = "solo_item_weights";
        private const string KEY_RESTRICT_ANGLES = "restrict_angles";
        private const string KEY_RESTRICT_POWER = "restrict_power";
        private const string KEY_RESTRICT_HOLES = "restrict_holes";
        private const string KEY_WIND_MODE = "wind_mode";
        private const string KEY_PLAYER_SPEED_MODE = "player_speed_mode";
        private const string KEY_PLAYER_SPEED_INCREMENT = "player_speed_increment";
        private const string KEY_MAX_PLAYER_SPEED = "max_player_speed";
        private const string KEY_SOLO_ITEM_POOL = "solo_item_pool";
        private const string KEY_WALKING_TRAP_SECONDS = "walking_only_trap_seconds";
        private const string KEY_ANGLE_LOCK_TRAP_SECONDS = "angle_lock_trap_seconds";
        private const string KEY_GOALS = "goals";
        private const string KEY_GOAL_PROGRESS = "goal_progress_key";

        /// <summary>
        /// Whether diving is available from the start or has to be unlocked with the Dive item.
        /// </summary>
        internal DiveMode DiveMode { get; private set; }

        /// <summary>
        /// How the game's Par Time Per Hole rule is handled: forced on, forced off, or left to the lobby.
        /// </summary>
        internal ParTimeMode ParTime { get; private set; }

        /// <summary>
        /// How the Overcharge Sidespin rule is handled: on until the Overcharge Control item (progressive), always on, or free.
        /// </summary>
        internal RuleMode SidespinMode { get; private set; }

        internal BoxLockMode BoxLockMode { get; private set; }

        /// <summary>
        /// The item types the seed has unlock items for. Any other type is never locked.
        /// </summary>
        internal ISet<string> LockableBoxTypes { get; private set; }

        /// <summary>
        /// The item that unlocks the boxes on each hole, indexed by global index; empty where boxes are not locked.
        /// </summary>
        internal IReadOnlyList<string> HoleBoxItems { get; private set; }

        /// <summary>
        /// The seed's odds for the custom solo item pool, by item type name. Items left out keep the average of the game's pools.
        /// </summary>
        internal IReadOnlyDictionary<string, int> SoloItemWeights { get; private set; }

        /// <summary>
        /// Whether aim angles are locked until found. When false every angle is free.
        /// </summary>
        internal bool RestrictAngles { get; private set; }

        /// <summary>
        /// Whether swing power is capped until Progressive Power Cap items are found. When false the lobby decides.
        /// </summary>
        internal bool RestrictPower { get; private set; }

        /// <summary>
        /// Whether holes (or courses) are locked until found. When false every hole can be played.
        /// </summary>
        internal bool RestrictHoles { get; private set; }

        internal RuleMode WindMode { get; private set; }

        internal RuleMode PlayerSpeedMode { get; private set; }

        /// <summary>
        /// Percent each Progressive Player Speed item adds to the highest allowed speed.
        /// </summary>
        internal int PlayerSpeedIncrement { get; private set; }

        /// <summary>
        /// The highest player speed in percent, once every Progressive Player Speed item is found.
        /// </summary>
        internal int MaxPlayerSpeed { get; private set; }

        /// <summary>
        /// The item pool (1 = in the lead, up to 4) item boxes use when the player is alone in the lobby.
        /// </summary>
        internal int SoloItemPool { get; private set; }

        /// <summary>
        /// How long a Walking Only trap lasts, in seconds.
        /// </summary>
        internal int WalkingOnlyTrapSeconds { get; private set; }

        /// <summary>
        /// How long an Angle Lock trap lasts, in seconds.
        /// </summary>
        internal int AngleLockTrapSeconds { get; private set; }
        private const string KEY_GOAL_HOLE_COUNT = "goal_hole_count";
        private const string KEY_GOAL_SCORE = "goal_score";
        private const string KEY_SPEEDRUN_CHECKS = "speedrun_checks";

        /// <summary>
        /// The win conditions the seed has chosen. The game is won when every one of them is met.
        /// </summary>
        internal IReadOnlyList<GoalType> Goals { get; private set; }

        /// <summary>
        /// The Archipelago data storage key the goal progress is published under, for the tracker.
        /// </summary>
        internal string GoalProgressKey { get; private set; }

        internal int GoalHoleCount { get; private set; }

        /// <summary>
        /// How well a hole must be played to count towards the goal.
        /// </summary>
        internal ScoreNeeded GoalScore { get; private set; }

        /// <summary>
        /// How many holes the seed has locations for, which is every hole of an included course.
        /// </summary>
        internal int HolesInSeed => CourseOfHole.Count(course => IncludedCourses.Contains(course));

        internal int RequiredHolesFor(GoalType goal) => GoalRule.RequiredHoles(goal, GoalHoleCount, HolesInSeed);

        /// <summary>
        /// The Archipelago slot data's hole locations, in the order of the holes of included courses.
        /// </summary>
        internal IEnumerable<int> HolesWithLocations =>
            Enumerable.Range(0, CourseOfHole.Count).Where(index => IncludedCourses.Contains(CourseOfHole[index]));

        private const string KEY_CHIP_IN_CHECKS = "chip_in_checks";
        private const string KEY_SPEEDRUN_OFFSET = "speedrun_location_id_offset";
        private const string KEY_CHIP_IN_OFFSET = "chip_in_location_id_offset";

        internal bool SpeedrunChecks { get; private set; }

        internal bool ChipInChecks { get; private set; }

        /// <summary>
        /// Added to a hole's global index to get its speedrun location ID.
        /// </summary>
        internal long SpeedrunLocationIdOffset { get; private set; }

        /// <summary>
        /// Added to a hole's global index to get its chip-in location ID.
        /// </summary>
        internal long ChipInLocationIdOffset { get; private set; }
        private const string KEY_ITEM_BOX_MODE = "item_box_mode";

        /// <summary>
        /// The highest score tier that has a bonus check in the seed.
        /// </summary>
        internal BonusChecks BonusChecks { get; private set; }

        /// <summary>
        /// Added to a hole's global index to get a tier's bonus location ID, starting with par.
        /// </summary>
        internal IReadOnlyList<long> BonusTierIdOffsets { get; private set; }

        /// <summary>
        /// Each hole's par when the seed was made, indexed by global index. It decides which bonus tiers exist.
        /// </summary>
        internal IReadOnlyList<int> HolePars { get; private set; }
        private const string KEY_UNLOCK_MODE = "unlock_mode";

        internal ItemBoxMode ItemBoxMode { get; private set; }
        private const string KEY_HOLE_ACCESS_ITEMS = "hole_access_items";

        /// <summary>
        /// Whether holes are unlocked one by one or a whole course at a time.
        /// </summary>
        internal UnlockMode UnlockMode { get; private set; }

        /// <summary>
        /// The access item name for every hole, indexed by the hole's global index.
        /// </summary>
        internal IReadOnlyList<string> HoleAccessItems { get; private set; }

        /// <summary>
        /// The course of every hole, indexed by the hole's global index.
        /// </summary>
        internal IReadOnlyList<string> CourseOfHole { get; private set; }

        /// <summary>
        /// Courses that are part of the seed. Holes of other courses have no location and are free to play.
        /// </summary>
        internal ISet<string> IncludedCourses { get; private set; }

        internal string WorldVersion { get; private set; }

        /// <summary>
        /// Power cap (percent of full power) before any Progressive Power Cap item.
        /// </summary>
        internal int StartingPowerCap { get; private set; }

        /// <summary>
        /// Percent each Progressive Power Cap item adds to the cap.
        /// </summary>
        internal int PowerCapIncrement { get; private set; }

        internal ScoreNeeded ScoreNeeded { get; private set; }

        internal long DrivingRangeLocationId { get; private set; }

        /// <summary>
        /// Added to a hole's global index to get its location ID.
        /// </summary>
        internal long HoleLocationIdOffset { get; private set; }

        internal bool IncludeDrivingRange { get; private set; }

        /// <summary>
        /// Reads the settings from raw slot data.
        /// </summary>
        /// <param name="slotData">The slot data dictionary from the login response.</param>
        /// <exception cref="InvalidOperationException">A required key is missing, which means the apworld and mod versions do not match.</exception>
        internal static SlotSettings Parse(IDictionary<string, object> slotData)
        {
            return new SlotSettings
            {
                WorldVersion = Read(slotData, KEY_WORLD_VERSION)?.ToString(),
                ScoreNeeded = (ScoreNeeded)Convert.ToInt32(Require(slotData, KEY_SCORE_NEEDED)),
                DrivingRangeLocationId = Convert.ToInt64(Require(slotData, KEY_DRIVING_RANGE_ID)),
                HoleLocationIdOffset = Convert.ToInt64(Require(slotData, KEY_HOLE_ID_OFFSET)),
                IncludeDrivingRange = Convert.ToBoolean(Require(slotData, KEY_INCLUDE_DRIVING_RANGE)),
                StartingPowerCap = Convert.ToInt32(Require(slotData, KEY_STARTING_POWER_CAP)),
                PowerCapIncrement = Convert.ToInt32(Require(slotData, KEY_POWER_CAP_INCREMENT)),
                CourseOfHole = ReadStrings(Require(slotData, KEY_COURSE_OF_HOLE)),
                IncludedCourses = new HashSet<string>(ReadStrings(Require(slotData, KEY_INCLUDED_COURSES))),
                DeathLink = Convert.ToBoolean(Require(slotData, KEY_DEATH_LINK)),
                BonusChecks = (BonusChecks)Convert.ToInt32(Require(slotData, KEY_BONUS_CHECKS)),
                BonusTierIdOffsets = ReadStrings(Require(slotData, KEY_BONUS_TIER_OFFSETS)).Select(long.Parse).ToList(),
                HolePars = ReadStrings(Require(slotData, KEY_HOLE_PARS)).Select(int.Parse).ToList(),
                JumpMode = (JumpMode)Convert.ToInt32(Require(slotData, KEY_JUMP_UNLOCK)),
                ControlTrapSeconds = Convert.ToInt32(Require(slotData, KEY_CONTROL_TRAP_SECONDS)),
                PowerSurgeSeconds = Convert.ToInt32(Require(slotData, KEY_POWER_SURGE_SECONDS)),
                GoalUnderPar = Convert.ToInt32(Require(slotData, KEY_GOAL_UNDER_PAR)),
                DiveMode = (DiveMode)Convert.ToInt32(Require(slotData, KEY_DIVE_UNLOCK)),
                ParTime = (ParTimeMode)Convert.ToInt32(Require(slotData, KEY_PAR_TIME)),
                SidespinMode = (RuleMode)Convert.ToInt32(Require(slotData, KEY_SIDESPIN_MODE)),
                BoxLockMode = (BoxLockMode)Convert.ToInt32(Require(slotData, KEY_BOX_LOCK_MODE)),
                HoleBoxItems = ReadStrings(Require(slotData, KEY_HOLE_BOX_ITEMS)),
                LockableBoxTypes = ReadBoxTypes(Read(slotData, KEY_BOX_ITEM_TYPES)),
                SoloItemWeights = ReadWeights(Require(slotData, KEY_SOLO_ITEM_WEIGHTS)),
                RestrictAngles = Convert.ToBoolean(Require(slotData, KEY_RESTRICT_ANGLES)),
                RestrictPower = Convert.ToBoolean(Require(slotData, KEY_RESTRICT_POWER)),
                RestrictHoles = Convert.ToBoolean(Require(slotData, KEY_RESTRICT_HOLES)),
                WindMode = (RuleMode)Convert.ToInt32(Require(slotData, KEY_WIND_MODE)),
                PlayerSpeedMode = (RuleMode)Convert.ToInt32(Require(slotData, KEY_PLAYER_SPEED_MODE)),
                PlayerSpeedIncrement = Convert.ToInt32(Require(slotData, KEY_PLAYER_SPEED_INCREMENT)),
                MaxPlayerSpeed = Convert.ToInt32(Require(slotData, KEY_MAX_PLAYER_SPEED)),
                SoloItemPool = Convert.ToInt32(Require(slotData, KEY_SOLO_ITEM_POOL)),
                WalkingOnlyTrapSeconds = Convert.ToInt32(Require(slotData, KEY_WALKING_TRAP_SECONDS)),
                AngleLockTrapSeconds = Convert.ToInt32(Require(slotData, KEY_ANGLE_LOCK_TRAP_SECONDS)),
                Goals = ReadStrings(Require(slotData, KEY_GOALS)).Select(id => (GoalType)int.Parse(id)).ToList(),
                GoalProgressKey = Require(slotData, KEY_GOAL_PROGRESS).ToString(),
                GoalHoleCount = Convert.ToInt32(Require(slotData, KEY_GOAL_HOLE_COUNT)),
                GoalScore = (ScoreNeeded)Convert.ToInt32(Require(slotData, KEY_GOAL_SCORE)),
                SpeedrunChecks = Convert.ToBoolean(Require(slotData, KEY_SPEEDRUN_CHECKS)),
                ChipInChecks = Convert.ToBoolean(Require(slotData, KEY_CHIP_IN_CHECKS)),
                SpeedrunLocationIdOffset = Convert.ToInt64(Require(slotData, KEY_SPEEDRUN_OFFSET)),
                ChipInLocationIdOffset = Convert.ToInt64(Require(slotData, KEY_CHIP_IN_OFFSET)),
                ItemBoxMode = (ItemBoxMode)Convert.ToInt32(Require(slotData, KEY_ITEM_BOX_MODE)),
                UnlockMode = (UnlockMode)Convert.ToInt32(Require(slotData, KEY_UNLOCK_MODE)),
                HoleAccessItems = ReadStrings(Require(slotData, KEY_HOLE_ACCESS_ITEMS)),
            };
        }

        private static HashSet<string> ReadBoxTypes(object value)
        {
            return new HashSet<string>(value != null ? ReadStrings(value) : HintResolver.BoxItemTypes.Except(LaterBoxTypes));
        }

        // Lists arrive as arrays of JSON tokens when read from the server or a save file, and as plain lists in tests.
        private static List<string> ReadStrings(object value)
        {
            var list = new List<string>();
            foreach (object item in (System.Collections.IEnumerable)value)
            {
                list.Add(item.ToString());
            }

            return list;
        }

        // The weights arrive as a JSON object from the server or a save file, and as a plain dictionary in tests.
        private static Dictionary<string, int> ReadWeights(object value)
        {
            var weights = new Dictionary<string, int>();
            if (value is System.Collections.IDictionary dictionary)
            {
                foreach (System.Collections.DictionaryEntry entry in dictionary)
                {
                    weights[entry.Key.ToString()] = Convert.ToInt32(entry.Value is Newtonsoft.Json.Linq.JValue token ? token.Value : entry.Value);
                }
            }
            else if (value is Newtonsoft.Json.Linq.JObject jsonObject)
            {
                foreach (KeyValuePair<string, Newtonsoft.Json.Linq.JToken> pair in jsonObject)
                {
                    weights[pair.Key] = (int)pair.Value;
                }
            }

            return weights;
        }

        private static object Read(IDictionary<string, object> slotData, string key)
        {
            return slotData != null && slotData.TryGetValue(key, out object value) ? value : null;
        }

        private static object Require(IDictionary<string, object> slotData, string key)
        {
            return Read(slotData, key)
                ?? throw new InvalidOperationException(
                    $"Slot data is missing '{key}'. The apworld and the mod are different versions; install matching ones.");
        }
    }
}

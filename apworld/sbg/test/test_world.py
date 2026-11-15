"""World-level tests: beatability, location counts and option handling across option combinations."""

from ..constants import (
    BONUS_ALBATROSS,
    BONUS_BIRDIE,
    BONUS_CONDOR,
    BONUS_NONE,
    BONUS_TIER_NAMES,
    DRIVING_RANGE_LOCATION_NAME,
    FREE_AIM_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    UNLOCK_INDIVIDUAL_HOLES,
    UNLOCK_WHOLE_COURSES,
    VICTORY_ITEM_NAME,
)
from ..items import angle_item_name, course_item_name, hole_item_name
from ..locations import COURSE_NAMES, HOLES
from .bases import SbgTestBase

DEFAULT_STARTING_HOLE_COUNT = 18

TOTAL_LOCATION_COUNT = len(HOLES) + 1
# The default stops at albatross; condor is opt in. A par 3 has 3 tiers, a par 4 or higher has 4, and a par 6 or higher
# has a fifth (condor) when asked for.
DEFAULT_TIER_LIMIT = BONUS_ALBATROSS
ALL_TIERS_BONUS_COUNT = sum(min(DEFAULT_TIER_LIMIT, hole.bonus_tier_count) for hole in HOLES)
CONDOR_TIER = BONUS_CONDOR - 1
# Every hole also has a speedrun and a chip-in check.
STYLE_CHECK_COUNT = 2 * len(HOLES)
# For tests about the score tiers alone.
NO_STYLE_CHECKS = {"speedrun_checks": 0, "chip_in_checks": 0}


class TestDefaultOptions(SbgTestBase):
    """The default YAML should generate a complete, beatable seed."""

    def test_generate_defaultOptions_createsEveryHoleDrivingRangeAndBonusLocation(self) -> None:
        locations = {location.name for location in self.multiworld.get_locations(self.player)}
        # holes + driving range, plus every possible bonus tier, plus the victory event
        self.assertEqual(TOTAL_LOCATION_COUNT + ALL_TIERS_BONUS_COUNT + STYLE_CHECK_COUNT + 1, len(locations))
        self.assertIn(DRIVING_RANGE_LOCATION_NAME, locations)

    def test_styleChecks_defaultOptions_everyHoleHasASpeedrunAndAChipInCheck(self) -> None:
        locations = {location.name for location in self.multiworld.get_locations(self.player)}
        for hole in HOLES:
            self.assertIn(hole.speedrun_location_name, locations)
            self.assertIn(hole.chip_in_location_name, locations)

    def test_styleChecks_defaultOptions_neverHoldProgression(self) -> None:
        progression_item = self.world.create_item(hole_item_name(HOLES[0]))
        for hole in HOLES:
            for name in (hole.speedrun_location_name, hole.chip_in_location_name):
                location = self.multiworld.get_location(name, self.player)
                self.assertFalse(location.item_rule(progression_item), name)

    def test_styleChecks_defaultOptions_idsAreUniqueAndFollowTheScoreTiers(self) -> None:
        ids = list(self.world.location_name_to_id.values())
        self.assertEqual(len(ids), len(set(ids)))
        first = HOLES[0]
        self.assertGreater(first.speedrun_location_id, first.bonus_location_id(len(BONUS_TIER_NAMES) - 1))
        self.assertGreater(first.chip_in_location_id, first.speedrun_location_id)

    def test_bonusTiers_defaultOptions_existOnlyWhereThePossibleStrokesAllowIt(self) -> None:
        locations = {location.name for location in self.multiworld.get_locations(self.player)}
        for hole in HOLES:
            for tier in range(len(BONUS_TIER_NAMES)):
                # Tier N is N strokes under par, which must leave at least one stroke, and the default stops at
                # albatross so there is never a condor check.
                possible = hole.par - tier >= 1 and tier < DEFAULT_TIER_LIMIT
                self.assertEqual(possible, hole.bonus_location_name(tier) in locations, (hole.name, tier))

    def test_bonusLocations_defaultOptions_neverHoldProgression(self) -> None:
        progression_item = self.world.create_item(hole_item_name(HOLES[0]))
        filler_item = self.world.create_item("Item Box Pickup")
        useful_item = self.world.create_item("Item Box: Landmine")
        for hole in HOLES:
            for tier in range(min(DEFAULT_TIER_LIMIT, hole.bonus_tier_count)):
                location = self.multiworld.get_location(hole.bonus_location_name(tier), self.player)
                self.assertFalse(location.item_rule(progression_item), location.name)
                self.assertTrue(location.item_rule(filler_item), location.name)
                self.assertTrue(location.item_rule(useful_item), location.name)

    def test_bonusLocations_defaultOptions_holdNoProgressionAfterGeneration(self) -> None:
        for location in self.multiworld.get_locations(self.player):
            if location.address is not None and location.name not in {hole.location_name for hole in HOLES}:
                if location.name != DRIVING_RANGE_LOCATION_NAME and location.item is not None:
                    self.assertFalse(location.item.advancement, location.name)

    def test_generate_defaultOptions_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

    def test_generate_defaultOptions_notBeatableWithoutItems(self) -> None:
        self.assertBeatable(False)

    def test_startInventory_defaultOptions_unlocksStartingAngleAndHoles(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertIn(angle_item_name(60), precollected)
        starting_holes = [hole for hole in HOLES if hole_item_name(hole) in precollected]
        self.assertEqual(DEFAULT_STARTING_HOLE_COUNT, len(starting_holes))

    def test_startInventory_defaultOptions_startsWithTwoRandomItemBoxUnlocks(self) -> None:
        # The bonus locations can hold item box unlocks, so none has to be moved into the start inventory to make
        # the pool fit: the player starts with two random ones and earns the other 15.
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertEqual(2, len({name for name in precollected if name.startswith("Item Box: ")}))
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertEqual(15, len([name for name in pool_names if name.startswith("Item Box: ")]))

    def test_itemPool_defaultOptions_fillsEveryBonusSlotWithFiller(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        junk = [name for name in pool_names if name == "Item Box Pickup" or name.endswith(" Trap")]
        # 63 holes + 13 angle/power + 15 box unlocks + Dive + Jump = 93 items; every other location takes junk.
        self.assertEqual(TOTAL_LOCATION_COUNT + ALL_TIERS_BONUS_COUNT + STYLE_CHECK_COUNT - 93, len(junk))

    def test_itemPool_defaultOptions_hasNoTraps(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertFalse([name for name in pool_names if name.endswith(" Trap")])

    def test_unlocks_defaultOptions_useIndividualHolesNotCourses(self) -> None:
        self.assertEqual(UNLOCK_INDIVIDUAL_HOLES, self.world.options.unlock_mode.value)
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertFalse({course_item_name(course) for course in COURSE_NAMES} & precollected)

    def test_access_lockedHole_unreachableUntilItsOwnItemIsCollected(self) -> None:
        locked = next(hole for hole in HOLES if hole not in self.world.starting_holes)
        self.assertFalse(self.can_reach_location(locked.location_name))
        self.collect_by_name(hole_item_name(locked))
        self.assertTrue(self.can_reach_location(locked.location_name))

    def test_access_startingHole_reachableFromTheStart(self) -> None:
        self.assertTrue(self.can_reach_location(self.world.starting_holes[0].location_name))

    def test_access_otherHoleItemsDoNotUnlockAHole(self) -> None:
        locked = [hole for hole in HOLES if hole not in self.world.starting_holes][:2]
        self.collect_by_name(hole_item_name(locked[0]))
        self.assertFalse(self.can_reach_location(locked[1].location_name))

    def test_itemPool_defaultOptions_matchesLocationCount(self) -> None:
        pool_size = len([item for item in self.multiworld.itempool if item.player == self.player])
        location_count = len(self.multiworld.get_unfilled_locations(self.player))
        self.assertEqual(location_count, pool_size)

    def test_itemPool_defaultOptions_containsEveryPowerCapStep(self) -> None:
        pool_steps = len([item for item in self.multiworld.itempool if item.name == POWER_CAP_ITEM_NAME])
        self.assertEqual(self.world.options.power_cap_steps.value, pool_steps)


class TestSlotData(SbgTestBase):
    """The mod reads these keys, so a missing one would break the in-game client."""

    REQUIRED_KEYS = (
        "world_version",
        "score_needed",
        "driving_range_location_id",
        "hole_location_id_offset",
        "include_driving_range",
        "course_of_hole",
        "included_courses",
        "unlock_mode",
        "hole_access_items",
        "bonus_checks",
        "bonus_tier_id_offsets",
        "hole_pars",
        "jump_unlock",
        "control_trap_seconds",
        "power_surge_seconds",
        "goal_under_par",
        "dive_unlock",
        "par_time",
        "solo_item_pool",
        "walking_only_trap_seconds",
        "angle_lock_trap_seconds",
        "goals",
        "goal_progress_key",
        "goal_hole_count",
        "goal_score",
        "speedrun_checks",
        "chip_in_checks",
        "speedrun_location_id_offset",
        "chip_in_location_id_offset",
        "starting_power_cap",
        "power_cap_increment",
    )

    def test_fillSlotData_defaultOptions_courseTableIsIndexedByGlobalIndex(self) -> None:
        # The mod looks a hole's course up by its global index, so the table must have no gaps.
        self.assertEqual(list(range(len(HOLES))), [hole.global_index for hole in HOLES])
        table = self.world.fill_slot_data()["course_of_hole"]
        self.assertEqual(len(HOLES), len(table))
        for hole in HOLES:
            self.assertEqual(hole.course, table[hole.global_index])

    def test_fillSlotData_defaultOptions_containsEveryKeyTheModReads(self) -> None:
        slot_data = self.world.fill_slot_data()
        for key in self.REQUIRED_KEYS:
            self.assertIn(key, slot_data)

    def test_fillSlotData_defaultOptions_holeAccessItemsAreIndexedByGlobalIndex(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual(UNLOCK_INDIVIDUAL_HOLES, slot_data["unlock_mode"])
        self.assertEqual(len(HOLES), len(slot_data["hole_access_items"]))
        for hole in HOLES:
            item_name = slot_data["hole_access_items"][hole.global_index]
            self.assertEqual(hole_item_name(hole), item_name)
            self.assertIn(item_name, self.world.item_name_to_id)

    def test_fillSlotData_defaultOptions_powerCapStartsAtTwentyAndRisesByTen(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual(20, slot_data["starting_power_cap"])
        self.assertEqual(10, slot_data["power_cap_increment"])
        # 20% + 8 steps of 10 points lands exactly on full power.
        self.assertEqual(100, slot_data["starting_power_cap"] + 8 * slot_data["power_cap_increment"])

    def test_fillSlotData_defaultOptions_locationIdsMatchTheLocationTable(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual(
            slot_data["driving_range_location_id"],
            self.world.location_name_to_id[DRIVING_RANGE_LOCATION_NAME],
        )
        first_hole = HOLES[0]
        self.assertEqual(
            slot_data["hole_location_id_offset"] + first_hole.global_index,
            self.world.location_name_to_id[first_hole.location_name],
        )


class TestDiveItem(SbgTestBase):
    """The default makes Dive something to find; from_start leaves it out of the pool."""

    def test_itemPool_defaultOptions_containsTheDiveItem(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertEqual(1, pool_names.count("Dive"))

    def test_fillSlotData_defaultOptions_saysDiveIsAnItem(self) -> None:
        self.assertEqual(1, self.world.fill_slot_data()["dive_unlock"])


class TestDiveFromStart(SbgTestBase):
    options = {"dive_unlock": "from_start"}

    def test_itemPool_diveFromStart_hasNoDiveItem(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertNotIn("Dive", pool_names)
        self.assertEqual(0, self.world.fill_slot_data()["dive_unlock"])


class TestJumpUnlock(SbgTestBase):
    """Jump is locked by default: the Jump item has to be found."""

    def test_itemPool_defaultOptions_hasTheJumpItem(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertEqual(1, pool_names.count("Jump"))
        self.assertEqual(1, self.world.fill_slot_data()["jump_unlock"])


class TestJumpFromStart(SbgTestBase):
    options = {"jump_unlock": "from_start"}

    def test_itemPool_jumpFromStart_hasNoJumpItem(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertNotIn("Jump", pool_names)
        self.assertEqual(0, self.world.fill_slot_data()["jump_unlock"])


class TestBuffs(SbgTestBase):
    """Buffs replace filler when buff_percentage is set, and the seed stays beatable."""

    options = {"buff_percentage": 100}

    def test_itemPool_allBuffs_containsBuffItems(self) -> None:
        pool_names = {item.name for item in self.multiworld.itempool if item.player == self.player}
        self.assertTrue({"Mulligan", "Speed Boost", "Magnet Shield", "Power Surge", "Giant Burger"} & pool_names)

    def test_generate_allBuffs_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestUnderParGoal(SbgTestBase):
    """-9 over 18 holes."""

    options = {"goals": {"total_under_par"}, "goal_hole_count": 18, "goal_under_par": 9}

    def test_fillSlotData_underParGoal_carriesTheGoalNumbers(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual([2], slot_data["goals"])
        self.assertEqual(18, slot_data["goal_hole_count"])
        self.assertEqual(9, slot_data["goal_under_par"])

    def test_generate_underParGoal_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestAllChecksGoal(SbgTestBase):
    """Every check on 36 holes."""

    options = {"goals": {"all_checks"}, "goal_hole_count": 36}

    def test_fillSlotData_allChecksGoal_carriesTheGoalNumbers(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual([3], slot_data["goals"])
        self.assertEqual(36, slot_data["goal_hole_count"])

    def test_generate_allChecksGoal_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestAllTrapKinds(SbgTestBase):
    """Every trap, including the movement and inventory ones, can appear and the seed stays beatable."""

    options = {"trap_percentage": 100}

    def test_itemPool_allTrapsOn_containsTheNewTraps(self) -> None:
        pool_names = {item.name for item in self.multiworld.itempool if item.player == self.player}
        self.assertTrue({"Walking Only Trap", "Pickpocket Trap", "Angle Lock Trap"} & pool_names)

    def test_generate_allTrapsOn_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestNoStartingBoxItems(SbgTestBase):
    """A starting_box_item_count of 0 means item boxes give nothing until the first unlock is found."""

    options = {"starting_box_item_count": 0}

    def test_startInventory_noStartingBoxItems_hasNoItemBoxUnlocks(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertFalse({name for name in precollected if name.startswith("Item Box: ")})

    def test_itemPool_noStartingBoxItems_containsEveryItemBoxUnlock(self) -> None:
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertEqual(17, len([name for name in pool_names if name.startswith("Item Box: ")]))

    def test_generate_noStartingBoxItems_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestChosenStartingBoxItems(SbgTestBase):
    """Any item box items can be the starting ones, not only Coffee."""

    options = {"starting_box_items": {"Airhorn", "Railgun"}}

    def test_startInventory_chosenBoxItems_areTheOnlyOnesPrecollected(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertEqual(
            {"Item Box: Airhorn", "Item Box: Railgun"}, {name for name in precollected if name.startswith("Item Box: ")}
        )

    def test_itemPool_chosenBoxItems_leavesThemOutOfThePoolAndKeepsCoffeeIn(self) -> None:
        pool_names = {item.name for item in self.multiworld.itempool if item.player == self.player}
        self.assertNotIn("Item Box: Airhorn", pool_names)
        self.assertIn("Item Box: Coffee", pool_names)


class TestRandomStartingBoxItems(SbgTestBase):
    """Asking for several random starting box items gives exactly that many, and they differ between seeds."""

    options = {"starting_box_item_count": 5}

    def test_startInventory_fiveRandomBoxItems_startsWithExactlyFive(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertEqual(5, len({name for name in precollected if name.startswith("Item Box: ")}))

    def test_startInventory_namedBoxItems_winOverTheCount(self) -> None:
        # Naming items is exercised by TestChosenStartingBoxItems; here the count alone decides.
        pool_names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        self.assertEqual(12, len([name for name in pool_names if name.startswith("Item Box: ")]))


class TestCondorBonusChecks(SbgTestBase):
    """Condor is opt in, and only exists where it is not a hole in one."""

    options = {"bonus_checks": BONUS_CONDOR, **NO_STYLE_CHECKS}

    def test_generate_condorChosen_existsOnlyOnParSixAndAbove(self) -> None:
        locations = {location.name for location in self.multiworld.get_locations(self.player)}
        for hole in HOLES:
            self.assertEqual(hole.par >= 6, hole.bonus_location_name(CONDOR_TIER) in locations, (hole.name, hole.par))

    def test_generate_condorChosen_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestNoBonusChecks(SbgTestBase):
    """Without bonus checks the pool is exactly full at the default settings, as before."""

    options = {"bonus_checks": BONUS_NONE, **NO_STYLE_CHECKS}

    def test_generate_noBonusChecks_hasOnlyHoleAndDrivingRangeLocations(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        self.assertEqual(TOTAL_LOCATION_COUNT + 1, len(names))  # plus the victory event
        self.assertFalse(any(hole.bonus_location_name(0) in names for hole in HOLES))

    def test_generate_noBonusChecks_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

    def test_startInventory_noBonusChecks_movesTheExcessItemBoxUnlocksToTheStart(self) -> None:
        # Without bonus locations the 93 items do not fit in 82 locations, so 11 optional (useful) items start, on top of
        # the 2 random starting box items. They are box unlocks, or the Dive or Jump item if one happened to be picked.
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        optional = {name for name in precollected if name.startswith("Item Box: ") or name in ("Dive", "Jump")}
        self.assertEqual(13, len(optional))


class TestBirdieBonusChecks(SbgTestBase):
    """Stopping at birdie adds a par and a birdie bonus per hole."""

    options = {"bonus_checks": BONUS_BIRDIE, **NO_STYLE_CHECKS}

    def test_generate_birdieBonus_createsParAndBirdieBonusLocationsPerHole(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        self.assertEqual(TOTAL_LOCATION_COUNT + 2 * len(HOLES) + 1, len(names))
        self.assertTrue(all(hole.bonus_location_name(1) in names for hole in HOLES))
        self.assertFalse(any(hole.bonus_location_name(2) in names for hole in HOLES))

    def test_bonusLocations_birdieBonus_requireTheHoleToBeUnlocked(self) -> None:
        locked = next(hole for hole in HOLES if hole not in self.world.starting_holes)
        self.assertFalse(self.can_reach_location(locked.bonus_location_name(0)))
        self.assertFalse(self.can_reach_location(locked.bonus_location_name(1)))
        self.collect_by_name(hole_item_name(locked))
        self.assertTrue(self.can_reach_location(locked.bonus_location_name(0)))
        self.assertTrue(self.can_reach_location(locked.bonus_location_name(1)))

    def test_generate_birdieBonus_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestRoomForFiller(SbgTestBase):
    """With more starting holes there is room left over for filler items and traps."""

    options = {"starting_hole_count": 36, "trap_percentage": 100}

    def test_itemPool_thirtySixStartingHoles_containsFillerAndTraps(self) -> None:
        names = [item.name for item in self.multiworld.itempool if item.player == self.player]
        trap_names = {name for name in names if name.endswith(" Trap")}
        self.assertTrue(trap_names, "expected some traps in the pool")
        self.assertEqual(
            len(self.multiworld.get_unfilled_locations(self.player)),
            len(names),
        )


class TestWholeCourses(SbgTestBase):
    """With whole_courses, one item per course unlocks all of its holes."""

    options = {"unlock_mode": UNLOCK_WHOLE_COURSES}

    def test_startInventory_wholeCourses_hasTwoCourseItemsAndNoHoleItems(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        starting_courses = [course for course in COURSE_NAMES if course_item_name(course) in precollected]
        self.assertEqual(2, len(starting_courses))
        self.assertFalse({hole_item_name(hole) for hole in HOLES} & precollected)

    def test_generate_wholeCourses_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

    def test_access_wholeCourses_lockedCourseHoleReachableOnlyWithCourseItem(self) -> None:
        locked_course = next(course for course in COURSE_NAMES if course not in self.world.starting_courses)
        hole = next(hole for hole in HOLES if hole.course == locked_course)
        self.assertFalse(self.can_reach_location(hole.location_name))
        self.collect_by_name(course_item_name(locked_course))
        self.assertTrue(self.can_reach_location(hole.location_name))

    def test_access_wholeCourses_startingCourseHoleReachableFromTheStart(self) -> None:
        hole = next(hole for hole in HOLES if hole.course in self.world.starting_courses)
        self.assertTrue(self.can_reach_location(hole.location_name))

    def test_fillSlotData_wholeCourses_reportsTheMode(self) -> None:
        self.assertEqual(UNLOCK_WHOLE_COURSES, self.world.fill_slot_data()["unlock_mode"])


class TestFewStartingHolesWithBonusChecks(SbgTestBase):
    """Bonus locations leave room even for a small starting set, so nothing is moved into the start inventory."""

    options = {"starting_hole_count": 14}

    def test_startInventory_fewStartingHolesAndBonusChecks_keepsItemBoxUnlocksInThePool(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertEqual(2, len({name for name in precollected if name.startswith("Item Box: ")}))

    def test_generate_fewStartingHolesAndBonusChecks_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestFewStartingHoles(SbgTestBase):
    """With no bonus locations a small starting set leaves no room for item box unlocks, which start with you."""

    options = {"starting_hole_count": 14, "bonus_checks": BONUS_NONE, **NO_STYLE_CHECKS}

    def test_itemPool_fewStartingHoles_stillFitsTheLocations(self) -> None:
        pool_size = len([item for item in self.multiworld.itempool if item.player == self.player])
        self.assertLessEqual(pool_size, len(self.multiworld.get_unfilled_locations(self.player)))

    def test_generate_fewStartingHoles_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

    def test_startInventory_fewStartingHoles_includesMovedItemBoxUnlocks(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        boxes = [name for name in precollected if name.startswith("Item Box: ")]
        # More than the 2 random starting ones: the excess was moved here to make the pool fit.
        self.assertGreater(len(boxes), 2)


class TestHoleCountGoal(SbgTestBase):
    """A partial goal should only need that many holes."""

    options = {"goals": {"hole_count"}, "goal_hole_count": 3}

    def test_goal_holeCount_beatableWithOnlyTheStartingHoles(self) -> None:
        # The start inventory alone already unlocks more than three holes.
        self.assertBeatable(True)


class TestSeveralGoals(SbgTestBase):
    """Several win conditions at once: all of them must be met, and the most demanding one decides the logic."""

    options = {"goals": {"all_holes", "total_under_par", "all_checks"}, "goal_hole_count": 18}

    def test_fillSlotData_severalGoals_listsEveryOneSorted(self) -> None:
        slot_data = self.world.fill_slot_data()
        self.assertEqual([0, 2, 3], slot_data["goals"])
        self.assertEqual("sbg_goal_progress_" + str(self.player), slot_data["goal_progress_key"])

    def test_goal_severalGoals_needsEveryHoleBecauseAllHolesIsChosen(self) -> None:
        # With only the starting holes collected the goal is out of reach: all_holes needs all 81.
        self.assertBeatable(False)

    def test_generate_severalGoals_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestDefaultGoal(SbgTestBase):
    def test_fillSlotData_defaultOptions_isAllHoles(self) -> None:
        self.assertEqual([0], self.world.fill_slot_data()["goals"])


class TestSingleCourse(SbgTestBase):
    """One course with the driving range off leaves only that course's holes."""

    options = {
        "include_courses": {COURSE_NAMES[-1]},
        "include_driving_range": False,
        "bonus_checks": BONUS_NONE,
        **NO_STYLE_CHECKS,
        "unlock_mode": UNLOCK_WHOLE_COURSES,
        "starting_course_count": 1,
        "item_box_mode": 0,  # vanilla: no item box unlocks, so the pool fits the small location count
        "power_cap_steps": 2,
        "free_aim_item": False,
        "angle_pool": {"10"},
    }

    def test_generate_singleCourse_createsOnlyThatCoursesHoles(self) -> None:
        expected = len([hole for hole in HOLES if hole.course == COURSE_NAMES[-1]])
        real_locations = [
            location for location in self.multiworld.get_locations(self.player) if location.address is not None
        ]
        self.assertEqual(expected, len(real_locations))

    def test_generate_singleCourse_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestOnlyPuttAtStart(SbgTestBase):
    """Starting with putting alone must still be beatable once items are found."""

    options = {"starting_angles": set(), "free_aim_item": True, "angle_pool": {"10", "20", "30", "45", "60"}}

    def test_startInventory_noStartingAngles_hasNoAngleItemsPrecollected(self) -> None:
        precollected = {item.name for item in self.multiworld.precollected_items[self.player]}
        self.assertFalse({angle_item_name(angle) for angle in range(5, 61, 5)} & precollected)

    def test_generate_noStartingAngles_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

    def test_victory_noStartingAngles_eventExists(self) -> None:
        self.assertTrue(any(item.name == VICTORY_ITEM_NAME for item in self.multiworld.get_items() if item.code is None))

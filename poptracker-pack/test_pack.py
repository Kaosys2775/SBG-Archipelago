"""Tests for the PopTracker pack: the generated JSON, and the Lua run against a mock of PopTracker's API.

Run with the development virtualenv:

    ..\\_deps\\venv\\Scripts\\python.exe -m unittest test_pack -v
"""

import copy
import json
import tempfile
import unittest
from pathlib import Path

from lupa import LuaRuntime

import generate_pack as pack

# What PopTracker would provide to the pack's scripts, reduced to what the pack uses.
MOCK_POPTRACKER = r"""
objects = {}
added = {}
handlers = {}

local function makeObject(code)
  return {
    code = code, Active = false, overlay = "", overlayColor = "", IgnoreUserInput = false,
    SetOverlay = function(self, text) self.overlay = text end,
    SetOverlayColor = function(self, color) self.overlayColor = color end,
  }
end

Tracker = {
  AddItems = function(self, file) table.insert(added, file); return true end,
  AddLayouts = function(self, file) table.insert(added, file); return true end,
  FindObjectForCode = function(self, code)
    if not KNOWN_CODES[code] then return nil end
    objects[code] = objects[code] or makeObject(code)
    return objects[code]
  end,
}

ScriptHost = { LoadScript = function(self, path) dofile(BUILD_PATH .. "/" .. path); return true end }

Archipelago = {
  AddClearHandler = function(self, name, callback) handlers.clear = callback; return true end,
  AddItemHandler = function(self, name, callback) handlers.item = callback; return true end,
  AddLocationHandler = function(self, name, callback) handlers.location = callback; return true end,
  AddRetrievedHandler = function(self, name, callback) handlers.retrieved = callback; return true end,
  AddSetReplyHandler = function(self, name, callback) handlers.setreply = callback; return true end,
  SetNotify = function(self, keys) notified = keys; return true end,
  Get = function(self, keys) asked = keys; return true end,
}
"""

SLOT_DATA = {
    "starting_power_cap": 20,
    "power_cap_increment": 10,
    "bonus_checks": pack.MAX_BONUS_TIERS,
    # Off here so the score tier counts below stay easy to read; the speedrun and chip-in tests turn them on.
    "speedrun_checks": False,
    "chip_in_checks": False,
    # Hole 0 is a par 4 here, hole 1 a par 3, and the rest par 4.
    "hole_pars": [4, 3] + [4] * (len(pack.HOLES) - 2),
    "included_courses": list(pack.COURSE_NAMES),
    "course_of_hole": [hole.course for hole in pack.HOLES],
    "goals": [0],
    "goal_hole_count": 18,
    "goal_under_par": 9,
    "goal_progress_key": "sbg_goal_progress_1",
}


def new_runtime(build: Path, known_codes: set[str]) -> LuaRuntime:
    """A Lua runtime with the mock PopTracker and the pack's init script already run."""
    lua = LuaRuntime(unpack_returned_tuples=True)
    lua.globals().BUILD_PATH = str(build).replace("\\", "/")
    lua.globals().KNOWN_CODES = lua.table_from({code: True for code in known_codes})
    lua.execute(MOCK_POPTRACKER)
    lua.execute('dofile(BUILD_PATH .. "/scripts/init.lua")')
    return lua


class PackTestBase(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.temp = tempfile.TemporaryDirectory()
        cls.build = pack.generate(Path(cls.temp.name))
        cls.items = json.loads((cls.build / "items" / "items.json").read_text(encoding="utf-8"))
        cls.codes = {item["codes"] for item in cls.items}

    @classmethod
    def tearDownClass(cls) -> None:
        cls.temp.cleanup()

    def setUp(self) -> None:
        self.lua = new_runtime(self.build, self.codes)
        self.handlers = self.lua.globals().handlers
        self.objects = self.lua.globals().objects

    def clear(self, slot_data=None) -> None:
        self.handlers.clear(self.lua.table_from(slot_data or SLOT_DATA, recursive=True))

    def receive(self, index: int, name: str) -> None:
        self.handlers.item(index, 1, name, 1)

    def check(self, location_id: int) -> None:
        self.handlers.location(location_id, "")

    def obj(self, code: str):
        return self.objects[code]

    def hole(self, global_index: int):
        return next(hole for hole in pack.HOLES if hole.global_index == global_index)


class TestGeneratedFiles(PackTestBase):
    def test_validate_generatedJson_matchesPopTrackersSchemas(self) -> None:
        problems = pack.validate(self.build, pack.DEFAULT_SCHEMA_FOLDER)
        self.assertEqual([], [problem for problem in problems if "skipped" not in problem])

    def test_validate_aBrokenItem_isReported(self) -> None:
        if not pack.DEFAULT_SCHEMA_FOLDER.is_dir():
            self.skipTest("PopTracker's schema folder is not installed.")
        with tempfile.TemporaryDirectory() as folder:
            broken = pack.generate(Path(folder))
            path = broken / "items" / "items.json"
            items = json.loads(path.read_text(encoding="utf-8"))
            items[0]["type"] = "no-such-type"
            path.write_text(json.dumps(items), encoding="utf-8")

            self.assertTrue(pack.validate(broken, pack.DEFAULT_SCHEMA_FOLDER))

    def test_layout_everyCodeShownIsAnItem(self) -> None:
        layout = json.loads((self.build / "layouts" / "tracker.json").read_text(encoding="utf-8"))
        shown = set(self.layout_codes(layout))
        self.assertLessEqual(shown, self.codes)

    def test_layout_everyHoleAppearsExactlyOnce(self) -> None:
        layout = json.loads((self.build / "layouts" / "tracker.json").read_text(encoding="utf-8"))
        shown = self.layout_codes(layout)
        for hole in pack.HOLES:
            self.assertEqual(1, shown.count(pack.hole_code(hole.global_index)), hole.name)

    def test_layout_isOneScreenWithUnlocksBesideTheCourses(self) -> None:
        layout = json.loads((self.build / "layouts" / "tracker.json").read_text(encoding="utf-8"))
        content = layout["tracker_default"]["content"]
        self.assertEqual("horizontal", content["orientation"])
        self.assertEqual(2, len(content["content"]))
        for course in pack.COURSE_NAMES:
            self.assertEqual(1, self.layout_codes(layout).count(pack.course_code(course)), course)

    def test_images_everyItemHasAnIcon(self) -> None:
        for item in self.items:
            self.assertTrue((self.build / item["img"]).is_file(), item["img"])

    @staticmethod
    def layout_codes(node) -> list[str]:
        """Every item code placed in an item grid, in order."""
        found: list[str] = []
        if isinstance(node, dict):
            for row in node.get("rows", []):
                found.extend(row)
            for value in node.values():
                found.extend(TestGeneratedFiles.layout_codes(value))
        elif isinstance(node, list):
            for value in node:
                found.extend(TestGeneratedFiles.layout_codes(value))
        return found


class TestApworldCoverage(PackTestBase):
    """Everything the apworld can send must land on a tracker item."""

    def test_itemTargets_everyUnlockItemTheApworldHasIsMapped(self) -> None:
        targets = set(self.lua.globals().ITEM_TARGETS.keys())
        unlock_names = (
            [pack.angle_item_name(angle) for angle in pack.UNLOCKABLE_ANGLES]
            + [pack.FREE_AIM_ITEM_NAME, pack.DIVE_ITEM_NAME, pack.JUMP_ITEM_NAME]
            + [pack.box_item_name(item_type) for item_type in pack.ITEM_BOX_TYPES]
            + [pack.course_item_name(course) for course in pack.COURSE_NAMES]
            + [pack.hole_item_name(hole) for hole in pack.HOLES]
        )
        self.assertEqual([], [name for name in unlock_names if name not in targets])

    def test_itemTargets_everyTargetIsARealTrackerItem(self) -> None:
        for name, codes in self.lua.globals().ITEM_TARGETS.items():
            for code in codes.values():
                self.assertIn(code, self.codes, name)

    def test_locationTargets_everyLocationTheApworldHasIsMapped(self) -> None:
        targets = self.lua.globals().LOCATION_TARGETS
        for hole in pack.HOLES:
            self.assertIsNotNone(targets[hole.location_id], hole.location_name)
            for tier in range(hole.bonus_tier_count):
                self.assertIsNotNone(targets[hole.bonus_location_id(tier)], hole.bonus_location_name(tier))
            self.assertIsNotNone(targets[hole.speedrun_location_id], hole.speedrun_location_name)
            self.assertIsNotNone(targets[hole.chip_in_location_id], hole.chip_in_location_name)
        self.assertIsNotNone(targets[pack.DRIVING_RANGE_LOCATION_ID])

    def test_locationTargets_idsMatchTheApworldsLocationTable(self) -> None:
        from worlds.sbg.locations import LOCATION_NAME_TO_ID

        targets = self.lua.globals().LOCATION_TARGETS
        self.assertEqual(len(LOCATION_NAME_TO_ID), len(list(targets.keys())))


class TestTrackerBehaviour(PackTestBase):
    def test_init_loadsTheItemsAndLayoutFiles(self) -> None:
        self.assertEqual(["items/items.json", "layouts/tracker.json"], list(self.lua.globals().added.values()))

    def test_onClear_startsEverythingLockedAndShowsTheStartingPowerCap(self) -> None:
        self.clear()

        self.assertFalse(self.obj("angle_60").Active)
        self.assertFalse(self.obj(pack.hole_code(0)).Active)
        self.assertTrue(self.obj("power_cap").Active)
        self.assertEqual("20%", self.obj("power_cap").overlay)

    def test_onClear_makesEveryTileIgnoreClicks(self) -> None:
        self.clear()

        self.assertTrue(self.obj("angle_60").IgnoreUserInput)

    def test_onItem_angle_unlocksThatAngleOnly(self) -> None:
        self.clear()

        self.receive(0, "Angle 45")

        self.assertTrue(self.obj("angle_45").Active)
        self.assertFalse(self.obj("angle_30").Active)

    def test_onItem_holeAccess_unlocksOnlyThatHole(self) -> None:
        self.clear()
        first = self.hole(0)

        self.receive(0, pack.hole_item_name(first))

        self.assertTrue(self.obj(pack.hole_code(0)).Active)
        self.assertFalse(self.obj(pack.hole_code(1)).Active)

    def test_onItem_courseAccess_unlocksTheCourseAndEveryHoleInIt(self) -> None:
        self.clear()

        self.receive(0, pack.course_item_name("Coast"))

        self.assertTrue(self.obj(pack.course_code("Coast")).Active)
        for hole in pack.HOLES:
            self.assertEqual(hole.course == "Coast", self.obj(pack.hole_code(hole.global_index)).Active, hole.name)

    def test_onClear_courseTiles_startAtZeroOfTotal(self) -> None:
        self.clear()

        total = sum(1 for hole in pack.HOLES if hole.course == "Coast")
        self.assertFalse(self.obj(pack.course_code("Coast")).Active)
        self.assertEqual(f"0/{total}", self.obj(pack.course_code("Coast")).overlay)

    def test_onItem_someHolesOfACourse_keepsTheCourseTileGrey(self) -> None:
        self.clear()
        coast = [hole for hole in pack.HOLES if hole.course == "Coast"]

        self.receive(0, pack.hole_item_name(coast[0]))

        self.assertFalse(self.obj(pack.course_code("Coast")).Active)

    def test_onItem_holeAccess_courseTileCountsUnlockedHoles(self) -> None:
        self.clear()
        coast = [hole for hole in pack.HOLES if hole.course == "Coast"]

        self.receive(0, pack.hole_item_name(coast[0]))
        self.receive(1, pack.hole_item_name(coast[1]))

        tile = self.obj(pack.course_code("Coast"))
        self.assertEqual(f"2/{len(coast)}", tile.overlay)

    def test_onItem_everyHoleOfACourse_clearsTheCountOverlay(self) -> None:
        self.clear()
        coast = [hole for hole in pack.HOLES if hole.course == "Coast"]

        for index, hole in enumerate(coast):
            self.receive(index, pack.hole_item_name(hole))

        self.assertTrue(self.obj(pack.course_code("Coast")).Active)
        self.assertEqual("", self.obj(pack.course_code("Coast")).overlay)

    def test_onItem_courseAccessAfterSomeHoles_clearsTheCountOverlay(self) -> None:
        self.clear()
        coast = [hole for hole in pack.HOLES if hole.course == "Coast"]

        self.receive(0, pack.hole_item_name(coast[0]))
        self.receive(1, pack.course_item_name("Coast"))

        self.assertEqual("", self.obj(pack.course_code("Coast")).overlay)

    def test_onItem_boxItem_unlocksItsTile(self) -> None:
        self.clear()

        self.receive(0, "Item Box: Landmine")

        self.assertTrue(self.obj("box_Landmine").Active)

    def test_onItem_powerCapItems_raiseTheCapByTheIncrementEach(self) -> None:
        self.clear()

        for index in range(3):
            self.receive(index, "Progressive Power Cap")

        self.assertEqual("50%", self.obj("power_cap").overlay)

    def test_onItem_manyPowerCapItems_neverShowMoreThanFullPower(self) -> None:
        self.clear()

        for index in range(20):
            self.receive(index, "Progressive Power Cap")

        self.assertEqual("100%", self.obj("power_cap").overlay)

    def test_onItem_sameIndexAgain_isCountedOnce(self) -> None:
        self.clear()

        self.receive(0, "Progressive Power Cap")
        self.receive(0, "Progressive Power Cap")

        self.assertEqual("30%", self.obj("power_cap").overlay)

    def test_onItem_fillerAndTraps_changeNothing(self) -> None:
        self.clear()

        self.receive(0, "Item Box Pickup")
        self.receive(1, "Ice Block Trap")

        self.assertEqual("20%", self.obj("power_cap").overlay)

    def test_onClear_afterItems_forgetsThemAndAcceptsTheReplayedList(self) -> None:
        self.clear()
        self.receive(0, "Angle 45")
        self.receive(1, "Progressive Power Cap")

        # A reconnect: the tracker is cleared, then the whole item list arrives again from the start.
        self.clear()
        self.assertFalse(self.obj("angle_45").Active)
        self.receive(0, "Angle 45")
        self.receive(1, "Progressive Power Cap")

        self.assertTrue(self.obj("angle_45").Active)
        self.assertEqual("30%", self.obj("power_cap").overlay)

    def test_onLocation_baseCheckAndBonusTiers_showProgressOutOfWhatIsAvailable(self) -> None:
        self.clear()
        hole = self.hole(0)  # a par 4 in the test slot data, so base + par + birdie + eagle + albatross = 5 checks

        self.check(hole.location_id)
        self.assertEqual("1/5", self.obj(pack.hole_code(0)).overlay)
        self.check(hole.bonus_location_id(0))
        self.assertEqual("2/5", self.obj(pack.hole_code(0)).overlay)
        self.assertEqual("", self.obj(pack.hole_code(0)).overlayColor)

    def test_onLocation_everyCheckOnAHole_turnsTheOverlayGreen(self) -> None:
        self.clear()
        hole = self.hole(0)
        self.check(hole.location_id)
        for tier in range(4):
            self.check(hole.bonus_location_id(tier))

        self.assertEqual("5/5", self.obj(pack.hole_code(0)).overlay)
        self.assertEqual("#7CFC00", self.obj(pack.hole_code(0)).overlayColor)

    def test_onLocation_theSameCheckTwice_isCountedOnce(self) -> None:
        self.clear()
        hole = self.hole(0)

        self.check(hole.location_id)
        self.check(hole.location_id)

        self.assertEqual("1/5", self.obj(pack.hole_code(0)).overlay)

    def test_onLocation_bonusTiersLimitedBySeed_countsOnlyTheTiersThatExist(self) -> None:
        self.clear({**SLOT_DATA, "bonus_checks": 1})
        hole = self.hole(0)

        self.check(hole.location_id)

        self.assertEqual("1/2", self.obj(pack.hole_code(0)).overlay)

    def test_onLocation_aParThreeHole_hasOnlyThreeBonusTiers(self) -> None:
        self.clear()
        hole = self.hole(1)  # par 3 in the test slot data: base + par + birdie + eagle = 4 checks

        self.check(hole.location_id)

        self.assertEqual("1/4", self.obj(pack.hole_code(1)).overlay)

    def test_onClear_diveAndJumpAsItems_startLocked(self) -> None:
        self.clear({**SLOT_DATA, "dive_unlock": 1, "jump_unlock": 1})

        self.assertFalse(self.obj("dive").Active)
        self.assertFalse(self.obj("jump").Active)

        self.receive(0, "Jump")

        self.assertTrue(self.obj("jump").Active)
        self.assertFalse(self.obj("dive").Active)

    def test_onClear_diveAndJumpFromStart_startUnlocked(self) -> None:
        self.clear({**SLOT_DATA, "dive_unlock": 0, "jump_unlock": 0})

        self.assertTrue(self.obj("dive").Active)
        self.assertTrue(self.obj("jump").Active)

    def test_onClear_defaultGoal_showsAllHolesWithItsTargetAndTheOthersOff(self) -> None:
        self.clear()

        self.assertEqual(f"0/{len(pack.HOLES)}", self.obj("goal_all_holes").overlay)
        self.assertFalse(self.obj("goal_all_holes").Active)
        for name in ("hole_count", "total_under_par", "all_checks"):
            self.assertEqual("off", self.obj(f"goal_{name}").overlay, name)

    def test_onClear_severalGoals_showEachWithItsOwnTarget(self) -> None:
        self.clear({**SLOT_DATA, "goals": [1, 2, 3]})

        self.assertEqual("0/18", self.obj("goal_hole_count").overlay)
        self.assertEqual("0/9", self.obj("goal_total_under_par").overlay)
        self.assertEqual("0/18", self.obj("goal_all_checks").overlay)
        self.assertEqual("off", self.obj("goal_all_holes").overlay)

    def test_onClear_asksForAndWatchesTheProgressKey(self) -> None:
        self.clear()

        self.assertEqual("sbg_goal_progress_1", self.lua.globals().notified[1])
        self.assertEqual("sbg_goal_progress_1", self.lua.globals().asked[1])

    def test_goalProgress_published_updatesTilesAndLightsAMetGoal(self) -> None:
        self.clear({**SLOT_DATA, "goals": [0, 2]})

        self.handlers.setreply("sbg_goal_progress_1", "all_holes=12/81:0;total_under_par=9/9:1", None)

        self.assertEqual("12/81", self.obj("goal_all_holes").overlay)
        self.assertFalse(self.obj("goal_all_holes").Active)
        self.assertEqual("9/9", self.obj("goal_total_under_par").overlay)
        self.assertTrue(self.obj("goal_total_under_par").Active)

    def test_goalProgress_forAnotherKeyOrAnUnchosenGoal_isIgnored(self) -> None:
        self.clear()

        self.handlers.retrieved("some_other_key", "all_holes=5/81:0")
        self.handlers.retrieved("sbg_goal_progress_1", "total_under_par=4/9:0")

        self.assertEqual(f"0/{len(pack.HOLES)}", self.obj("goal_all_holes").overlay)
        self.assertEqual("off", self.obj("goal_total_under_par").overlay)

    def test_onLocation_condorOnlyExistsFromParSix(self) -> None:
        pars = [5, 6] + [4] * (len(pack.HOLES) - 2)
        self.clear({**SLOT_DATA, "hole_pars": pars})

        self.check(self.hole(0).location_id)
        self.check(self.hole(1).location_id)

        # Par 5: base + par, birdie, eagle, albatross. Par 6 adds the condor.
        self.assertEqual("1/5", self.obj(pack.hole_code(0)).overlay)
        self.assertEqual("1/6", self.obj(pack.hole_code(1)).overlay)

    def test_onLocation_speedrunAndChipInChecksInSeed_countTowardsTheTotal(self) -> None:
        self.clear({**SLOT_DATA, "speedrun_checks": True, "chip_in_checks": True})
        hole = self.hole(0)  # par 4: base + 4 tiers + speedrun + chip-in = 7 checks

        self.check(hole.speedrun_location_id)
        self.assertEqual("1/7", self.obj(pack.hole_code(0)).overlay)
        self.check(hole.chip_in_location_id)
        self.assertEqual("2/7", self.obj(pack.hole_code(0)).overlay)

    def test_onLocation_everyCheckIncludingSpeedrunAndChipIn_turnsTheOverlayGreen(self) -> None:
        self.clear({**SLOT_DATA, "speedrun_checks": True, "chip_in_checks": True})
        hole = self.hole(0)
        self.check(hole.location_id)
        for tier in range(4):
            self.check(hole.bonus_location_id(tier))
        self.check(hole.speedrun_location_id)
        self.check(hole.chip_in_location_id)

        self.assertEqual("7/7", self.obj(pack.hole_code(0)).overlay)
        self.assertEqual("#7CFC00", self.obj(pack.hole_code(0)).overlayColor)

    def test_onLocation_onlyChipInInSeed_speedrunIsNotCounted(self) -> None:
        self.clear({**SLOT_DATA, "chip_in_checks": True})
        hole = self.hole(0)

        self.check(hole.location_id)

        self.assertEqual("1/6", self.obj(pack.hole_code(0)).overlay)

    def test_onLocation_drivingRange_lightsItsTile(self) -> None:
        self.clear()

        self.check(pack.DRIVING_RANGE_LOCATION_ID)

        self.assertTrue(self.obj("driving_range").Active)

    def test_onLocation_unknownId_isIgnored(self) -> None:
        self.clear()

        self.check(123)

        self.assertFalse(self.obj("driving_range").Active)


if __name__ == "__main__":
    unittest.main()

"""Archipelago world for Super Battle Golf."""

import math
from typing import Any

from BaseClasses import Item, ItemClassification, Tutorial
from Options import OptionError, OptionGroup
from worlds.AutoWorld import WebWorld, World

from . import options as sbg_options
from .constants import (
    BONUS_TIER_ID_BASE,
    BONUS_TIER_ID_STEP,
    CHIP_IN_ID_BASE,
    DEFAULT_GOAL_NAME,
    DIVE_AS_ITEM,
    DIVE_ITEM_NAME,
    DRIVING_RANGE_LOCATION_ID,
    GOAL_IDS_BY_NAME,
    GOAL_PROGRESS_KEY_PREFIX,
    JUMP_AS_ITEM,
    JUMP_ITEM_NAME,
    BOX_LOCK_PER_COURSE,
    BOX_LOCK_PER_HOLE,
    OVERCHARGE_ITEM_NAME,
    SIDESPIN_ITEM,
    FREE_AIM_ITEM_NAME,
    GAME_NAME,
    HOLE_LOCATION_ID_OFFSET,
    ITEM_BOX_TYPES,
    ITEM_BOX_UNLOCKED_ONLY,
    MAX_BONUS_TIERS,
    MAX_POWER_CAP_PERCENT,
    BASE_PLAYER_SPEED_PERCENT,
    PLAYER_SPEED_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    PUTT_ANGLE,
    SPEEDRUN_ID_BASE,
    UNLOCK_INDIVIDUAL_HOLES,
    WIND_ITEM_NAME,
    WORLD_VERSION,
)
from .items import (
    BUFF_WEIGHT_OPTIONS,
    ITEM_NAME_TO_ID,
    TRAP_WEIGHT_OPTIONS,
    UNLOCKABLE_ANGLES,
    SbgItem,
    angle_item_name,
    box_item_name,
    box_lock_course_item_name,
    box_lock_hole_item_name,
    consumable_item_name,
    classify_item,
    course_item_name,
    hole_item_name,
)
from .locations import COURSE_NAMES, HOLES, LOCATION_NAME_TO_ID, HoleInfo
from .options import SbgOptions
from .regions import create_sbg_regions
from .rules import HoleRequirement, Rule, build_hole_rule, load_hole_requirements, power_steps_required

# How the options are grouped in the Options Creator and the generated YAML template.
OPTION_GROUPS = [
    OptionGroup(
        "Goals",
        [
            sbg_options.Goals,
            sbg_options.GoalHoleCount,
            sbg_options.GoalUnderPar,
            sbg_options.GoalScore,
        ],
    ),
    OptionGroup(
        "Checks",
        [
            sbg_options.ScoreNeeded,
            sbg_options.BonusChecks,
            sbg_options.SpeedrunChecks,
            sbg_options.ChipInChecks,
            sbg_options.IncludeDrivingRange,
        ],
    ),
    OptionGroup(
        "Courses and Holes",
        [
            sbg_options.UnlockMode,
            sbg_options.StartingHoleCount,
            sbg_options.StartingCourseCount,
            sbg_options.IncludeCourses,
            sbg_options.ExcludeCourses,
        ],
    ),
    OptionGroup(
        "Swing and Movement",
        [
            sbg_options.StartingAngles,
            sbg_options.AnglePool,
            sbg_options.FreeAimItem,
            sbg_options.StartingPowerCap,
            sbg_options.PowerCapSteps,
            sbg_options.EarlyPower,
            sbg_options.RestrictAngles,
            sbg_options.RestrictPower,
            sbg_options.RestrictHoles,
            sbg_options.PlayerSpeedMode,
            sbg_options.PlayerSpeedSteps,
            sbg_options.MaxPlayerSpeed,
            sbg_options.WindMode,
            sbg_options.WindUnlockSteps,
            sbg_options.DiveUnlock,
            sbg_options.JumpUnlock,
            sbg_options.SidespinMode,
        ],
    ),
    OptionGroup(
        "Item Boxes",
        [
            sbg_options.ItemBoxMode,
            sbg_options.StartingBoxItems,
            sbg_options.StartingBoxItemCount,
            sbg_options.SoloItemPool,
            sbg_options.SoloItemWeights,
            sbg_options.BoxLockMode,
        ],
    ),
    OptionGroup(
        "Lobby Rules",
        [
            sbg_options.ParTime,
        ],
    ),
    OptionGroup(
        "Traps",
        [
            sbg_options.TrapPercentage,
            sbg_options.IceTrapWeight,
            sbg_options.PenaltyStrokeTrapWeight,
            sbg_options.BallResetTrapWeight,
            sbg_options.ButterfingersTrapWeight,
            sbg_options.MineFieldTrapWeight,
            sbg_options.HighWindTrapWeight,
            sbg_options.FlashbangTrapWeight,
            sbg_options.WalkingOnlyTrapWeight,
            sbg_options.PickpocketTrapWeight,
            sbg_options.AngleLockTrapWeight,
            sbg_options.InverseControlsTrapWeight,
            sbg_options.InvertedMouseTrapWeight,
            sbg_options.FlippedMeterTrapWeight,
            sbg_options.WalkingOnlyTrapSeconds,
            sbg_options.AngleLockTrapSeconds,
            sbg_options.ControlTrapSeconds,
        ],
        start_collapsed=True,
    ),
    OptionGroup(
        "Buffs",
        [
            sbg_options.BuffPercentage,
            sbg_options.MulliganWeight,
            sbg_options.SpeedBoostWeight,
            sbg_options.MagnetShieldWeight,
            sbg_options.PowerSurgeWeight,
            sbg_options.GiantBurgerWeight,
            sbg_options.PowerSurgeSeconds,
        ],
        start_collapsed=True,
    ),
]

# Ready-made starting points in the Options Creator. Each is only a few options on top of the defaults.
OPTION_PRESETS = {
    "Default": {},
    "Relaxed": {
        "starting_hole_count": 36,
        "starting_angles": ["0", "30", "60"],
        "starting_power_cap": 40,
        "starting_box_item_count": 5,
        "dive_unlock": "from_start",
        "jump_unlock": "from_start",
    },
    "Chaos": {
        "trap_percentage": 30,
        "buff_percentage": 20,
        "bonus_checks": "condor",
        "starting_box_item_count": 0,
    },
}


class SbgWebWorld(WebWorld):
    """Website integration: the game page, setup guide and the option layout for the Options Creator."""

    theme = "grass"
    tutorials = [
        Tutorial(
            tutorial_name="Multiworld Setup Guide",
            description="How to set up Super Battle Golf for Archipelago.",
            language="English",
            file_name="setup_en.md",
            link="setup/en",
            authors=["Kaosys"],
        )
    ]
    option_groups = OPTION_GROUPS
    options_presets = OPTION_PRESETS


class SbgWorld(World):
    """Super Battle Golf is a chaotic multiplayer golf game with items, wind and fast rounds.

    Find your aim angles, power and courses scattered across the multiworld, and complete holes to send checks.
    """

    game = GAME_NAME
    web = SbgWebWorld()
    options_dataclass = SbgOptions
    options: SbgOptions
    item_name_to_id = ITEM_NAME_TO_ID
    location_name_to_id = LOCATION_NAME_TO_ID
    topology_present = False

    def __init__(self, multiworld: Any, player: int) -> None:
        super().__init__(multiworld, player)
        self.included_courses: list[str] = []
        self.holes_by_course: dict[str, list[HoleInfo]] = {}
        self.starting_courses: list[str] = []
        self.starting_holes: list[HoleInfo] = []
        self.starting_angles: set[int] = {PUTT_ANGLE}
        self.pool_angles: list[int] = []
        self.power_cap_increment = MAX_POWER_CAP_PERCENT
        # What the power options come to once restrict_power is taken into account.
        self.starting_power_cap = MAX_POWER_CAP_PERCENT
        self.power_cap_steps = 0
        self.player_speed_increment = 0
        self.hole_locations: list[Any] = []
        self._requirements: dict[int, HoleRequirement] = {}
        self._starting_box_items: list[str] = []

    def generate_early(self) -> None:
        """Resolve options into concrete course, angle and power choices, and grant the starting items."""
        self._check_goals()
        self._check_solo_weights()
        self._choose_courses()
        self._choose_angles()
        self._resolve_power()
        self._resolve_player_speed()
        self._requirements = load_hole_requirements()
        if self.options.early_power and self.power_cap_steps:
            self.multiworld.early_items[self.player][POWER_CAP_ITEM_NAME] = self.power_cap_steps
        self._starting_box_items = self._choose_starting_box_items()

        for course in self.starting_courses:
            self.multiworld.push_precollected(self.create_item(course_item_name(course)))
        for hole in self.starting_holes:
            self.multiworld.push_precollected(self.create_item(hole_item_name(hole)))
        for name in self._starting_box_lock_items():
            self.multiworld.push_precollected(self.create_item(name))
        for angle in sorted(self.starting_angles - {PUTT_ANGLE}):
            self.multiworld.push_precollected(self.create_item(angle_item_name(angle)))
        for item_type in self.starting_box_items:
            self.multiworld.push_precollected(self.create_item(box_item_name(item_type)))

    def _check_goals(self) -> None:
        """Refuse an empty win condition list instead of quietly playing a different goal than the player meant."""
        if not self.options.goals.value:
            raise OptionError(
                f"Super Battle Golf ({self.player_name}): goals is empty, so there is no win condition. Pick at least one "
                "of all_holes, hole_count, total_under_par and all_checks. For 'finish 40 holes at par or better' use "
                "goals: [hole_count], goal_hole_count: 40 and goal_score: par."
            )

    def _check_solo_weights(self) -> None:
        """The custom solo pool needs weights that are not negative, and something left to roll."""
        weights = self.options.solo_item_weights.value
        if any(int(weight) < 0 for weight in weights.values()):
            raise OptionError(
                f"Super Battle Golf ({self.player_name}): solo_item_weights has a negative weight. Use 0 to remove an item."
            )
        if weights and all(int(weight) == 0 for weight in weights.values()) and len(weights) >= len(ITEM_BOX_TYPES):
            raise OptionError(
                f"Super Battle Golf ({self.player_name}): solo_item_weights removes every item, so boxes would give nothing."
            )

    def _box_lock_item_for(self, hole: HoleInfo) -> str:
        """The item that unlocks the boxes of a hole, or an empty string when boxes are not locked."""
        mode = self.options.box_lock_mode.value
        if mode == BOX_LOCK_PER_HOLE:
            return box_lock_hole_item_name(hole)
        if mode == BOX_LOCK_PER_COURSE:
            return box_lock_course_item_name(hole.course)
        return ""

    def _box_lock_item_names(self) -> list[str]:
        """Every distinct box lock item this seed uses, in a stable order."""
        names: list[str] = []
        for course in self.included_courses:
            for hole in self.holes_by_course[course]:
                name = self._box_lock_item_for(hole)
                if name and name not in names:
                    names.append(name)
        return names

    def _starting_box_lock_items(self) -> list[str]:
        """Boxes are free on the holes you start with, so their lock items start in the inventory."""
        starting_holes = set(self.starting_holes)
        starting_courses = set(self.starting_courses)
        names: list[str] = []
        for course in self.included_courses:
            for hole in self.holes_by_course[course]:
                name = self._box_lock_item_for(hole)
                is_start = hole in starting_holes or course in starting_courses
                if name and is_start and name not in names:
                    names.append(name)
        return names

    def _resolve_power(self) -> None:
        """Work out the starting cap, step count and step size; full power with no steps when power is unrestricted."""
        if not self.options.restrict_power:
            self.starting_power_cap = MAX_POWER_CAP_PERCENT
            self.power_cap_steps = 0
            self.power_cap_increment = MAX_POWER_CAP_PERCENT
            return
        self.starting_power_cap = self.options.starting_power_cap.value
        self.power_cap_steps = self.options.power_cap_steps.value
        self.power_cap_increment = max(
            1, math.ceil((MAX_POWER_CAP_PERCENT - self.starting_power_cap) / self.power_cap_steps)
        )

    def _resolve_player_speed(self) -> None:
        """Percent each Progressive Player Speed item adds, so the last one reaches the maximum speed."""
        steps = self.options.player_speed_steps.value
        span = self.options.max_player_speed.value - BASE_PLAYER_SPEED_PERCENT
        self.player_speed_increment = max(1, math.ceil(span / steps))

    @property
    def has_player_speed_items(self) -> bool:
        return self.options.player_speed_mode == sbg_options.PlayerSpeedMode.option_progressive

    @property
    def has_wind_items(self) -> bool:
        return self.options.wind_mode == sbg_options.WindMode.option_progressive

    @property
    def starting_box_items(self) -> list[str]:
        """The item box items unlocked from the start, in the game's order. None unless item boxes are restricted."""
        return self._starting_box_items

    def _choose_starting_box_items(self) -> list[str]:
        """The named starting box items, or ``starting_box_item_count`` random ones when none are named.

        Returns:
            The chosen item types in the game's order; empty unless item boxes are restricted to unlocked items.
        """
        if self.options.item_box_mode != ITEM_BOX_UNLOCKED_ONLY:
            return []
        named = set(self.options.starting_box_items.value)
        if named:
            chosen = named
        else:
            count = min(self.options.starting_box_item_count.value, len(ITEM_BOX_TYPES))
            chosen = set(self.random.sample(ITEM_BOX_TYPES, count))
        return [item_type for item_type in ITEM_BOX_TYPES if item_type in chosen]

    @property
    def unlocks_individual_holes(self) -> bool:
        """True when every hole has its own access item, false when whole courses are unlocked at once."""
        return bool(self.options.restrict_holes) and self.options.unlock_mode == UNLOCK_INDIVIDUAL_HOLES

    @property
    def unlocks_whole_courses(self) -> bool:
        """True when each course has an access item (and holes are restricted at all)."""
        return bool(self.options.restrict_holes) and self.options.unlock_mode != UNLOCK_INDIVIDUAL_HOLES

    def _choose_courses(self) -> None:
        """Apply include/exclude options, then pick what is unlocked from the start."""
        included = set(self.options.include_courses.value) or set(COURSE_NAMES)
        included -= set(self.options.exclude_courses.value)
        if not included:
            raise OptionError(
                f"Super Battle Golf ({self.player_name}): include_courses and exclude_courses leave no courses. "
                "Remove a course from exclude_courses or add one to include_courses."
            )
        self.included_courses = [course for course in COURSE_NAMES if course in included]
        self.holes_by_course = {
            course: [hole for hole in HOLES if hole.course == course] for course in self.included_courses
        }
        if not self.options.restrict_holes:
            self.starting_holes = []
            self.starting_courses = []
        elif self.unlocks_individual_holes:
            pool_holes = [hole for course in self.included_courses for hole in self.holes_by_course[course]]
            start_count = min(self.options.starting_hole_count.value, len(pool_holes))
            self.starting_holes = sorted(self.random.sample(pool_holes, start_count), key=lambda hole: hole.global_index)
            self.starting_courses = []
        else:
            start_count = min(self.options.starting_course_count.value, len(self.included_courses))
            self.starting_courses = self.random.sample(self.included_courses, start_count)
            self.starting_holes = []

    def _choose_angles(self) -> None:
        """Work out which angles start unlocked and which are items."""
        if not self.options.restrict_angles:
            self.starting_angles = set(UNLOCKABLE_ANGLES) | {PUTT_ANGLE}
            self.pool_angles = []
            return
        self.starting_angles = {int(angle) for angle in self.options.starting_angles.value} | {PUTT_ANGLE}
        pool = {int(angle) for angle in self.options.angle_pool.value} - self.starting_angles
        self.pool_angles = sorted(pool)

    def bonus_locations_for(self, hole: HoleInfo) -> list[tuple[str, int]]:
        """The bonus location names and IDs to create for a hole.

        One per score tier from par up to the bonus_checks option, and only for tiers the hole can actually reach.
        """
        tier_count = min(self.options.bonus_checks.value, hole.bonus_tier_count)
        locations = [(hole.bonus_location_name(tier), hole.bonus_location_id(tier)) for tier in range(tier_count)]
        if self.options.speedrun_checks:
            locations.append((hole.speedrun_location_name, hole.speedrun_location_id))
        if self.options.chip_in_checks:
            locations.append((hole.chip_in_location_name, hole.chip_in_location_id))
        return locations

    def build_rule_for_hole(self, hole: HoleInfo) -> Rule | None:
        """Build the full access rule for one hole's location.

        In individual_holes mode the hole's own access item is required on top of any angle or power requirement.
        In whole_courses mode the course entrance carries the unlock, so only the requirement applies here.

        Args:
            hole: The hole.

        Returns:
            The rule, or None when the hole needs nothing beyond reaching its course.
        """
        requirement_rule = self._build_requirement_rule(hole)
        if not self.unlocks_individual_holes:
            return requirement_rule

        access_item = hole_item_name(hole)
        player = self.player
        if requirement_rule is None:
            return lambda state: state.has(access_item, player)
        return lambda state: state.has(access_item, player) and requirement_rule(state)

    def _build_requirement_rule(self, hole: HoleInfo) -> Rule | None:
        """The angle and power requirement for a hole, from the requirements data."""
        requirement = self._requirements.get(hole.global_index)
        if requirement is None:
            return None
        steps = power_steps_required(
            requirement.min_power_cap,
            self.starting_power_cap,
            self.power_cap_increment,
            self.power_cap_steps,
        )
        return build_hole_rule(
            self.player,
            requirement,
            available_from_start=self.starting_angles,
            unlockable_angles=self.starting_angles | set(self.pool_angles),
            has_free_aim_item=bool(self.options.free_aim_item) and bool(self.options.restrict_angles),
            power_steps=steps,
        )

    def create_regions(self) -> None:
        create_sbg_regions(self)

    def create_item(self, name: str) -> Item:
        return SbgItem(name, classify_item(name), self.item_name_to_id.get(name), self.player)

    def create_items(self) -> None:
        """Add every required item, then fill the remaining slots with filler and traps."""
        pool: list[Item] = [self.create_item(angle_item_name(angle)) for angle in self.pool_angles]
        if self.options.free_aim_item and self.options.restrict_angles:
            pool.append(self.create_item(FREE_AIM_ITEM_NAME))
        pool.extend(self.create_item(POWER_CAP_ITEM_NAME) for _ in range(self.power_cap_steps))
        if self.has_player_speed_items:
            pool.extend(self.create_item(PLAYER_SPEED_ITEM_NAME) for _ in range(self.options.player_speed_steps.value))
        if self.has_wind_items:
            pool.extend(self.create_item(WIND_ITEM_NAME) for _ in range(self.options.wind_unlock_steps.value))
        if self.unlocks_individual_holes:
            starting_holes = set(self.starting_holes)
            pool.extend(
                self.create_item(hole_item_name(hole))
                for course in self.included_courses
                for hole in self.holes_by_course[course]
                if hole not in starting_holes
            )
        elif self.unlocks_whole_courses:
            pool.extend(
                self.create_item(course_item_name(course))
                for course in self.included_courses
                if course not in self.starting_courses
            )
        if self.options.dive_unlock == DIVE_AS_ITEM:
            pool.append(self.create_item(DIVE_ITEM_NAME))
        if self.options.jump_unlock == JUMP_AS_ITEM:
            pool.append(self.create_item(JUMP_ITEM_NAME))
        if self.options.sidespin_mode == SIDESPIN_ITEM:
            pool.append(self.create_item(OVERCHARGE_ITEM_NAME))
        starting_locks = set(self._starting_box_lock_items())
        pool.extend(self.create_item(name) for name in self._box_lock_item_names() if name not in starting_locks)
        if self.options.item_box_mode == ITEM_BOX_UNLOCKED_ONLY:
            pool.extend(
                self.create_item(box_item_name(item_type))
                for item_type in ITEM_BOX_TYPES
                if item_type not in self.starting_box_items
            )

        total_locations = len(self.multiworld.get_unfilled_locations(self.player))
        # Bonus locations hold anything except progression, so the items the seed needs must fit in the base
        # locations (holes and the driving range) while everything else can also go in the bonus ones.
        core_locations = len(self.hole_locations) + (1 if self.options.include_driving_range else 0)
        required_count = len([item for item in pool if item.advancement])
        if required_count > core_locations:
            raise OptionError(
                f"Super Battle Golf ({self.player_name}): {required_count} required items need a place but only "
                f"{core_locations} locations can hold them. Raise starting_hole_count (or starting_course_count), "
                "include more courses or the driving range, or reduce power_cap_steps or the angle pool."
            )
        pool = self._trim_optional_items(pool, total_locations)
        filler_count = total_locations - len(pool)
        pool.extend(self.create_item(self._roll_filler_name()) for _ in range(filler_count))
        self.multiworld.itempool += pool

    def _trim_optional_items(self, pool: list[Item], location_count: int) -> list[Item]:
        """Move item box unlocks into the starting inventory until the pool fits the locations.

        Item box unlocks are only ``useful``, so handing them out at the start keeps the seed beatable and
        lets small pools (a single course, for example) generate instead of failing.

        Args:
            pool: The full item pool.
            location_count: How many locations are available.

        Returns:
            The pool, shortened if it was larger than the location count.
        """
        excess = len(pool) - location_count
        if excess <= 0:
            return pool
        box_items = [item for item in pool if item.classification == ItemClassification.useful]
        for item in self.random.sample(box_items, min(excess, len(box_items))):
            pool.remove(item)
            self.multiworld.push_precollected(item)
        return pool

    def _roll_filler_name(self) -> str:
        """Pick a trap (``trap_percentage``), a buff (``buff_percentage``) or the plain filler item.

        One roll decides: the first ``trap_percentage`` points of 100 are traps, the next ``buff_percentage`` points are
        buffs (cut short if the two add up to more than 100), and the rest is plain filler.
        """
        trap_weights = {name: getattr(self.options, option).value for name, option in TRAP_WEIGHT_OPTIONS.items()}
        buff_weights = {name: getattr(self.options, option).value for name, option in BUFF_WEIGHT_OPTIONS.items()}
        roll = self.random.random() * 100
        trap_limit = self.options.trap_percentage.value if sum(trap_weights.values()) else 0
        buff_limit = trap_limit + (self.options.buff_percentage.value if sum(buff_weights.values()) else 0)
        if roll < trap_limit:
            return self._weighted_choice(trap_weights)
        if roll < buff_limit:
            return self._weighted_choice(buff_weights)
        return self._random_consumable_name()

    def _random_consumable_name(self) -> str:
        """A random consumable: an item box item given straight away."""
        return consumable_item_name(self.random.choice(ITEM_BOX_TYPES))

    def _weighted_choice(self, weights: dict[str, int]) -> str:
        """Pick a name in proportion to its weight."""
        names = list(weights)
        return self.random.choices(names, weights=[weights[name] for name in names])[0]

    def get_filler_item_name(self) -> str:
        return self._random_consumable_name()

    def fill_slot_data(self) -> dict[str, Any]:
        """Everything the in-game mod needs to know about this seed."""
        return {
            "world_version": WORLD_VERSION,
            # The item types this seed can lock. The mod leaves any other type free.
            "box_item_types": list(ITEM_BOX_TYPES),
            # The ids of every chosen win condition; all of them must be met.
            "goals": sorted(GOAL_IDS_BY_NAME[name] for name in (set(self.options.goals.value) or {DEFAULT_GOAL_NAME})),
            # The data storage key the mod keeps the goal progress in, for the tracker to read.
            "goal_progress_key": f"{GOAL_PROGRESS_KEY_PREFIX}{self.player}",
            "goal_hole_count": self.options.goal_hole_count.value,
            "goal_score": self.options.goal_score.value,
            "score_needed": self.options.score_needed.value,
            "starting_angles": sorted(self.starting_angles),
            "angle_pool": self.pool_angles,
            "free_aim_item": bool(self.options.free_aim_item),
            "starting_power_cap": self.starting_power_cap,
            "power_cap_steps": self.power_cap_steps,
            "power_cap_increment": self.power_cap_increment,
            # Which settings the seed controls. A setting that is not restricted stays free in game.
            "restrict_angles": bool(self.options.restrict_angles),
            "restrict_power": bool(self.options.restrict_power),
            "restrict_holes": bool(self.options.restrict_holes),
            "wind_mode": self.options.wind_mode.value,
            "wind_unlock_steps": self.options.wind_unlock_steps.value if self.has_wind_items else 0,
            "player_speed_mode": self.options.player_speed_mode.value,
            "player_speed_steps": self.options.player_speed_steps.value if self.has_player_speed_items else 0,
            "player_speed_increment": self.player_speed_increment,
            "max_player_speed": self.options.max_player_speed.value,
            "include_driving_range": bool(self.options.include_driving_range),
            "driving_range_location_id": DRIVING_RANGE_LOCATION_ID,
            "hole_location_id_offset": HOLE_LOCATION_ID_OFFSET,
            "bonus_checks": self.options.bonus_checks.value,
            # Tier N (0 = par) of hole H has location ID bonus_tier_id_offsets[N] + H.
            "bonus_tier_id_offsets": [BONUS_TIER_ID_BASE + tier * BONUS_TIER_ID_STEP for tier in range(MAX_BONUS_TIERS)],
            "speedrun_checks": bool(self.options.speedrun_checks),
            "chip_in_checks": bool(self.options.chip_in_checks),
            # The speedrun and chip-in location of hole H are these offsets plus H.
            "speedrun_location_id_offset": SPEEDRUN_ID_BASE,
            "chip_in_location_id_offset": CHIP_IN_ID_BASE,
            # The par each hole had when this seed was made, which decides which bonus tiers exist for it.
            "hole_pars": [hole.par for hole in HOLES],
            "included_courses": self.included_courses,
            # Indexed by the hole's global index so the mod can tell which course a hole belongs to without
            # depending on the game's display language.
            "course_of_hole": [hole.course for hole in HOLES],
            "unlock_mode": self.options.unlock_mode.value,
            # The access item for each hole, indexed by global index, so the mod can match items to holes.
            "hole_access_items": [hole_item_name(hole) for hole in HOLES],
            "starting_courses": self.starting_courses,
            "item_box_mode": self.options.item_box_mode.value,
            "death_link": bool(self.options.death_link),
            "dive_unlock": self.options.dive_unlock.value,
            "jump_unlock": self.options.jump_unlock.value,
            "control_trap_seconds": self.options.control_trap_seconds.value,
            "power_surge_seconds": self.options.power_surge_seconds.value,
            "goal_under_par": self.options.goal_under_par.value,
            "par_time": self.options.par_time.value,
            "solo_item_pool": self.options.solo_item_pool.value,
            # Item type -> relative weight for the custom solo pool; items left out use the game-pool average.
            "solo_item_weights": {name: int(weight) for name, weight in self.options.solo_item_weights.value.items()},
            "sidespin_mode": self.options.sidespin_mode.value,
            "box_lock_mode": self.options.box_lock_mode.value,
            # The item that unlocks the boxes on each hole, indexed by global index ("" when boxes are not locked).
            "hole_box_items": [self._box_lock_item_for(hole) for hole in HOLES],
            "walking_only_trap_seconds": self.options.walking_only_trap_seconds.value,
            "angle_lock_trap_seconds": self.options.angle_lock_trap_seconds.value,
            "unlockable_angles": list(UNLOCKABLE_ANGLES),
        }

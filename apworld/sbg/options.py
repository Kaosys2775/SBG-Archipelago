"""YAML options for the Super Battle Golf world."""

from dataclasses import dataclass
from typing import Any

from Options import Choice, DeathLink, DefaultOnToggle, OptionDict, OptionSet, PerGameCommonOptions, Range, Toggle
from Utils import is_iterable_except_str

from .constants import (
    ANGLE_STEP,
    BONUS_ALBATROSS,
    BONUS_BIRDIE,
    BONUS_CONDOR,
    BONUS_EAGLE,
    BONUS_NONE,
    BONUS_PAR,
    DEFAULT_STARTING_BOX_ITEM_COUNT,
    DIVE_AS_ITEM,
    DIVE_FROM_START,
    DEFAULT_GOAL_NAME,
    GOAL_IDS_BY_NAME,
    JUMP_AS_ITEM,
    JUMP_FROM_START,
    ITEM_BOX_TYPES,
    ITEM_BOX_UNLOCKED_ONLY,
    ITEM_BOX_VANILLA,
    MAX_ANGLE,
    MIN_UNLOCKABLE_ANGLE,
    SCORE_ANY,
    SCORE_BIRDIE,
    SCORE_EAGLE,
    SCORE_PAR,
    UNLOCK_INDIVIDUAL_HOLES,
    UNLOCK_WHOLE_COURSES,
)
from .locations import COURSE_NAMES

VALID_ANGLE_KEYS = {str(angle) for angle in range(MIN_UNLOCKABLE_ANGLE, MAX_ANGLE + 1, ANGLE_STEP)}
# Angle 0 (a flat putt) is always available, so it is accepted here but never needs unlocking.
VALID_STARTING_ANGLE_KEYS = VALID_ANGLE_KEYS | {"0"}


class Goals(OptionSet):
    """The win conditions. Pick one or several; you win when you have met all of them.

    all_holes: finish every hole in the pool well enough (see goal_score).
    hole_count: finish a set number of holes well enough (see goal_hole_count and goal_score).
    total_under_par: be goal_under_par strokes under par in total across your best goal_hole_count holes.
    all_checks: complete every check on goal_hole_count holes.

    For example ``goals: [all_holes, total_under_par]``.
    """

    display_name = "Goals"
    valid_keys = frozenset(GOAL_IDS_BY_NAME)
    default = frozenset({DEFAULT_GOAL_NAME})


class GoalUnderPar(Range):
    """Strokes under par you need in total when goals includes total_under_par (9 means -9 over goal_hole_count holes).

    Each hole counts its best result, and only your best goal_hole_count holes are added up.
    """

    display_name = "Goal Under Par"
    range_start = 1
    range_end = 200
    default = 9


class GoalHoleCount(Range):
    """Holes the hole_count, total_under_par and all_checks goals are about. Clamped to the holes in your pool.

    For example goal total_under_par with 18 holes and goal_under_par 9 is "-9 over 18 holes", and goal all_checks with
    36 holes is "every check on 36 holes".
    """

    display_name = "Goal Hole Count"
    range_start = 1
    range_end = 99
    default = 40


class GoalScore(Choice):
    """How well a hole must be played to count towards your goal. Separate from score_needed, which is about checks.

    any: finishing the hole is enough.
    par: finish at par or better. This is the default.
    birdie: finish under par (birdie or better).
    eagle: finish at eagle or better (a hole in one always counts).
    """

    display_name = "Goal Score"
    option_any = SCORE_ANY
    option_par = SCORE_PAR
    option_birdie = SCORE_BIRDIE
    option_eagle = SCORE_EAGLE
    default = SCORE_PAR


class ScoreNeeded(Choice):
    """How well you must score on a hole for its check to be sent.

    any: finishing the hole is enough.
    par: finish at par or better.
    birdie: finish at birdie or better.
    eagle: finish at eagle or better (a hole in one always counts).
    """

    display_name = "Score Needed"
    option_any = SCORE_ANY
    option_par = SCORE_PAR
    option_birdie = SCORE_BIRDIE
    option_eagle = SCORE_EAGLE
    default = SCORE_ANY


class AngleSet(OptionSet):
    """A set of angles written as numbers in YAML (``[0, 60]``), which YAML parses as integers."""

    @classmethod
    def from_any(cls, data: Any) -> "AngleSet":
        if is_iterable_except_str(data):
            return cls([str(angle) for angle in data])
        return super().from_any(data)


class StartingAngles(AngleSet):
    """Aim angles (degrees) you can use from the start. Putting (0) is always available."""

    display_name = "Starting Angles"
    valid_keys = VALID_STARTING_ANGLE_KEYS
    default = frozenset({"60"})


class AnglePool(AngleSet):
    """Angles (degrees) that become items you must find. Starting angles are removed from this pool."""

    display_name = "Angle Pool"
    valid_keys = VALID_ANGLE_KEYS
    default = frozenset({"10", "20", "30", "45"})


class FreeAimItem(Toggle):
    """Add a "Free Aim" item that unlocks every angle between 0 and the maximum."""

    display_name = "Free Aim Item"
    default = 1


class StartingPowerCap(Range):
    """Swing power cap (percent of full power) you start with.

    The cap scales every shot. Charging past a full bar still overcharges, as in the normal game.
    """

    display_name = "Starting Power Cap"
    range_start = 5
    range_end = 100
    default = 25


class PowerCapSteps(Range):
    """How many Progressive Power Cap items there are. Together they raise the cap from its start to 100%.

    The default of 3 steps from the default 25% start adds 25 percentage points each: 50%, 75% and 100%.
    """

    display_name = "Power Cap Steps"
    range_start = 1
    range_end = 10
    default = 3


class EarlyPower(DefaultOnToggle):
    """Place every Progressive Power Cap item early in the multiworld, in the first spheres.

    Most holes cannot be finished at par with a low power cap, so this keeps the first part of the game playable. Turn it
    off to let the power items land anywhere.
    """

    display_name = "Early Power Cap Items"


class BonusChecks(Choice):
    """Extra checks for playing each hole well: one per score tier, from par up to the tier you choose.

    none: no bonus checks.
    par: a check per hole for finishing at par or better.
    birdie: also birdie or better.
    eagle: also eagle or better.
    albatross: also albatross or better.
    condor: every tier. Condor is off by default because it is very hard.

    A tier only exists on a hole where it is possible (an albatross needs at least a par 4, and a condor a par 6 or
    higher, since on a par 5 it would be a hole in one). A hole in one counts for every tier. Bonus checks never hold
    anything you need to finish: only filler, traps and item box unlocks. They also give traps and filler a place to
    go, since otherwise the item pool is completely full at the default settings.
    """

    display_name = "Bonus Checks"
    option_none = BONUS_NONE
    option_par = BONUS_PAR
    option_birdie = BONUS_BIRDIE
    option_eagle = BONUS_EAGLE
    option_albatross = BONUS_ALBATROSS
    option_condor = BONUS_CONDOR
    alias_par_and_birdie = BONUS_BIRDIE
    default = BONUS_ALBATROSS


class SpeedrunChecks(Toggle):
    """A check on every hole for earning the game's speedrun bonus: finish the hole fast enough for its par.

    The game decides the time limit itself. Like the other bonus checks it never holds anything you need to finish.
    """

    display_name = "Speedrun Checks"
    default = 1


class ChipInChecks(Toggle):
    """A check on every hole for earning the game's chip-in bonus: hole out from far enough away, not from the green.

    The game decides the distance itself. Like the other bonus checks it never holds anything you need to finish.
    """

    display_name = "Chip-In Checks"
    default = 1


class IncludeDrivingRange(Toggle):
    """Add a location for completing the driving range."""

    display_name = "Include Driving Range"
    default = 1


class IncludeCourses(OptionSet):
    """Courses whose holes are in the pool. Leave empty to include every course."""

    display_name = "Include Courses"
    valid_keys = set(COURSE_NAMES)
    default = frozenset()


class ExcludeCourses(OptionSet):
    """Courses removed from the pool. Applied after include_courses."""

    display_name = "Exclude Courses"
    valid_keys = set(COURSE_NAMES)
    default = frozenset()


class UnlockMode(Choice):
    """What one access item unlocks.

    individual_holes: every hole has its own access item. Holes you have not unlocked cannot be played.
    whole_courses: one item per course (Coast, Forest, Desert, Snow, City, Lava) unlocks all of that course's holes.
    """

    display_name = "Unlock Mode"
    option_individual_holes = UNLOCK_INDIVIDUAL_HOLES
    option_whole_courses = UNLOCK_WHOLE_COURSES
    default = UNLOCK_INDIVIDUAL_HOLES


class StartingHoleCount(Range):
    """How many holes are unlocked from the start, chosen at random. Only used with individual_holes.

    Every hole not unlocked at the start is an item in the pool, so a low number leaves little room for anything
    else. If the pool no longer fits your locations, item box unlocks are moved into your starting inventory.
    With the default of 18 the pool is completely full, so there are no filler items or traps; raise this to leave
    room for them (36 leaves about 8 free slots).
    """

    display_name = "Starting Hole Count"
    range_start = 1
    range_end = 99
    default = 18


class StartingCourseCount(Range):
    """How many courses are unlocked from the start, chosen at random. Only used with whole_courses."""

    display_name = "Starting Course Count"
    range_start = 1
    range_end = 6
    default = 2


class ItemBoxMode(Choice):
    """How item boxes behave.

    vanilla: boxes roll from the normal item pool.
    unlocked_only: boxes only give items you have received. Which ones you start with is
    starting_box_items, or starting_box_item_count random ones.
    """

    display_name = "Item Box Mode"
    option_vanilla = ITEM_BOX_VANILLA
    option_unlocked_only = ITEM_BOX_UNLOCKED_ONLY
    default = ITEM_BOX_UNLOCKED_ONLY


class StartingBoxItems(OptionSet):
    """Item box items you start with when item_box_mode is unlocked_only, if you want to choose them yourself.

    Valid names are the game's item names, for example Coffee, Airhorn or RocketLauncher. Leave it empty (the default)
    and starting_box_item_count random ones are picked instead. The rest become items to find.
    """

    display_name = "Starting Box Items"
    valid_keys = frozenset(ITEM_BOX_TYPES)
    default = frozenset()


class StartingBoxItemCount(Range):
    """How many item box items you start with, picked at random, when starting_box_items is empty.

    0 means you start with none: item boxes then give nothing until you find your first item box unlock.
    """

    display_name = "Starting Box Item Count"
    range_start = 0
    range_end = len(ITEM_BOX_TYPES)
    default = DEFAULT_STARTING_BOX_ITEM_COUNT


class TrapPercentage(Range):
    """Percent of filler items that are replaced by traps. Zero (the default) means no traps at all."""

    display_name = "Trap Percentage"
    range_start = 0
    range_end = 100
    default = 0


class IceTrapWeight(Range):
    """Relative chance a trap is an Ice Block trap."""

    display_name = "Ice Trap Weight"
    range_start = 0
    range_end = 100
    default = 20


class PenaltyStrokeTrapWeight(Range):
    """Relative chance a trap is a Penalty Stroke trap."""

    display_name = "Penalty Stroke Trap Weight"
    range_start = 0
    range_end = 100
    default = 20


class BallResetTrapWeight(Range):
    """Relative chance a trap is a Ball Reset trap."""

    display_name = "Ball Reset Trap Weight"
    range_start = 0
    range_end = 100
    default = 15


class ButterfingersTrapWeight(Range):
    """Relative chance a trap is a Butterfingers trap (your next swing is a forced fumble)."""

    display_name = "Butterfingers Trap Weight"
    range_start = 0
    range_end = 100
    default = 15


class MineFieldTrapWeight(Range):
    """Relative chance a trap is a Mine Field trap."""

    display_name = "Mine Field Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class HighWindTrapWeight(Range):
    """Relative chance a trap is a High Wind trap (strong wind for the current hole only)."""

    display_name = "High Wind Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class FlashbangTrapWeight(Range):
    """Relative chance a trap is a Flashbang trap."""

    display_name = "Flashbang Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class WalkingOnlyTrapWeight(Range):
    """Relative chance a trap is a Walking Only trap: you can only walk (no sprinting or diving) for a while."""

    display_name = "Walking Only Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class PickpocketTrapWeight(Range):
    """Relative chance a trap is a Pickpocket trap: you lose every item you are carrying."""

    display_name = "Pickpocket Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class AngleLockTrapWeight(Range):
    """Relative chance a trap is an Angle Lock trap: your aim is stuck on one of your unlocked angles for a while."""

    display_name = "Angle Lock Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class WalkingOnlyTrapSeconds(Range):
    """How long a Walking Only trap lasts. It also ends when the hole does."""

    display_name = "Walking Only Trap Seconds"
    range_start = 5
    range_end = 300
    default = 60


class AngleLockTrapSeconds(Range):
    """How long an Angle Lock trap lasts. It also ends when the hole does."""

    display_name = "Angle Lock Trap Seconds"
    range_start = 5
    range_end = 300
    default = 60


class DiveUnlock(Choice):
    """Whether diving is something you have to earn.

    from_start: you can dive from the start, as in the normal game.
    item: diving is locked until you find the Dive item.
    """

    display_name = "Dive Unlock"
    option_from_start = DIVE_FROM_START
    option_item = DIVE_AS_ITEM
    default = DIVE_AS_ITEM


class JumpUnlock(Choice):
    """Whether jumping is something you have to earn.

    from_start: you can jump from the start, as in the normal game.
    item: jumping is locked until you find the Jump item. This is the default.
    """

    display_name = "Jump Unlock"
    option_from_start = JUMP_FROM_START
    option_item = JUMP_AS_ITEM
    default = JUMP_AS_ITEM


class InverseControlsTrapWeight(Range):
    """Relative chance a trap is an Inverse Controls trap: forward/back and left/right swap, and jump and walk swap."""

    display_name = "Inverse Controls Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class InvertedMouseTrapWeight(Range):
    """Relative chance a trap is an Inverted Mouse trap: the camera and aim move the opposite way to the mouse."""

    display_name = "Inverted Mouse Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class FlippedMeterTrapWeight(Range):
    """Relative chance a trap is a Flipped Meter trap: the swing power bar is shown upside down."""

    display_name = "Flipped Meter Trap Weight"
    range_start = 0
    range_end = 100
    default = 10


class ControlTrapSeconds(Range):
    """How long the Inverse Controls, Inverted Mouse and Flipped Meter traps last. They also end with the hole."""

    display_name = "Control Trap Seconds"
    range_start = 5
    range_end = 300
    default = 45


class BuffPercentage(Range):
    """Percent of filler items that are replaced by helpful buffs. The rest of the filler is consumables (an item box item
    given straight away) and, if you ask for them, traps."""

    display_name = "Buff Percentage"
    range_start = 0
    range_end = 100
    default = 20


class MulliganWeight(Range):
    """Relative chance a buff is a Mulligan: it gives back one stroke on the hole you are playing."""

    display_name = "Mulligan Weight"
    range_start = 0
    range_end = 100
    default = 20


class SpeedBoostWeight(Range):
    """Relative chance a buff is a Speed Boost: the speed boost you get from a perfect tee-off shot."""

    display_name = "Speed Boost Weight"
    range_start = 0
    range_end = 100
    default = 20


class MagnetShieldWeight(Range):
    """Relative chance a buff is a Magnet Shield: the electromagnet's shield around you."""

    display_name = "Magnet Shield Weight"
    range_start = 0
    range_end = 100
    default = 20


class PowerSurgeWeight(Range):
    """Relative chance a buff is a Power Surge: your shots are twice as strong for a while."""

    display_name = "Power Surge Weight"
    range_start = 0
    range_end = 100
    default = 20


class GiantBurgerWeight(Range):
    """Relative chance a buff is a Giant Burger: you instantly become giant, as if you had eaten a Jumbo Burger."""

    display_name = "Giant Burger Weight"
    range_start = 0
    range_end = 100
    default = 20


class PowerSurgeSeconds(Range):
    """How long a Power Surge lasts. It also ends with the hole."""

    display_name = "Power Surge Seconds"
    range_start = 5
    range_end = 120
    default = 30


class ParTime(Choice):
    """The game's "Par Time Per Hole" rule: each hole ends after 30 seconds per stroke of par.

    on: the rule is on and locked. off: the rule is off and locked, so there is no time pressure. free: the lobby decides.
    """

    display_name = "Par Time Per Hole"
    # Off is 0 and on is 1 because YAML turns an unquoted off/on into false/true, which Archipelago reads as 0/1.
    option_off = 0
    option_on = 1
    option_free = 2
    default = 1


class RestrictAngles(DefaultOnToggle):
    """Lock the aim angles until you find them. Turn off to aim at any angle from the start, with no angle items."""

    display_name = "Restrict Aim Angles"


class RestrictPower(DefaultOnToggle):
    """Cap your swing power until you find Progressive Power Cap items. Turn off to leave swing power to the lobby."""

    display_name = "Restrict Swing Power"


class RestrictHoles(DefaultOnToggle):
    """Lock holes (or courses) until you find them. Turn off to play every hole from the start, with no hole items."""

    display_name = "Restrict Holes"


class WindMode(Choice):
    """How the lobby's Wind setting is handled.

    progressive: wind starts on Low and each Progressive Wind item unlocks the next setting (Off, Moderate, High,
    Escalating). locked: wind stays on Low. free: the lobby decides.
    """

    display_name = "Wind"
    option_progressive = 0
    option_locked = 1
    option_free = 2
    default = 0


class WindUnlockSteps(Range):
    """How many Progressive Wind items there are, when wind is progressive: 1 unlocks Off, 2 Moderate, 3 High, 4 Escalating."""

    display_name = "Wind Unlock Steps"
    range_start = 1
    range_end = 4
    default = 3


class PlayerSpeedMode(Choice):
    """How the lobby's Player Speed setting is handled.

    progressive: speed starts at 100% and each Progressive Player Speed item raises the highest allowed speed.
    locked: speed stays at 100%. free: the lobby decides.
    """

    display_name = "Player Speed"
    option_progressive = 0
    option_locked = 1
    option_free = 2
    default = 0


class PlayerSpeedSteps(Range):
    """How many Progressive Player Speed items there are, when player speed is progressive."""

    display_name = "Player Speed Steps"
    range_start = 1
    range_end = 8
    default = 4


class MaxPlayerSpeed(Range):
    """The highest player speed (percent) once every Progressive Player Speed item is found."""

    display_name = "Maximum Player Speed"
    range_start = 150
    range_end = 500
    default = 300


class SoloItemPool(Range):
    """Which item pool item boxes use when you play alone.

    0: a custom pool of every item, with the odds from solo_item_weights (by default the average of the game's pools).
    1 to 4: one of the game's own pools, from "in the lead" (1) up to furthest behind (4).

    Playing alone you are always the leader, which gives the stingiest game pool, hence the custom one. With other
    players in the lobby the game's own pools apply and this is ignored. The pause menu shows the odds in use.
    """

    display_name = "Solo Item Pool"
    range_start = 0
    range_end = 4
    default = 0


class SoloItemWeights(OptionDict):
    """The odds of each item in the custom solo pool (solo_item_pool 0), as relative weights, for example
    ``{Coffee: 10, Railgun: 2}``. Items you leave out keep the average of the game's pools; a weight of 0 removes an item.
    Item boxes still only give items you have unlocked. Item names are the game's: Coffee, DuelingPistol, ElephantGun, Airhorn, SpringBoots, GolfCart, RocketLauncher, Landmine, Electromagnet, OrbitalLaser, RocketDriver, FreezeBomb, SmokeBomb, FlashCamera, Thunderstorm, Railgun, JumboBurger, Fireball, Switcheroo, Wall.
    """

    display_name = "Solo Item Weights"
    valid_keys = frozenset(ITEM_BOX_TYPES)
    default: dict = {}


class SidespinMode(Choice):
    """The game's "Overcharge Sidespin" rule: an overcharged swing gets a random side spin.

    item: the rule is on and locked until you find the Overcharge Control item, then the lobby decides (so you can turn it
    off). locked: always on. free: the lobby decides from the start.
    """

    display_name = "Overcharge Sidespin"
    option_item = 0
    option_locked = 1
    option_free = 2
    default = 0


class BoxLockMode(Choice):
    """Whether the item boxes on a hole can be picked up from the start.

    off: boxes always work. per_hole: the boxes on a hole stay locked until you find that hole's "Item Boxes" item (you
    start with those of your starting holes). per_course: one item unlocks the boxes of a whole course.
    """

    display_name = "Item Box Locks"
    option_off = 0
    option_per_hole = 1
    option_per_course = 2
    default = 1


@dataclass
class SbgOptions(PerGameCommonOptions):
    """All options for Super Battle Golf, in the order they appear in the YAML template."""

    goals: Goals
    goal_hole_count: GoalHoleCount
    goal_under_par: GoalUnderPar
    goal_score: GoalScore
    score_needed: ScoreNeeded
    bonus_checks: BonusChecks
    speedrun_checks: SpeedrunChecks
    chip_in_checks: ChipInChecks
    starting_angles: StartingAngles
    angle_pool: AnglePool
    free_aim_item: FreeAimItem
    starting_power_cap: StartingPowerCap
    power_cap_steps: PowerCapSteps
    early_power: EarlyPower
    restrict_angles: RestrictAngles
    restrict_power: RestrictPower
    restrict_holes: RestrictHoles
    wind_mode: WindMode
    wind_unlock_steps: WindUnlockSteps
    player_speed_mode: PlayerSpeedMode
    player_speed_steps: PlayerSpeedSteps
    max_player_speed: MaxPlayerSpeed
    include_driving_range: IncludeDrivingRange
    include_courses: IncludeCourses
    exclude_courses: ExcludeCourses
    unlock_mode: UnlockMode
    starting_hole_count: StartingHoleCount
    starting_course_count: StartingCourseCount
    item_box_mode: ItemBoxMode
    starting_box_items: StartingBoxItems
    starting_box_item_count: StartingBoxItemCount
    trap_percentage: TrapPercentage
    ice_trap_weight: IceTrapWeight
    penalty_stroke_trap_weight: PenaltyStrokeTrapWeight
    ball_reset_trap_weight: BallResetTrapWeight
    butterfingers_trap_weight: ButterfingersTrapWeight
    mine_field_trap_weight: MineFieldTrapWeight
    high_wind_trap_weight: HighWindTrapWeight
    flashbang_trap_weight: FlashbangTrapWeight
    walking_only_trap_weight: WalkingOnlyTrapWeight
    pickpocket_trap_weight: PickpocketTrapWeight
    angle_lock_trap_weight: AngleLockTrapWeight
    walking_only_trap_seconds: WalkingOnlyTrapSeconds
    angle_lock_trap_seconds: AngleLockTrapSeconds
    dive_unlock: DiveUnlock
    jump_unlock: JumpUnlock
    inverse_controls_trap_weight: InverseControlsTrapWeight
    inverted_mouse_trap_weight: InvertedMouseTrapWeight
    flipped_meter_trap_weight: FlippedMeterTrapWeight
    control_trap_seconds: ControlTrapSeconds
    buff_percentage: BuffPercentage
    mulligan_weight: MulliganWeight
    speed_boost_weight: SpeedBoostWeight
    magnet_shield_weight: MagnetShieldWeight
    power_surge_weight: PowerSurgeWeight
    giant_burger_weight: GiantBurgerWeight
    power_surge_seconds: PowerSurgeSeconds
    par_time: ParTime
    solo_item_pool: SoloItemPool
    solo_item_weights: SoloItemWeights
    sidespin_mode: SidespinMode
    box_lock_mode: BoxLockMode
    death_link: DeathLink

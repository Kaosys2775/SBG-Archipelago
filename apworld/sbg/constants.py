"""Names and numeric constants shared across the Super Battle Golf apworld.

Item and location IDs are derived from fixed orderings in this module and in
``items.py``. Do not reorder or insert into them without a new WORLD_VERSION,
or existing seeds and trackers break.
"""

GAME_NAME = "Super Battle Golf"
# Keep in step with archipelago.json and the mod's WorldVersionCheck. Bump it when items, locations or slot data change
# in a way an older mod can't read; CHANGELOG.md records what each version added.
WORLD_VERSION = "0.11.3"

# Item IDs count up from BASE_ID, location IDs likewise; the two spaces are independent.
BASE_ID = 0x5B6000

DRIVING_RANGE_NAME = "Driving Range"
DRIVING_RANGE_LOCATION_NAME = "Complete Driving Range"
DRIVING_RANGE_LOCATION_ID = BASE_ID
# Hole locations follow the driving range, keyed by the hole's global index in the game.
HOLE_LOCATION_ID_OFFSET = BASE_ID + 1

# Bonus score locations: extra checks per hole for playing it well, one per score tier up to the chosen one. They hold
# only filler, traps and useful items (never anything the seed needs), so how well you play cannot stop you finishing.
# The option value is the number of tiers included, so it doubles as an index limit.
BONUS_NONE = 0
BONUS_PAR = 1
BONUS_BIRDIE = 2
BONUS_EAGLE = 3
BONUS_ALBATROSS = 4
BONUS_CONDOR = 5
BONUS_TIER_NAMES = ("Par", "Birdie", "Eagle", "Albatross", "Condor")
MAX_BONUS_TIERS = len(BONUS_TIER_NAMES)
# Tier N is N strokes under par. A tier that needs a hole in one is not a fair check (many holes cannot be holed in one), so a
# hole has tiers only up to par minus one: a par 3 has par and birdie, a par 6 has up to condor.
# Tier N's location IDs start at BONUS_TIER_ID_BASE + N * BONUS_TIER_ID_STEP, plus the hole's global index.
BONUS_TIER_ID_BASE = BASE_ID + 1000
BONUS_TIER_ID_STEP = 1000

# Two more per-hole checks the game itself judges: a speedrun (finishing under the game's time for the hole's par) and a
# chip-in (holing out from far enough away, not from the green). They follow the score tiers in the ID space and, like
# them, only ever hold items the seed does not need.
SPEEDRUN_ID_BASE = BONUS_TIER_ID_BASE + MAX_BONUS_TIERS * BONUS_TIER_ID_STEP
CHIP_IN_ID_BASE = SPEEDRUN_ID_BASE + BONUS_TIER_ID_STEP

VICTORY_ITEM_NAME = "Victory"
VICTORY_LOCATION_NAME = "Finish Line"

# Aim angles are continuous in game; items unlock them in steps of this many degrees.
ANGLE_STEP = 5
MIN_UNLOCKABLE_ANGLE = 5
MAX_ANGLE = 60
PUTT_ANGLE = 0

FREE_AIM_ITEM_NAME = "Free Aim"
# Diving is an ability the player can be made to earn. dive_unlock option values:
DIVE_ITEM_NAME = "Dive"
DIVE_FROM_START = 0
DIVE_AS_ITEM = 1
# Jumping can be locked the same way. jump_unlock option values:
JUMP_ITEM_NAME = "Jump"
JUMP_FROM_START = 0
JUMP_AS_ITEM = 1
POWER_CAP_ITEM_NAME = "Progressive Power Cap"
PLAYER_SPEED_ITEM_NAME = "Progressive Player Speed"
WIND_ITEM_NAME = "Progressive Wind"
BASE_PLAYER_SPEED_PERCENT = 100
MAX_POWER_CAP_PERCENT = 100

OVERCHARGE_ITEM_NAME = "Overcharge Control"
# sidespin_mode option values: the game's Overcharge Sidespin rule (random side spin when a swing is overcharged).
SIDESPIN_ITEM = 0
SIDESPIN_LOCKED = 1
SIDESPIN_FREE = 2

# Item box locks: with box_lock_mode set, the boxes on a hole (or course) cannot be picked up until its item is found.
BOX_LOCK_ITEM_PREFIX = "Item Boxes: "
BOX_LOCK_OFF = 0
BOX_LOCK_PER_HOLE = 1
BOX_LOCK_PER_COURSE = 2

# The filler: one named consumable per item box type, which gives exactly that item when a hole is under way.
CONSUMABLE_ITEM_PREFIX = "Consumable: "

# score_needed option values map onto the game's StrokesUnderParType.
SCORE_ANY = 0
SCORE_PAR = 1
SCORE_BIRDIE = 2
SCORE_EAGLE = 3

# unlock_mode option values: what one access item unlocks.
UNLOCK_INDIVIDUAL_HOLES = 0
UNLOCK_WHOLE_COURSES = 1

GOAL_ALL_HOLES = 0
GOAL_HOLE_COUNT = 1
# Be a total number of strokes under par across the best goal_hole_count holes.
GOAL_UNDER_PAR_TOTAL = 2
# Complete every check on goal_hole_count holes.
GOAL_ALL_CHECKS = 3
# The names a YAML uses in the goals option, and the ids the mod reads from slot data.
GOAL_IDS_BY_NAME = {
    "all_holes": GOAL_ALL_HOLES,
    "hole_count": GOAL_HOLE_COUNT,
    "total_under_par": GOAL_UNDER_PAR_TOTAL,
    "all_checks": GOAL_ALL_CHECKS,
}
DEFAULT_GOAL_NAME = "all_holes"
# Where the mod publishes goal progress in Archipelago's data storage, for the tracker. The slot number is added.
GOAL_PROGRESS_KEY_PREFIX = "sbg_goal_progress_"

ITEM_BOX_VANILLA = 0
ITEM_BOX_UNLOCKED_ONLY = 1

# How many item box items are unlocked from the start, picked at random, unless the YAML names them. With none
# unlocked, boxes give nothing.
DEFAULT_STARTING_BOX_ITEM_COUNT = 2

# Matches the game's ItemType enum, minus None.
ITEM_BOX_TYPES = (
    "Coffee",
    "DuelingPistol",
    "ElephantGun",
    "Airhorn",
    "SpringBoots",
    "GolfCart",
    "RocketLauncher",
    "Landmine",
    "Electromagnet",
    "OrbitalLaser",
    "RocketDriver",
    "FreezeBomb",
    "SmokeBomb",
    "FlashCamera",
    "Thunderstorm",
    "Railgun",
    "JumboBurger",
    "Fireball",
    "Switcheroo",
    "Wall",
)

BOX_ITEM_PREFIX = "Item Box: "
ANGLE_ITEM_PREFIX = "Angle "
COURSE_ITEM_SUFFIX = " Access"
HOLE_ITEM_PREFIX = "Hole Access: "

HOLE_REQUIREMENTS_FILE = "data/hole_requirements.json"
HOLES_FILE = "data/holes.json"

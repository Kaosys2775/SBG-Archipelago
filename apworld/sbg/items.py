"""Item names, IDs and classifications.

IDs come from the position in ``_ORDERED_ITEM_NAMES``, except for the items game 1.5.0 added, which have fixed IDs. Do not reorder or
insert; a changed order needs a new WORLD_VERSION.
"""

from BaseClasses import Item, ItemClassification

from .constants import (
    ANGLE_ITEM_PREFIX,
    ANGLE_STEP,
    BASE_ID,
    BOX_ITEM_PREFIX,
    COURSE_ITEM_SUFFIX,
    DIVE_ITEM_NAME,
    BOX_LOCK_ITEM_PREFIX,
    CONSUMABLE_ITEM_PREFIX,
    FREE_AIM_ITEM_NAME,
    GAME_NAME,
    HOLE_ITEM_PREFIX,
    ITEM_BOX_TYPES,
    JUMP_ITEM_NAME,
    MAX_ANGLE,
    MIN_UNLOCKABLE_ANGLE,
    OVERCHARGE_ITEM_NAME,
    PLAYER_SPEED_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    VICTORY_ITEM_NAME,
    WIND_ITEM_NAME,
)
from .locations import COURSE_NAMES, HOLES, HoleInfo


class SbgItem(Item):
    """An item belonging to the Super Battle Golf world."""

    game = GAME_NAME

TRAP_ICE = "Ice Block Trap"
TRAP_PENALTY_STROKE = "Penalty Stroke Trap"
TRAP_BALL_RESET = "Ball Reset Trap"
TRAP_BUTTERFINGERS = "Butterfingers Trap"
TRAP_MINE_FIELD = "Mine Field Trap"
TRAP_HIGH_WIND = "High Wind Trap"
TRAP_FLASHBANG = "Flashbang Trap"
TRAP_WALKING_ONLY = "Walking Only Trap"
TRAP_PICKPOCKET = "Pickpocket Trap"
TRAP_ANGLE_LOCK = "Angle Lock Trap"

# The first traps, whose item IDs come before the hole items.
_ORIGINAL_TRAP_WEIGHT_OPTIONS: dict[str, str] = {
    TRAP_ICE: "ice_trap_weight",
    TRAP_PENALTY_STROKE: "penalty_stroke_trap_weight",
    TRAP_BALL_RESET: "ball_reset_trap_weight",
    TRAP_BUTTERFINGERS: "butterfingers_trap_weight",
    TRAP_MINE_FIELD: "mine_field_trap_weight",
    TRAP_HIGH_WIND: "high_wind_trap_weight",
    TRAP_FLASHBANG: "flashbang_trap_weight",
}
# Traps added later; their IDs come after everything else so earlier IDs never change.
_LATER_TRAP_WEIGHT_OPTIONS: dict[str, str] = {
    TRAP_WALKING_ONLY: "walking_only_trap_weight",
    TRAP_PICKPOCKET: "pickpocket_trap_weight",
    TRAP_ANGLE_LOCK: "angle_lock_trap_weight",
}

TRAP_INVERSE_CONTROLS = "Inverse Controls Trap"
TRAP_INVERTED_MOUSE = "Inverted Mouse Trap"
TRAP_FLIPPED_METER = "Flipped Meter Trap"
_NEWEST_TRAP_WEIGHT_OPTIONS: dict[str, str] = {
    TRAP_INVERSE_CONTROLS: "inverse_controls_trap_weight",
    TRAP_INVERTED_MOUSE: "inverted_mouse_trap_weight",
    TRAP_FLIPPED_METER: "flipped_meter_trap_weight",
}

# Trap name -> the options attribute holding its weight.
TRAP_WEIGHT_OPTIONS: dict[str, str] = {
    **_ORIGINAL_TRAP_WEIGHT_OPTIONS,
    **_LATER_TRAP_WEIGHT_OPTIONS,
    **_NEWEST_TRAP_WEIGHT_OPTIONS,
}

BUFF_MULLIGAN = "Mulligan"
BUFF_SPEED_BOOST = "Speed Boost"
BUFF_MAGNET_SHIELD = "Magnet Shield"
BUFF_POWER_SURGE = "Power Surge"
BUFF_GIANT_BURGER = "Giant Burger"
# Helpful one-off effects, handed out in place of some filler. Buff name -> the options attribute holding its weight.
BUFF_WEIGHT_OPTIONS: dict[str, str] = {
    BUFF_MULLIGAN: "mulligan_weight",
    BUFF_SPEED_BOOST: "speed_boost_weight",
    BUFF_MAGNET_SHIELD: "magnet_shield_weight",
    BUFF_POWER_SURGE: "power_surge_weight",
    BUFF_GIANT_BURGER: "giant_burger_weight",
}


def angle_item_name(angle: int) -> str:
    """Name of the item that unlocks the given aim angle."""
    return f"{ANGLE_ITEM_PREFIX}{angle}"


def course_item_name(course: str) -> str:
    """Name of the item that unlocks a course."""
    return f"{course}{COURSE_ITEM_SUFFIX}"


def box_item_name(item_type: str) -> str:
    """Name of the item that adds an item type to the item box pool."""
    return f"{BOX_ITEM_PREFIX}{item_type}"


def consumable_item_name(item_type: str) -> str:
    """Name of the filler item that gives one of an item box type straight away."""
    return f"{CONSUMABLE_ITEM_PREFIX}{item_type}"


def box_lock_hole_item_name(hole: HoleInfo) -> str:
    """Name of the item that lets the player pick up item boxes on one hole (box_lock_mode per_hole)."""
    return f"{BOX_LOCK_ITEM_PREFIX}{hole.course} {hole.course_hole_number} - {hole.name}"


def box_lock_course_item_name(course: str) -> str:
    """Name of the item that lets the player pick up item boxes on every hole of a course (box_lock_mode per_course)."""
    return f"{BOX_LOCK_ITEM_PREFIX}{course}"


def hole_item_name(hole: HoleInfo) -> str:
    """Name of the item that unlocks one hole (used when unlock_mode is individual_holes)."""
    return f"{HOLE_ITEM_PREFIX}{hole.course} {hole.course_hole_number} - {hole.name}"


UNLOCKABLE_ANGLES: tuple[int, ...] = tuple(range(MIN_UNLOCKABLE_ANGLE, MAX_ANGLE + 1, ANGLE_STEP))

# Game 1.5.0 added Lava and three item box types. They are kept out of the ordered list, which would otherwise shift the IDs
# of every later item.
_ADDED_BOX_TYPES = ("Fireball", "Switcheroo", "Wall")
_ORDERED_BOX_TYPES = tuple(item_type for item_type in ITEM_BOX_TYPES if item_type not in _ADDED_BOX_TYPES)
_ADDED_COURSE = "Lava"
_ORDERED_COURSES = tuple(course for course in COURSE_NAMES if course != _ADDED_COURSE)
_ORDERED_HOLES = tuple(hole for hole in HOLES if hole.course != _ADDED_COURSE)
_ADDED_HOLES = tuple(hole for hole in HOLES if hole.course == _ADDED_COURSE)

_ORDERED_ITEM_NAMES: tuple[str, ...] = (
    *(angle_item_name(angle) for angle in UNLOCKABLE_ANGLES),
    FREE_AIM_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    *(course_item_name(course) for course in _ORDERED_COURSES),
    *(box_item_name(item_type) for item_type in _ORDERED_BOX_TYPES),
    OVERCHARGE_ITEM_NAME,
    *_ORIGINAL_TRAP_WEIGHT_OPTIONS,
    # Appended after everything else so the IDs of earlier items never change.
    *(hole_item_name(hole) for hole in _ORDERED_HOLES),
    DIVE_ITEM_NAME,
    *_LATER_TRAP_WEIGHT_OPTIONS,
    JUMP_ITEM_NAME,
    *_NEWEST_TRAP_WEIGHT_OPTIONS,
    *BUFF_WEIGHT_OPTIONS,
    PLAYER_SPEED_ITEM_NAME,
    WIND_ITEM_NAME,
    # Appended in 0.11, so the IDs of everything before them stay put.
    *(consumable_item_name(item_type) for item_type in _ORDERED_BOX_TYPES),
    *(box_lock_hole_item_name(hole) for hole in _ORDERED_HOLES),
    *(box_lock_course_item_name(course) for course in _ORDERED_COURSES),
)

# The same IDs apworld 0.12 gives these items. The gaps belong to items this version does not have.
_ADDED_COURSE_ID = BASE_ID + 243
_ADDED_BOX_ID = BASE_ID + 244
_ADDED_CONSUMABLE_ID = BASE_ID + 265
_ADDED_HOLE_ID = BASE_ID + 247
_ADDED_BOX_LOCK_HOLE_ID = BASE_ID + 268
_ADDED_BOX_LOCK_COURSE_ID = BASE_ID + 286

# The victory event is created by the world directly and has no ID.
ITEM_NAME_TO_ID: dict[str, int] = {
    **{name: BASE_ID + index for index, name in enumerate(_ORDERED_ITEM_NAMES)},
    course_item_name(_ADDED_COURSE): _ADDED_COURSE_ID,
    **{box_item_name(item_type): _ADDED_BOX_ID + index for index, item_type in enumerate(_ADDED_BOX_TYPES)},
    **{consumable_item_name(item_type): _ADDED_CONSUMABLE_ID + index for index, item_type in enumerate(_ADDED_BOX_TYPES)},
    **{hole_item_name(hole): _ADDED_HOLE_ID + index for index, hole in enumerate(_ADDED_HOLES)},
    **{box_lock_hole_item_name(hole): _ADDED_BOX_LOCK_HOLE_ID + index for index, hole in enumerate(_ADDED_HOLES)},
    box_lock_course_item_name(_ADDED_COURSE): _ADDED_BOX_LOCK_COURSE_ID,
}

_PROGRESSION_NAMES = {
    FREE_AIM_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    *(angle_item_name(angle) for angle in UNLOCKABLE_ANGLES),
    *(course_item_name(course) for course in COURSE_NAMES),
    *(hole_item_name(hole) for hole in HOLES),
}
_USEFUL_NAMES = {box_item_name(item_type) for item_type in ITEM_BOX_TYPES} | {
    DIVE_ITEM_NAME,
    JUMP_ITEM_NAME,
    PLAYER_SPEED_ITEM_NAME,
    WIND_ITEM_NAME,
    OVERCHARGE_ITEM_NAME,
} | {box_lock_hole_item_name(hole) for hole in HOLES} | {
    box_lock_course_item_name(course) for course in COURSE_NAMES
}


def classify_item(name: str) -> ItemClassification:
    """Return how the generator should treat an item.

    Args:
        name: A name from ``ITEM_NAME_TO_ID`` or the victory event.

    Returns:
        The item's classification.
    """
    if name in _PROGRESSION_NAMES or name == VICTORY_ITEM_NAME:
        return ItemClassification.progression
    if name in _USEFUL_NAMES:
        return ItemClassification.useful
    if name in TRAP_WEIGHT_OPTIONS:
        return ItemClassification.trap
    return ItemClassification.filler

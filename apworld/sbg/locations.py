"""Hole locations, loaded from the hole list exported by the in-game mod (``apDumpHoles``)."""

import json
import pkgutil
from dataclasses import dataclass

from BaseClasses import Location

from .constants import (
    BONUS_TIER_ID_BASE,
    BONUS_TIER_ID_STEP,
    BONUS_TIER_NAMES,
    CHIP_IN_ID_BASE,
    CONDOR_MIN_PAR,
    DRIVING_RANGE_LOCATION_ID,
    DRIVING_RANGE_LOCATION_NAME,
    GAME_NAME,
    HOLE_LOCATION_ID_OFFSET,
    HOLES_FILE,
    MAX_BONUS_TIERS,
    SPEEDRUN_ID_BASE,
    TIERS_WITHOUT_CONDOR,
)


class SbgLocation(Location):
    """A location belonging to the Super Battle Golf world."""

    game = GAME_NAME


@dataclass(frozen=True)
class HoleInfo:
    """One playable hole.

    Attributes:
        global_index: The hole's index across all courses in the game; the stable hole ID.
        course: Course name, such as "Coast".
        course_hole_number: 1-based position of the hole within its course.
        name: The hole's display name.
        par: The hole's par.
    """

    global_index: int
    course: str
    course_hole_number: int
    name: str
    par: int

    @property
    def location_name(self) -> str:
        """The unique Archipelago location name for completing this hole."""
        return f"Complete {self.course} {self.course_hole_number} - {self.name}"

    @property
    def location_id(self) -> int:
        """The Archipelago location ID for completing this hole."""
        return HOLE_LOCATION_ID_OFFSET + self.global_index

    @property
    def bonus_tier_count(self) -> int:
        """How many bonus tiers this hole can have.

        Tier N means finishing N strokes under par, which needs at least one stroke to be possible: a par 3 can be
        played to par, birdie or eagle (a hole in one) and a par 4 also to albatross. A condor is a hole in one on a
        par 5, which is not a fair check, so it only exists on a par 6 or higher.
        """
        if self.par >= CONDOR_MIN_PAR:
            return MAX_BONUS_TIERS
        return min(self.par, TIERS_WITHOUT_CONDOR)

    def bonus_location_name(self, tier: int) -> str:
        """The bonus location for finishing this hole at the given tier (0 = par) or better."""
        return f"{BONUS_TIER_NAMES[tier]} or better on {self.course} {self.course_hole_number} - {self.name}"

    def bonus_location_id(self, tier: int) -> int:
        """The location ID of the bonus for the given tier."""
        return BONUS_TIER_ID_BASE + tier * BONUS_TIER_ID_STEP + self.global_index

    @property
    def speedrun_location_name(self) -> str:
        """The location for finishing this hole fast enough to earn the game's speedrun bonus."""
        return f"Speedrun {self.course} {self.course_hole_number} - {self.name}"

    @property
    def speedrun_location_id(self) -> int:
        return SPEEDRUN_ID_BASE + self.global_index

    @property
    def chip_in_location_name(self) -> str:
        """The location for holing out from far enough away to earn the game's chip-in bonus."""
        return f"Chip in on {self.course} {self.course_hole_number} - {self.name}"

    @property
    def chip_in_location_id(self) -> int:
        return CHIP_IN_ID_BASE + self.global_index


def load_json_data(relative_path: str) -> object:
    """Read a JSON file bundled inside the apworld.

    Works both from a folder and from a packed ``.apworld`` archive.

    Args:
        relative_path: Path of the file relative to this package.

    Returns:
        The parsed JSON value.

    Raises:
        FileNotFoundError: If the file is not part of the package.
    """
    raw_data = pkgutil.get_data(__package__, relative_path)
    if raw_data is None:
        raise FileNotFoundError(f"Bundled data file '{relative_path}' is missing from the Super Battle Golf apworld.")
    # utf-8-sig also accepts files saved with a byte-order mark, which Windows editors like to add.
    return json.loads(raw_data.decode("utf-8-sig"))


def _load_holes() -> tuple[HoleInfo, ...]:
    """Build the hole table from the bundled holes file, ordered by global index."""
    records = load_json_data(HOLES_FILE)
    holes = (
        HoleInfo(
            global_index=int(record["global_index"]),
            course=str(record["course"]),
            course_hole_number=int(record["course_hole_number"]),
            name=str(record["name"]),
            par=int(record["par"]),
        )
        for record in records
    )
    return tuple(sorted(holes, key=lambda hole: hole.global_index))


HOLES: tuple[HoleInfo, ...] = _load_holes()
HOLES_BY_GLOBAL_INDEX: dict[int, HoleInfo] = {hole.global_index: hole for hole in HOLES}

# Courses in the order their first hole appears in the game.
COURSE_NAMES: tuple[str, ...] = tuple(dict.fromkeys(hole.course for hole in HOLES))

LOCATION_NAME_TO_ID: dict[str, int] = {
    DRIVING_RANGE_LOCATION_NAME: DRIVING_RANGE_LOCATION_ID,
    **{hole.location_name: hole.location_id for hole in HOLES},
    **{
        hole.bonus_location_name(tier): hole.bonus_location_id(tier)
        for hole in HOLES
        for tier in range(hole.bonus_tier_count)
    },
    **{hole.speedrun_location_name: hole.speedrun_location_id for hole in HOLES},
    **{hole.chip_in_location_name: hole.chip_in_location_id for hole in HOLES},
}

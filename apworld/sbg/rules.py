"""Access rules for holes, driven by the bundled ``hole_requirements.json``."""

import logging
import math
from collections.abc import Callable
from dataclasses import dataclass

from BaseClasses import CollectionState

from .constants import FREE_AIM_ITEM_NAME, HOLE_REQUIREMENTS_FILE, POWER_CAP_ITEM_NAME
from .items import angle_item_name
from .locations import load_json_data

LOGGER = logging.getLogger(__name__)

Rule = Callable[[CollectionState], bool]


@dataclass(frozen=True)
class HoleRequirement:
    """What a hole needs beyond access to its course.

    Attributes:
        needs_angle_any_of: Any one of these aim angles (or Free Aim) is enough. Empty means no angle needed.
        min_power_cap: Lowest power cap (percent) that can finish the hole. Zero means no requirement.
    """

    needs_angle_any_of: tuple[int, ...] = ()
    min_power_cap: int = 0


def load_hole_requirements() -> dict[int, HoleRequirement]:
    """Read per-hole requirements from the bundled data file.

    Returns:
        Requirements keyed by hole global index. Holes with no entry have no requirement.
    """
    data = load_json_data(HOLE_REQUIREMENTS_FILE)
    requirements: dict[int, HoleRequirement] = {}
    for key, entry in data.get("holes", {}).items():
        requirements[int(key)] = HoleRequirement(
            needs_angle_any_of=tuple(int(angle) for angle in entry.get("needs_angle_any_of", [])),
            min_power_cap=int(entry.get("min_power_cap", 0)),
        )
    return requirements


def power_steps_required(min_power_cap: int, starting_cap: int, cap_increment: int, total_steps: int) -> int:
    """How many Progressive Power Cap items a hole needs.

    Args:
        min_power_cap: Lowest cap (percent) that can finish the hole.
        starting_cap: The cap the player starts with.
        cap_increment: Percent each Progressive Power Cap item adds.
        total_steps: How many such items exist; the answer never exceeds this.

    Returns:
        The number of items needed, zero when the starting cap is already enough.
    """
    if min_power_cap <= starting_cap:
        return 0
    return min(total_steps, math.ceil((min_power_cap - starting_cap) / cap_increment))


def usable_angles(requirement_angles: tuple[int, ...], unlockable_angles: set[int]) -> tuple[int, ...]:
    """Keep only the required angles that can actually be unlocked in this seed.

    Args:
        requirement_angles: Angles from the hole's requirement.
        unlockable_angles: Angles that exist as items or are available from the start.

    Returns:
        The requirement angles that can be satisfied.
    """
    return tuple(angle for angle in requirement_angles if angle in unlockable_angles)


def build_hole_rule(
    player: int,
    requirement: HoleRequirement,
    available_from_start: set[int],
    unlockable_angles: set[int],
    has_free_aim_item: bool,
    power_steps: int,
) -> Rule | None:
    """Create the access rule for one hole.

    Args:
        player: The player slot.
        requirement: The hole's requirement.
        available_from_start: Angles usable before receiving anything (always includes 0).
        unlockable_angles: Angles available from the start or as items.
        has_free_aim_item: Whether the Free Aim item exists in this seed.
        power_steps: Power cap items needed, already computed by ``power_steps_required``.

    Returns:
        A rule, or None when the hole needs nothing extra.
    """
    needs_power = power_steps > 0
    wanted_angles = requirement.needs_angle_any_of
    needs_angle = bool(wanted_angles) and not available_from_start.intersection(wanted_angles)

    reachable_angles = usable_angles(wanted_angles, unlockable_angles)
    if needs_angle and not reachable_angles and not has_free_aim_item:
        # An unsatisfiable requirement would make the seed unbeatable, so ignore it instead.
        LOGGER.warning("No available angle satisfies %s; ignoring the angle requirement.", wanted_angles)
        needs_angle = False

    if not needs_angle and not needs_power:
        return None

    def rule(state: CollectionState) -> bool:
        if needs_power and not state.has(POWER_CAP_ITEM_NAME, player, power_steps):
            return False
        if not needs_angle:
            return True
        if has_free_aim_item and state.has(FREE_AIM_ITEM_NAME, player):
            return True
        return any(state.has(angle_item_name(angle), player) for angle in reachable_angles)

    return rule

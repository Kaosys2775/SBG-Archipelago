"""Region and location layout: a Menu hub with one region per included course."""

from collections.abc import Callable
from typing import TYPE_CHECKING

from BaseClasses import CollectionState, Item, ItemClassification, Region

from .constants import (
    DRIVING_RANGE_LOCATION_ID,
    DRIVING_RANGE_LOCATION_NAME,
    DRIVING_RANGE_NAME,
    DEFAULT_GOAL_NAME,
    GOAL_ALL_HOLES,
    GOAL_IDS_BY_NAME,
    VICTORY_ITEM_NAME,
    VICTORY_LOCATION_NAME,
)
from .items import SbgItem, course_item_name
from .locations import SbgLocation

if TYPE_CHECKING:
    from . import SbgWorld


def create_sbg_regions(world: "SbgWorld") -> None:
    """Build every region, location and the victory event for one player.

    Fills ``world.hole_locations`` with the hole locations in global-index order.

    Args:
        world: The world being generated; ``generate_early`` must already have run.
    """
    menu = Region("Menu", world.player, world.multiworld)
    world.multiworld.regions.append(menu)

    if world.options.include_driving_range:
        range_region = Region(DRIVING_RANGE_NAME, world.player, world.multiworld)
        range_region.locations.append(
            SbgLocation(world.player, DRIVING_RANGE_LOCATION_NAME, DRIVING_RANGE_LOCATION_ID, range_region)
        )
        world.multiworld.regions.append(range_region)
        menu.connect(range_region, f"Menu to {DRIVING_RANGE_NAME}")

    for course in world.included_courses:
        _create_course_region(world, menu, course)

    _create_victory_event(world, menu)


def _create_course_region(world: "SbgWorld", menu: Region, course: str) -> None:
    """Create one course's region, its hole locations and the entrance gated by its access item."""
    region = Region(course, world.player, world.multiworld)
    for hole in world.holes_by_course[course]:
        location = SbgLocation(world.player, hole.location_name, hole.location_id, region)
        hole_rule = world.build_rule_for_hole(hole)
        if hole_rule is not None:
            location.access_rule = hole_rule
        region.locations.append(location)
        world.hole_locations.append(location)

        for bonus_name, bonus_id in world.bonus_locations_for(hole):
            bonus = SbgLocation(world.player, bonus_name, bonus_id, region)
            # Bonus checks depend on how well you play, so they must never hold anything the seed needs. Unlike an
            # excluded location this still allows "useful" items, so item box unlocks can be earned this way too.
            bonus.item_rule = _holds_nothing_required
            if hole_rule is not None:
                bonus.access_rule = hole_rule
            region.locations.append(bonus)
    world.multiworld.regions.append(region)

    # With individual hole unlocks each hole carries its own rule, so the course itself is free to enter.
    entrance_rule = None if world.unlocks_individual_holes else _has_item_rule(course_item_name(course), world.player)
    menu.connect(region, f"Menu to {course}", entrance_rule)


def _holds_nothing_required(item: Item) -> bool:
    """Item rule for bonus locations: anything except progression."""
    return not item.advancement


def _has_item_rule(item_name: str, player: int) -> Callable[[CollectionState], bool]:
    """A rule that needs one item."""

    def rule(state: CollectionState) -> bool:
        return state.has(item_name, player)

    return rule


def _create_victory_event(world: "SbgWorld", menu: Region) -> None:
    """Add the locked victory event whose rule encodes the chosen goal."""
    victory = SbgLocation(world.player, VICTORY_LOCATION_NAME, None, menu)
    victory.access_rule = _build_goal_rule(world)
    victory.place_locked_item(SbgItem(VICTORY_ITEM_NAME, ItemClassification.progression, None, world.player))
    menu.locations.append(victory)
    world.multiworld.completion_condition[world.player] = lambda state: state.has(VICTORY_ITEM_NAME, world.player)


def _build_goal_rule(world: "SbgWorld") -> Callable[[CollectionState], bool]:
    """Goal rule: reach as many hole locations as the most demanding chosen goal needs.

    Every goal is about holes: all_holes needs every hole, the others ``goal_hole_count`` of them. Because all chosen goals
    must be met, the one that needs the most holes decides. How well the holes are played is skill, not logic.
    """
    hole_locations = world.hole_locations
    chosen = set(world.options.goals.value) or {DEFAULT_GOAL_NAME}
    needs_every_hole = GOAL_ALL_HOLES in {GOAL_IDS_BY_NAME[name] for name in chosen}
    if needs_every_hole:
        required_holes = len(hole_locations)
    else:
        required_holes = min(world.options.goal_hole_count.value, len(hole_locations))

    def rule(state: CollectionState) -> bool:
        reachable = 0
        for location in hole_locations:
            if location.can_reach(state):
                reachable += 1
                if reachable >= required_holes:
                    return True
        return required_holes == 0

    return rule

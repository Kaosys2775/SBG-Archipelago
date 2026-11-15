"""Turn play-test results into ``sbg/data/hole_requirements.json``.

The in-game commands ``apTest`` and ``apTestResult`` append one JSON object per line to
``BepInEx/config/SBG-Archipelago/hole_tests.jsonl``. This script reads that file and writes what each hole needs:

    python build_hole_requirements.py <hole_tests.jsonl> [--output sbg/data/hole_requirements.json]

Rules, applied per hole to the tests that passed:
  * ``min_power_cap``: the lowest power cap that passed.
  * ``needs_angle_any_of``: empty when the hole passed with putting alone at that cap. Otherwise the angles that
    passed on their own (a pass using putting plus one extra angle), or every angle seen in a pass when none did.
A hole with no passing test gets no entry and is reported, so it is never made to look easier than it is.
"""

import argparse
import json
import sys
from collections import defaultdict
from pathlib import Path
from typing import Any

DEFAULT_OUTPUT = Path(__file__).resolve().parent / "sbg" / "data" / "hole_requirements.json"
PUTT_ANGLE = 0


def read_results(path: Path) -> list[dict[str, Any]]:
    """Read the test log, skipping blank lines.

    Args:
        path: The ``hole_tests.jsonl`` file.

    Returns:
        One dict per recorded test.
    """
    lines = path.read_text(encoding="utf-8").splitlines()
    return [json.loads(line) for line in lines if line.strip()]


def extra_angles(result: dict[str, Any]) -> set[int]:
    """The angles a test used beyond putting."""
    return {int(angle) for angle in result["angles"]} - {PUTT_ANGLE}


def requirement_for(passes: list[dict[str, Any]]) -> dict[str, Any] | None:
    """Work out one hole's requirement from its passing tests.

    Args:
        passes: The passing tests of one hole.

    Returns:
        The requirement entry, or None when the hole needs nothing beyond its course.
    """
    min_cap = min(int(result["power_cap"]) for result in passes)
    at_cap = [result for result in passes if int(result["power_cap"]) == min_cap]
    fixed_angle_passes = [result for result in at_cap if not result.get("free_aim")]

    angles: set[int] = set()
    if fixed_angle_passes and not any(not extra_angles(result) for result in fixed_angle_passes):
        singles = [extra_angles(result) for result in fixed_angle_passes if len(extra_angles(result)) == 1]
        angles = set().union(*singles) if singles else set().union(*(extra_angles(r) for r in fixed_angle_passes))

    entry: dict[str, Any] = {}
    if angles:
        entry["needs_angle_any_of"] = sorted(angles)
    if min_cap < 100 or entry:
        entry["min_power_cap"] = min_cap
    return entry or None


def build_holes(results: list[dict[str, Any]]) -> tuple[dict[str, dict[str, Any]], list[int]]:
    """Group results by hole and build every entry.

    Args:
        results: All recorded tests.

    Returns:
        The entries keyed by hole index as text, and the holes tested but never passed.
    """
    by_hole: dict[int, list[dict[str, Any]]] = defaultdict(list)
    for result in results:
        by_hole[int(result["hole"])].append(result)

    holes: dict[str, dict[str, Any]] = {}
    never_passed: list[int] = []
    for hole in sorted(by_hole):
        passes = [result for result in by_hole[hole] if result["passed"]]
        if not passes:
            never_passed.append(hole)
            continue
        entry = requirement_for(passes)
        if entry:
            holes[str(hole)] = entry
    return holes, never_passed


def main() -> int:
    parser = argparse.ArgumentParser(description="Build hole_requirements.json from play-test results.")
    parser.add_argument("results", type=Path, help="The hole_tests.jsonl written by the mod.")
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT, help="The requirements file to update.")
    arguments = parser.parse_args()

    holes, never_passed = build_holes(read_results(arguments.results))
    existing = json.loads(arguments.output.read_text(encoding="utf-8"))
    # Holes that were tested replace their old entry; holes never tested keep whatever they had.
    merged = {**existing.get("holes", {}), **holes}
    existing["holes"] = dict(sorted(merged.items(), key=lambda pair: int(pair[0])))
    arguments.output.write_text(json.dumps(existing, indent=4) + "\n", encoding="utf-8")

    print(f"Wrote {len(holes)} hole entries to {arguments.output}")
    if never_passed:
        print(f"Holes tested but never passed (no entry written): {never_passed}", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

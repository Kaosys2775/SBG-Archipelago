"""Tests for build_hole_requirements.py. Run with: python -m pytest test_build_hole_requirements.py"""

from build_hole_requirements import build_holes


def result(hole: int, angles: list[int], cap: int, passed: bool, free_aim: bool = False) -> dict:
    return {"hole": hole, "angles": angles, "free_aim": free_aim, "power_cap": cap, "passed": passed}


def test_build_holes_puttingPassesAtFullPower_writesNoEntry() -> None:
    holes, never_passed = build_holes([result(3, [0], 100, True)])

    assert holes == {}
    assert never_passed == []


def test_build_holes_lowestPassingCap_becomesMinPowerCap() -> None:
    holes, _ = build_holes([result(3, [0], 20, False), result(3, [0], 40, True), result(3, [0], 60, True)])

    assert holes == {"3": {"min_power_cap": 40}}


def test_build_holes_onlyAnExtraAngleWorks_listsThatAngle() -> None:
    holes, _ = build_holes([result(5, [0], 100, False), result(5, [0, 60], 100, True), result(5, [0, 30], 100, True)])

    assert holes == {"5": {"needs_angle_any_of": [30, 60], "min_power_cap": 100}}


def test_build_holes_puttingAlonePassesAtTheLowestCap_needsNoAngle() -> None:
    holes, _ = build_holes([result(7, [0], 30, True), result(7, [0, 60], 30, True)])

    assert holes == {"7": {"min_power_cap": 30}}


def test_build_holes_noPassingTest_isReportedAndHasNoEntry() -> None:
    holes, never_passed = build_holes([result(9, [0, 60], 100, False)])

    assert holes == {}
    assert never_passed == [9]


def test_build_holes_passNeedingTwoExtraAngles_listsBoth() -> None:
    holes, _ = build_holes([result(11, [0, 30, 60], 100, True)])

    assert holes == {"11": {"needs_angle_any_of": [30, 60], "min_power_cap": 100}}

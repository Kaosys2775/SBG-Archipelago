"""Unit tests for the pure rule helpers, using a stand-in for the collection state."""

import unittest

from ..constants import FREE_AIM_ITEM_NAME, POWER_CAP_ITEM_NAME
from ..items import angle_item_name
from ..rules import HoleRequirement, build_hole_rule, power_steps_required, usable_angles

PLAYER = 1
STARTING_ANGLES = {0, 60}
UNLOCKABLE_ANGLES = {0, 10, 20, 30, 45, 60}


class FakeState:
    """Minimal stand-in for CollectionState: a bag of item counts."""

    def __init__(self, **counts: int) -> None:
        self.counts = {name.replace("_", " "): count for name, count in counts.items()}

    def has(self, item_name: str, player: int, count: int = 1) -> bool:
        return player == PLAYER and self.counts.get(item_name, 0) >= count


def _state_with(*items: str, power_steps: int = 0) -> FakeState:
    state = FakeState()
    for item in items:
        state.counts[item] = 1
    if power_steps:
        state.counts[POWER_CAP_ITEM_NAME] = power_steps
    return state


class TestPowerStepsRequired(unittest.TestCase):
    def test_powerStepsRequired_capAlreadyEnough_returnsZero(self) -> None:
        self.assertEqual(0, power_steps_required(30, 40, 10, 6))

    def test_powerStepsRequired_exactMultiple_returnsThatManySteps(self) -> None:
        self.assertEqual(3, power_steps_required(70, 40, 10, 6))

    def test_powerStepsRequired_partialStep_roundsUp(self) -> None:
        self.assertEqual(3, power_steps_required(65, 40, 10, 6))

    def test_powerStepsRequired_aboveMaximum_clampsToTotalSteps(self) -> None:
        self.assertEqual(6, power_steps_required(120, 40, 10, 6))


class TestUsableAngles(unittest.TestCase):
    def test_usableAngles_mixedRequirement_keepsOnlyUnlockableOnes(self) -> None:
        self.assertEqual((45,), usable_angles((45, 99), UNLOCKABLE_ANGLES))


class TestBuildHoleRule(unittest.TestCase):
    def _rule(self, requirement: HoleRequirement, power_steps: int = 0, free_aim: bool = True):
        return build_hole_rule(PLAYER, requirement, STARTING_ANGLES, UNLOCKABLE_ANGLES, free_aim, power_steps)

    def test_buildHoleRule_emptyRequirement_returnsNone(self) -> None:
        self.assertIsNone(self._rule(HoleRequirement()))

    def test_buildHoleRule_angleAlreadyAtStart_returnsNone(self) -> None:
        self.assertIsNone(self._rule(HoleRequirement(needs_angle_any_of=(60, 45))))

    def test_buildHoleRule_angleNeeded_blockedUntilAngleReceived(self) -> None:
        rule = self._rule(HoleRequirement(needs_angle_any_of=(45,)))
        self.assertFalse(rule(_state_with()))
        self.assertTrue(rule(_state_with(angle_item_name(45))))

    def test_buildHoleRule_angleNeeded_freeAimSatisfiesIt(self) -> None:
        rule = self._rule(HoleRequirement(needs_angle_any_of=(45,)))
        self.assertTrue(rule(_state_with(FREE_AIM_ITEM_NAME)))

    def test_buildHoleRule_powerNeeded_requiresEnoughSteps(self) -> None:
        rule = self._rule(HoleRequirement(min_power_cap=70), power_steps=3)
        self.assertFalse(rule(_state_with(power_steps=2)))
        self.assertTrue(rule(_state_with(power_steps=3)))

    def test_buildHoleRule_angleAndPowerNeeded_requiresBoth(self) -> None:
        rule = self._rule(HoleRequirement(needs_angle_any_of=(10,), min_power_cap=70), power_steps=3)
        self.assertFalse(rule(_state_with(angle_item_name(10), power_steps=2)))
        self.assertFalse(rule(_state_with(power_steps=3)))
        self.assertTrue(rule(_state_with(angle_item_name(10), power_steps=3)))

    def test_buildHoleRule_unsatisfiableAngleAndNoFreeAim_ignoresAngleRequirement(self) -> None:
        self.assertIsNone(self._rule(HoleRequirement(needs_angle_any_of=(99,)), free_aim=False))


if __name__ == "__main__":
    unittest.main()

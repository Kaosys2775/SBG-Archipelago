"""The option layout the Options Creator and the YAML template use: every option is shown, and the presets are valid."""

import unittest
from dataclasses import fields
from typing import get_type_hints

from .. import OPTION_GROUPS, OPTION_PRESETS, SbgWorld
from ..options import SbgOptions
from .bases import SbgTestBase


class TestOptionLayout(unittest.TestCase):
    def test_optionGroups_everyGameOptionIsInAGroup(self) -> None:
        grouped = {option for group in OPTION_GROUPS for option in group.options}
        # Only the options defined by this world; Archipelago files its own (death link, accessibility...) itself.
        own_options = {option for option in get_type_hints(SbgOptions).values() if option.__module__ == SbgOptions.__module__}
        missing = [option.__name__ for option in own_options if option not in grouped]
        self.assertEqual([], missing)

    def test_optionGroups_noOptionIsListedTwice(self) -> None:
        listed = [option for group in OPTION_GROUPS for option in group.options]
        self.assertEqual(len(listed), len(set(listed)))

    def test_optionGroups_everyGroupHasAName(self) -> None:
        self.assertTrue(all(group.name for group in OPTION_GROUPS))

    def test_optionPresets_onlyNameRealOptions(self) -> None:
        names = {field.name for field in fields(SbgOptions)}
        for preset_name, preset in OPTION_PRESETS.items():
            self.assertTrue(set(preset) <= names, preset_name)


class TestChaosPreset(SbgTestBase):
    """The Chaos preset must generate a beatable seed."""

    options = OPTION_PRESETS["Chaos"]

    def test_generate_chaosPreset_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)


class TestRelaxedPreset(SbgTestBase):
    """The Relaxed preset must generate a beatable seed."""

    options = {key: (set(value) if isinstance(value, list) else value) for key, value in OPTION_PRESETS["Relaxed"].items()}

    def test_generate_relaxedPreset_isBeatableWithEveryItem(self) -> None:
        self.collect_all_but([])
        self.assertBeatable(True)

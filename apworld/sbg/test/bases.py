"""Shared test base for the Super Battle Golf world."""

from test.bases import WorldTestBase

from ..constants import GAME_NAME


class SbgTestBase(WorldTestBase):
    """Base class: sets the game so the framework builds an SBG world for each test."""

    game = GAME_NAME
    world_relevant = True

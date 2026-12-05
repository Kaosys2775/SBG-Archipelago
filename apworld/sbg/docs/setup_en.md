# Super Battle Golf Setup Guide

## What you need

- Super Battle Golf, with BepInEx 5 and the SBG-Archipelago mod installed. The easiest way is a mod manager such as
  Gale or the Thunderstore Mod Manager; the mod can also be unzipped by hand into the game's `BepInEx/plugins` folder.
- The Archipelago Launcher, and `sbg.apworld` installed into it (double-click the file, or put it in the Launcher's
  `custom_worlds` folder). Everyone who generates the multiworld needs the apworld; players who only play need the mod.
- Optional: the Super Battle Golf PopTracker pack, to see your unlocks and win conditions.

## Making your YAML

1. Open the Archipelago Launcher and click Options Creator, pick Super Battle Golf, choose your options and save the file.
   (Or click Generate Template Options and edit `Super Battle Golf.yaml` in a text editor.)
2. Set your `name` and send the file to whoever is generating the multiworld.

Starting presets (Default, Relaxed, Chaos) are available in the Options Creator.

## Generating and hosting

The host puts every player's YAML in one folder and generates with the Archipelago Launcher (the apworld must be installed
there). The result can be hosted from the host's own PC with the Archipelago server, or uploaded to the Archipelago website's
Host Game page. The website cannot generate games it does not know, so generate on a PC first.

## Connecting

1. Start Super Battle Golf and host a lobby. Open the console and run `apConnect <address:port> <slot name>` with the address
   and port the host gives you (a password goes on the end if there is one).
2. Run `apStatus` to check the connection. Your unlocks are restored from the server every time you connect.

Co-op: everyone in the lobby connects to the same slot. Versus: each lobby uses its own slot.

## Playing

Locked holes are greyed out in the match setup menu and a match cannot start with one. Aim angles, power, diving and jumping
are limited until you find them. Type `!hint power`, `!hint angle 45` or `!hint hole cove` in the game's chat to ask where an
item is (the cost in hint points is set by the host's Archipelago settings).

The tracker is in the game: open the pause menu, then Achievements, and use the Overview, Holes and Hints tabs next to it
(or press `F8`, or run `apTracker`). They show your win conditions, unlocks, open hints and every check of every hole.

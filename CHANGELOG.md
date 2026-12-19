# Changelog

## 0.11.3 (beta)

Generate a new seed with this apworld to have Fireball, Switcheroo and Wall locked. Older 0.11 seeds keep working, with
those three always allowed.

- Fireball, Switcheroo and Wall have item box unlock items and consumable filler.
- Mobility and jump boxes with none of their own items unlocked give what the ordinary boxes would, instead of an invalid item.
- The tracker pack has icons for Lava and the three new items.

## 0.11.2 (beta)

For game 1.5.0 and its December 18 update. Generate a new seed with this apworld to play Lava. Seeds from apworld 0.11.0
still work, but Lava stays locked in them.

- Added the Lava course: its holes, checks, hole access items and box lock items. The goal and starting hole counts go up to
  99, and the starting course count up to 6.
- The pause menu item odds list the jump boxes, which the game update added to it.

## 0.11.1 (beta)

For game 1.5.0. Seeds from apworld 0.11.0 keep working.

- Fixed the mod failing to load its patches on game 1.5.0, which merged the chip-in and speedrun messages into one.
- Jump locked no longer blocks jumps that an item makes you do.
- Fireball, Switcheroo and Wall (new in 1.5.0) have no unlock item yet, so item boxes may give them at any time.

## 0.11.0 (beta)

Seeds made with 0.10 or earlier do not work with this version; generate a new one. Finish a running 0.10 seed on 0.10.

- Hole numbers follow the game again: update 1.4.0 moved Frost Pin to Snow 6, so Icebreaker is Snow 9 (and the holes in between
  moved up by one).
- Score tiers never need a hole in one any more: a par 3 has par and birdie, a par 4 up to eagle, a par 5 up to albatross and a
  par 6 or higher up to condor.
- The plain "Item Box Pickup" filler is gone. Filler is now named consumables ("Consumable: Coffee", ...) that give exactly
  that item once a hole is under way (never in the lobby), plus buffs (20% by default) and optional traps.
- Item boxes can be locked per hole or per course (`box_lock_mode`, per hole by default): find the hole's "Item Boxes" item to
  use its boxes. You start with the boxes of your starting holes.
- New item Overcharge Control (`sidespin_mode`): overcharge sidespin stays on until you find it, then you can turn it off in the
  lobby.
- Solo item boxes use a custom pool of every item (`solo_item_pool: 0`, odds from `solo_item_weights`, by default the average of the
  game's pools). Mobility boxes give Spring Boots, Coffee, Golf Cart and Rocket Driver again.
- The Player Speed slider now goes up to your unlocked speed (it stopped at 200%).
- DeathLink now ends the match for everyone on the slot, as if the host cancelled it, instead of respawning one player. It
  reaches teammates in the same lobby and other lobbies on the same slot (they were ignored before), and a teammate's death
  is sent too, not only the host's.
- An empty `goals` list is now an error with an explanation, instead of quietly meaning "every hole".
- `!hint` understands `!hint boxes snow 9`, `!hint overcharge`, and says so when you already have the item.
- The in-game tracker is now three tabs next to Achievements: Overview, Holes (unfinished holes only) and Hints (no filler).

## 0.10.0 (beta)

Built for Super Battle Golf 1.4.0. Apworld 0.10 and mod 0.10 go together (seeds made with 0.9 need regenerating).

- Easier start: swing power begins at 25% and three Progressive Power Cap items add 25% each, placed in the first spheres
  (`early_power`).
- New items: Progressive Player Speed (up to 300%) and Progressive Wind (Off, then Moderate, then High, optionally Escalating).
- Every restriction has a YAML option, and nothing is restricted until the mod has connected: `restrict_angles`,
  `restrict_power`, `restrict_holes`, `wind_mode`, `player_speed_mode` and `par_time` (on, off or free), next to the existing
  `dive_unlock`, `jump_unlock` and `item_box_mode`.
- A message for every check that is sent, shown to everyone on the slot in co-op, and a message when a finished hole did not
  earn a check because of `score_needed`.
- An Archipelago tracker inside the game's Achievements menu (and on `F8` / `apTracker`): win conditions, unlocks, hints, and
  every check of every hole with its own tick.
- PopTracker: tiles for player speed and wind, and "free" for unrestricted settings.
- Fixed the game's new `CourseData` list type after the 1.4.0 update.

## 0.9.0 (beta)

First public release.

- Archipelago integration for Super Battle Golf: locked aim angles, a progressive power cap, locked holes or courses, optional
  locked Dive and Jump, and item boxes that only give unlocked items (with the real odds shown in the pause menu).
- Checks: every hole, a bonus for each score tier, and the game's speedrun and chip-in bonuses on every hole.
- Win conditions you can combine: every hole, a number of holes, strokes under par over your best holes, every check on a
  number of holes.
- Traps (ice, penalty stroke, ball reset, butterfingers, mine field, high wind, flashbang, walking only, pickpocket, angle lock,
  inverse controls, inverted mouse, flipped meter) and buffs (mulligan, speed boost, magnet shield, power surge, giant burger).
- DeathLink, a received-item feed, and hints from the game's chat (`!hint power`, `!hint angle 45`, `!hint hole cove`, …).
- Co-op: players in one lobby share one Archipelago slot. Versus: separate lobbies use separate slots.
- Par Time Per Hole on by default and locked to the seed; a better item pool when playing alone.
- Apworld with option groups and presets for the Archipelago Options Creator, YAML templates, and a PopTracker pack.

Known gaps: playing together in one lobby, and several traps and buffs, have only been tested with automated checks, not in
a real multiplayer game.

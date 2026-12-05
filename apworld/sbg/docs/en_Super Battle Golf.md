# Super Battle Golf

## What does randomization do to this game?

You start with only a couple of aim angles, a low power cap, a handful of holes and a couple of item box items. Everything
else is found as an item: more aim angles (and Free Aim), steps of power, holes (or whole courses), the abilities to dive
and jump, and the item box items. A mod for the game enforces all of it.

## What is the goal?

You choose one or several win conditions in your YAML (`goals`), and you win when you have met all of them:

- `all_holes`: finish every hole in your pool at the `goal_score` (par or better by default).
- `hole_count`: finish `goal_hole_count` holes at the `goal_score`.
- `total_under_par`: be `goal_under_par` strokes under par in total over your best `goal_hole_count` holes
  (for example -9 over 18 holes).
- `all_checks`: complete every check on `goal_hole_count` holes.

## What is a location?

- Finishing a hole (each hole, plus the driving range if it is included).
- A bonus check for each score tier you reach on a hole: par, birdie, eagle, albatross, and condor if you turn it on. A tier
  only exists on a hole where it is possible, and a condor only on par 6 and above. A hole in one counts for every tier.
- A speedrun check and a chip-in check on every hole, earned exactly when the game awards its own speedrun or chip-in bonus.

Bonus, speedrun and chip-in checks never hold anything you need to finish, only filler, traps, buffs and item box unlocks.

## What items can be found?

- Aim angles, Free Aim, and Progressive Power Cap (every shot is limited to the cap; by default it starts at 25% and
  three items raise it to 100%, placed early so the first holes are playable).
- Progressive Player Speed (raises the highest allowed player speed, 100% up to 300% by default) and Progressive Wind
  (unlocks the Off, Moderate, High and Escalating wind settings; the wind starts on Low).
- Hole Access for each hole (or a whole course, depending on `unlock_mode`).
- Dive and Jump, if you ask for them to be locked.
- Item Box items: item boxes only give the items you have unlocked, in the game's usual proportions.
- Item Boxes: <hole> items (or one per course), which let you pick up the item boxes on that hole, and Overcharge Control,
  which lets you turn overcharge sidespin off.
- Filler: Consumable: <item>, which hands you exactly that item once a hole is under way.
- Traps, if you turn them on: Ice Block, Penalty Stroke, Ball Reset, Butterfingers, Mine Field, High Wind, Flashbang,
  Walking Only, Pickpocket, Angle Lock, Inverse Controls, Inverted Mouse and Flipped Meter.
- Buffs, if you turn them on: Mulligan, Speed Boost, Magnet Shield, Power Surge and Giant Burger.

## Can I leave a setting free?

Yes. Every restriction has its own option: `restrict_angles`, `restrict_power` and `restrict_holes` can be turned off,
`wind_mode` and `player_speed_mode` can be `progressive`, `locked` or `free`, `par_time` can be `on`, `off` (no time pressure) or
`free`, and `dive_unlock`, `jump_unlock` and `item_box_mode` can leave their abilities and boxes alone. A setting left free has
no items, and the game's own lobby setting applies. Nothing is restricted until the mod has connected to the multiworld.

## Playing together

- Co-op: everyone in the same lobby has the mod and connects to the same slot. Unlocks, angles, power and items are
  shared, and any player's speedrun, chip-in or score counts for all of you.
- Versus: players in separate lobbies use separate slots and are separate players in the multiworld.

## What does another world's item look like?

When you find an item for someone else, or receive one, a small message appears on screen (green for holes, blue for other
unlocks, red for traps, purple for items you sent away). Hints appear in the game chat as well.

## Hints

Type commands starting with `!` in the game's chat (they are not sent to the lobby), for example `!hint power`,
`!hint angle 45`, `!hint free aim`, `!hint dive`, `!hint hole cove` or `!hint box airhorn`. Other Archipelago commands such as
`!missing`, `!checked` and `!status` work there too.

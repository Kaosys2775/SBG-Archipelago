# Super Battle Golf tracker for PopTracker

An automatic tracker for a Super Battle Golf Archipelago seed. It shows what you have unlocked and how far you are on
each hole. There is no map: it is a set of tiles.

## Using it

1. Put this folder (or the zip) in PopTracker's `packs` folder, then open the pack from PopTracker's pack list.
2. Choose the Archipelago connection in PopTracker, enter the server address, your slot name and the password.
3. The tiles update on their own as items arrive and checks are made. Locked things are greyed out.

## Layout

One screen, with the unlocks on the left and the courses on the right.

- **Left, top**: your win conditions, one tile each. The ones your seed chose show their progress (for example `12/81` or
  `4/9` strokes under par) and light up when met; the others say `off`. You win when every chosen one is met.
- **Left**: aim angles (and Free Aim), the current power cap, Dive and Jump, which item box items you can get, and the
  driving range.
- **Right, one section per course**: the course tile, then a tile per hole. The course tile stays grey and shows how
  many of its holes you have unlocked (`4/18`) until every hole is unlocked, then it fills in. A hole tile lights up
  when the hole is unlocked. The number under the picture of a hole is its position in the course.
- **The small text on a hole tile** is checks done out of checks available on that hole, for example `2/6`. A hole's
  checks are finishing it, one for each score tier it can reach (par, birdie, eagle, albatross and condor; a tier only
  exists where the par allows it), and, if the seed has them, a speedrun check and a chip-in check. It turns green when
  every check on the hole is done.

Tiles cannot be clicked: everything comes from Archipelago.

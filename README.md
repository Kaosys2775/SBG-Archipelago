# SBG Archipelago

This mod connects Super Battle Golf to [Archipelago](https://archipelago.gg), the multiworld randomizer. You start with a couple of aim angles, a low power cap and a handful of holes, and find the rest as items, from your own game or other people's.

This is a beta. The core has been tested against a real Archipelago server, but playing together in one lobby and several of the traps and buffs have not been tried by more than one person yet. It is built for Super Battle Golf 1.4.0 and later.

## What changes

- Aim angles are locked. You start with putts (0°) and 60°; the others, and Free Aim, are items.
- Power starts capped at 25%, and each of three Progressive Power Cap items adds 25%. They are placed early, so the first holes stay playable.
- Player speed starts at 100% and Progressive Player Speed items raise the highest allowed speed, up to 300%.
- Wind starts on Low, and Progressive Wind items unlock Off, then Moderate, then High.
- Par time can be forced on (the default), forced off so there is no time pressure, or left to the lobby.
- Holes, or whole courses, are locked. Locked holes are greyed out in the match setup menu and a match can't start with one.
- Diving and jumping can be locked until you find them.
- Item boxes only give items you have unlocked, in the game's usual proportions, and the boxes on a hole only work once you find that hole's "Item Boxes" item. The pause menu shows the real odds. Alone, boxes use a custom pool of every item (set the odds with `solo_item_weights`), and the mobility boxes give Spring Boots, Coffee, Golf Cart and Rocket Driver.
- Overcharge sidespin stays on until you find the Overcharge Control item, then you can turn it off.
- Checks are finishing each hole, a bonus for each score tier (par up to one under par, so never a hole in one), and the game's own speedrun and chip-in bonuses, on every hole.
- Win conditions are your choice and can be combined: every hole, a number of holes, strokes under par over your best holes, or every check on a number of holes.
- Traps and buffs are optional. Traps: ice, penalty strokes, ball reset, butterfingers, mines, high wind, flashbang, walking only, pickpocket, angle lock, inverse controls, inverted mouse and a flipped power meter. Buffs: mulligan, speed boost, magnet shield, power surge and giant burger.
- DeathLink is optional. When one player dies (falls in the water, goes out of bounds, is hit by an item), everyone on the slot
  is sent back to the driving range as if the host had cancelled the match, and the hole in progress is not scored. That
  includes the other players in the same lobby and other lobbies using the same slot. Running out of time does not count.
- Hints work from the game's chat: `!hint power`, `!hint angle 45`, `!hint free aim`, `!hint dive`, `!hint hole cove`, `!hint box airhorn`. Messages starting with `!` go to Archipelago instead of the lobby, so `!missing`, `!checked` and `!status` work too.

Every one of these restrictions can be turned off or left to the lobby in your YAML (`restrict_angles`, `restrict_power`, `restrict_holes`, `wind_mode`, `player_speed_mode`, `par_time`, `dive_unlock`, `jump_unlock`, `item_box_mode`), and nothing is restricted until the mod has connected to the multiworld.

## Installing

You need BepInEx 5 for Super Battle Golf. Then install the mod either way:

- With a mod manager: install SBG_Archipelago from Thunderstore with Gale or the Thunderstore Mod Manager.
- By hand: download `SBG-Archipelago-mod-<version>-manual.zip` from the [GitHub releases](https://github.com/Kaosys2775/SBG-Archipelago/releases) and unzip it into the game folder, so that `SBG-Archipelago.dll` and `Archipelago.MultiClient.Net.dll` end up in `BepInEx/plugins/SBG-Archipelago/`.

Whoever generates the multiworld also needs the game's world file, `sbg.apworld`, from the same releases page. Double-click it in the Archipelago Launcher, or drop it into the Launcher's `custom_worlds` folder.

## Making your YAML

In the Archipelago Launcher, open Options Creator, choose Super Battle Golf, pick your options (there are presets) and save. Or use Generate Template Options and edit the file. You can also start from the files in [`templates/`](https://github.com/Kaosys2775/SBG-Archipelago/tree/main/templates): the full template with every option explained, or a short quick-start file. Then send your YAML to whoever is generating the multiworld.

## Generating and hosting

The host collects everyone's YAML, installs `sbg.apworld`, and generates with the Archipelago Launcher. The result can be hosted from a PC with the Archipelago server, or uploaded to the Archipelago website's Host Game page. The website can't generate games it doesn't know, so generate on a PC first. Hints cost points set by the host's Archipelago settings.

## Connecting

Start Super Battle Golf, host a lobby, open the console and run:

```
apConnect <address:port> <slot name> [password]
```

Use the address and port your host gives you. `apStatus` shows the connection. Your unlocks are restored from the server each time you connect, and the mod remembers your progress between sessions. You can also set the server, slot and password in `BepInEx/config/com.sbg.archipelago.cfg`.

## Playing together

In co-op, everyone in the same lobby has this mod and connects to the same slot. Unlocks, angles, power and items are shared, and any player's speedrun, chip-in or score counts for everyone. Traps and buffs affect everyone. In versus, players in separate lobbies use separate slots, which makes them separate players in the multiworld.

Everyone in a lobby needs the mod. The host's mod enforces some things for the whole lobby, even for a player without it: the power cap, wind, par time, item box odds, which holes can be played, scoring and checks. Other things need the mod on each player's own game: aim angle limits, diving and jumping, the control traps and buffs, DeathLink and the on-screen messages.

## Commands

In the game console: `apConnect`, `apDisconnect`, `apStatus`, `apTracker` (opens the in-game tracker), `apHint <item>`, `apEnforce on|off` (turns the restrictions off for this session), `apEffect <name>` (tries a trap or buff on yourself) and `apPower` (shows the power cap and the game's overcharge settings). In the game's chat: `!hint …` and the other `!` commands above.

## The in-game tracker

Open the pause menu (or the main menu) and choose Achievements, press `F8`, or run `apTracker`. Change the key with `TrackerHotkey` in `BepInEx/config/com.sbg.archipelago.cfg`. Next to the Achievements tab are three more. Overview shows your win conditions, what you have unlocked and a line per course. Holes lists the holes you can still finish with every check: complete, each score tier, speedrun and chip-in. Hints shows your open hints, without filler.

## PopTracker

A PopTracker pack is on the releases page. It shows your win conditions at the top, your unlocks (angles, power, Dive, Jump, item box items) and every hole with its checks, and fills in as you play. Put it in PopTracker's `packs` folder and connect with the same address and slot.

## Reporting a problem

Open an [issue on GitHub](https://github.com/Kaosys2775/SBG-Archipelago/issues) or message Kaosys on Discord, with your `BepInEx/LogOutput.log` (lines tagged `[SBG-AP]`; copy it before relaunching the game). The log can also contain player names and Steam IDs from the game itself.

## Building from source

The mod (`dotnet build -c Release`, with `SUPER_BATTLE_GOLF_PATH` pointing at the game folder), the world (`apworld/`) and the tracker pack (`poptracker-pack/`) are all in this repository. `scripts/Build-Release.ps1` builds and packages a release. It runs the unit tests when you have them locally and needs `-SkipTests` when you don't, because the tests are not part of the repository. The `_dev/` folder holds a local test server and a client harness for contributors; players never need it.

## Credits and licences

- Licensed under the [MIT licence](https://github.com/Kaosys2775/SBG-Archipelago/blob/main/LICENSE).
- Uses [Archipelago.MultiClient.Net](https://github.com/ArchipelagoMW/Archipelago.MultiClient.Net) (MIT), shipped alongside the mod; see `THIRD-PARTY-NOTICES.md`.
- The icon is the Archipelago logo. Super Battle Golf and its art belong to its developers, who allowed the game's icons to be used in the PopTracker pack.
- Thanks to the Archipelago community and its documentation.

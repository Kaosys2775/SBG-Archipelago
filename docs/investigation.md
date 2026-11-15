# SBG Archipelago: feasibility, architecture, milestones

Companion to [hook-map.md](hook-map.md). Based on the brief `Mods/SBG-AP-design-prompt.md` plus these decisions:
solo self-hosted lobbies, angles start at {0, 60} (configurable) with 10/20/30/45 as unlocks and a final "Free Aim",
progressive power cap with overcharge past the cap. Nothing here is tested in game yet.

## 1. Feasibility verdicts

| # | Feature | Verdict | Reason |
|---|---|---|---|
| 1 | Hole-complete location (82 incl. driving range) | **easy** | One server-side hook, `CourseManager.InformPlayerScored`, fires once per player per hole, in the driving range too |
| 2 | `score_needed` any / par / birdie / eagle | **easy** | `CourseManager.GetStrokesUnderParType` already classifies the result. Eagle on par 3 is a hole-in-one only, so cap the requirement per par (see 2.1) |
| 3 | Penalty / timeout rules | **easy** | Penalties add to `matchStrokes` (counted). Timeout, water and out of bounds are `Eliminated`, which is **not** a completion |
| 4 | Angle unlock set (snap to nearest unlocked) | **easy** | Prefix on private `PlayerGolfer.SetPitchInternal`, same method PuttOnly already patches. Aim is continuous, so a snap rule is required |
| 5 | "Free Aim" item (full continuous range) | **easy** | Simply stops snapping |
| 6 | Hide / grey locked presets in the hotkey UI | **needs work** | Needs a `Hotkeys` / `PlayerInput` UI patch. Functional enforcement works without it |
| 7 | Progressive power cap | **needs work** | Postfix on `UpdateSwingNormalizedPower` clamps charge. The power bar needs a cap marker. Special swing types (RocketDriver, JumboBurger) need a decision |
| 8 | Overcharge past cap (+15%, side spin) | **needs work** | Vanilla side spin keys off `charge > 1` and the lobby rule `OverchargeSidespin`. A cap-relative overcharge needs a small patch in `SwingRoutine`, which is a coroutine (patch the helper that computes `isOvercharged`/`sideSpin` or use a transpiler) |
| 9 | Item box unlocks (`item_box_mode`) | **easy** | Postfix `ItemSpawnerSettings.GetRandomItemFor` and re-roll until the item is unlocked. Roll happens at pickup, server-side |
| 10 | Empty unlocked pool | **easy** | Recommendation: always start with at least one harmless item unlocked (Coffee), so the pool is never empty. If it somehow is, leave the box in place and show a message |
| 11 | Filler "Item Box Pickup" | **easy** | `PlayerInventory.ServerTryAddItem` with a random unlocked item. If the inventory is full, queue it |
| 12 | Ice Block trap | **needs work** | `HitWithItem(ItemType.FreezeBomb, ..., itemUser: null, canHitWithNoUser: true)` on the local player looks right but is unverified. Vanilla duration only in v1 |
| 13 | `ice_trap_duration` option | **risky** | Duration is a global `ItemSettings.FreezeBombFreezeDuration` read inside a local async function. Changing it also changes real ice-gun use. Defer |
| 14 | Course / hole gating | **needs work** | Cleanest: build a custom hole set from unlocked holes (`CustomCourseData`, `GlobalIndex`). Alternative that avoids lobby work: all holes playable, only unlocked ones send checks. Pick in open question Q4 |
| 15 | Goal: `hole_count`, `all_holes` | **easy** | Count received-check totals client-side and send the AP goal status |
| 16 | Goal: `final_hole` with token percentage | **easy** | Tokens are plain AP items. Gate the goal hole location in logic |
| 17 | 1st-place bonus check | **not in v1** | Meaningless solo. Drop unless shared lobbies come back |
| 18 | DeathLink | **not in v1** | Solo play has no death. The nearest analogue is "eliminated on a hole". Defer |
| 19 | Wind variants | **needs work** | Mod forces `Rule.Wind` off so logic stays a no-wind model. Wind-on logic would need per-hole headwind margins |
| 20 | Mod runs solo | **easy** | A lobby of one is a normal host. `BNetworkManager.IsOffline` only means Steam is not logged in |
| 21 | Version check from `slot_data` | **easy** | Pure client logic |
| 22 | Idempotent items, offline queue | **easy** | JSON file per seed + slot |
| 23 | AP client library in Mono | **needs work** | `Archipelago.MultiClient.Net` should load, but bundle and verify its Newtonsoft / WebSocket dependencies against the game's `Newtonsoft.Json.dll`. Prove it with milestone M1 before anything else |

### 1.1 Notes on the verdicts

- **Hole-in-one**: `GetStrokesUnderParType` returns `HoleInOne` for `matchStrokes <= 1` before it looks at par. For `score_needed`, treat HoleInOne as satisfying every tier. For `eagle` on a par 3 (only a hole-in-one can reach it) cap the tier at birdie, or exclude those holes from the tier.
- **Strokes counted for non-hole-outs** do not matter: only `Scored` sends a check.
- **Angle 0 alone**: the physics reference gives putt power as `sqrt(8d) / 50`, which reaches roughly 300 m on flat ground at full power. So a putt-only player can finish many flat holes, and gaps, water and elevation are the real blockers. That is why {0, 60} is a sensible default: 60 covers carries, 0 covers distance and rolling. Confirm against the course map before relying on this (open question Q6).

## 2. Logic model

- **Item model**: `Angle 10/20/30/45` (each a separate item), `Free Aim`, `Power Cap +1 ... +N` (progressive), item box item unlocks, `Ice Trap`, `Item Box Pickup`, hole tokens.
- **Data file**: `apworld/sbg/data/hole_requirements.json`, one entry per hole:
  `{ "global_index": 0, "course": "Coast", "name": "...", "par": 3, "needs_angle_any_of": [60, 45], "min_power_cap": 3, "notes": "" }`
  Absent fields mean "no requirement". The apworld never hard-codes hole rules.
- **How to fill it**: a mod debug console command (`apTestHole <angles> <powerCap>`) that sets the allowed angles and cap, plus play-testing each hole (about 81 short sessions, with `skipHole` helping). Physics tables are used to sanity-check, not to derive. The mod also dumps hole names, `GlobalIndex` and par into `holes.json` on first run (runtime export, see hook-map section 1).
- **Beatability guarantee**: the starting set must complete at least one hole alone and every hole must be reachable from sphere 0 plus progression items. The apworld unit test enforces it. Fallback if too many holes need an angle the player lacks: `starting_angles` has a minimum of two angles, and one sphere-1 hole is guaranteed to need nothing.
- **Wind**: forced off. Rules are valid for no wind only.

## 3. Architecture

### 3.1 Apworld (`apworld/sbg/`)

```
sbg/
  __init__.py        # World class, slot_data, generate_early
  options.py         # YAML options (section 3.3)
  items.py           # name -> id tables, item classification
  locations.py       # hole locations, driving range
  regions.py         # Menu -> course regions
  rules.py           # reads hole_requirements.json
  data/hole_requirements.json
  docs/en_Super Battle Golf.md
  docs/setup_en.md
  archipelago.json   # {"game": "Super Battle Golf", "world_version": "0.1.0"}
  test/              # WorldTestBase: beatable across option combos, no unreachable locations
```

- Base IDs: item `0x5B6000`, location `0x5B6000` (separate namespaces, pick once and never change). Names stable: `Complete <Course> <HoleNumber> - <Name>`.
- `slot_data`: `world_version`, `score_needed`, `goal`, `goal_hole_count`, `starting_angles`, `angle_pool`, `starting_power_cap`, `power_cap_steps`, `item_box_mode`, `unlocked_courses`, `trap_percentage`, hole table version.
- Tests (`unittest` with AP `WorldTestBase`): default options, each `goal`, `starting_angles` minimum, `include_courses` / `exclude_courses`, `score_needed` all values.

### 3.2 Mod (`SBG-Archipelago/`, copied from PuttOnly's csproj)

```
SBG-Archipelago/
  Plugin.cs                      # BepInPlugin, config (server, slot, password)
  Archipelago/ApClient.cs        # MultiClient.Net wrapper: connect, reconnect, packets
  Archipelago/ApState.cs         # received-item index, location queue, JSON persistence
  Archipelago/SlotData.cs        # parse + version check
  Rules/UnlockState.cs           # unlocked angles, power cap, boxes, courses (pure logic, unit tested)
  Patches/PatchHoleScored.cs     # InformPlayerScored postfix -> location check
  Patches/PatchSwingPitch.cs     # SetPitchInternal prefix -> snap
  Patches/PatchSwingPower.cs     # UpdateSwingNormalizedPower postfix -> clamp
  Patches/PatchItemRoll.cs       # GetRandomItemFor postfix
  Traps/IceTrap.cs               # Hittable.HitWithItem(FreezeBomb)
  Ui/ApOverlay.cs                # on-screen log + status
  Commands/ApCommands.cs         # apConnect, apStatus, apTestHole, apDumpHoles
  Thunderstore/                  # manifest, README, icon
SBG-Archipelago.Tests/           # xUnit: UnlockState, snapping, persistence, version check
```

- **Idempotent items**: persist `lastReceivedIndex` per `seed_name + slot`. On connect, apply only `index > lastReceivedIndex`, then replay the unlock **state** from the full list (state is derived, so replays are safe) but fire traps / fillers only for new indices.
- **Offline checks**: append to `pendingLocations`, flush after connect, never delete before the server acks.
- **Version check**: `slot_data.world_version` vs the mod's supported range, mismatch shown in the overlay and the console, connection refused.
- **Threading**: AP packets arrive on a worker thread. Queue to the Unity main thread before touching game objects.
- **Connection UI v1**: BepInEx config + `apConnect` console command. Overlay shows state.

### 3.3 YAML options

`starting_angles` (default `[0, 60]`, min 2), `angle_pool` (default `[10, 20, 30, 45]`, extras 5/15/25 allowed), `randomize_starting_angle`, `free_aim_item` (bool), `starting_power_cap`, `power_cap_steps`, `overcharge_margin` (default 15), `score_needed`, `goal`, `goal_hole_count`, `goal_token_percentage`, `include_driving_range`, `include_courses` / `exclude_courses`, `starting_course_count`, `item_box_mode` (`vanilla`, `unlocked_only`), `trap_percentage`. `ice_trap_duration` and `death_link` are deferred (verdicts 13, 18).

### 3.4 Host and player documentation

- Host: install the apworld into `Archipelago/custom_worlds`, collect YAMLs (template generated from the options), generate locally, host with `ArchipelagoServer`, share address and port.
- Player: install the Thunderstore package (mod + MultiClient.Net), fill the config, host a solo InviteOnly lobby, run `apConnect`.

## 4. Milestones and tests

| M | Goal | Test you can run |
|---|---|---|
| M0 | Re-dump the DLL, confirm every hook-map symbol, export `holes.json` | `apDumpHoles` writes 81 holes + driving range with `GlobalIndex` and par |
| M1 | MultiClient.Net loads in the game and connects to a local server | Start a local `ArchipelagoServer`, run `apConnect`, see "Connected" in `LogOutput.log` |
| M2 | Apworld skeleton: items, locations, options, empty rules | `python Generate.py` produces a seed with a spoiler log, unit tests pass |
| M3 | Hole check sends | Finish a hole, location shows as checked in the server console |
| M4 | Receive items idempotently | Send an item from the console, restart the game, confirm no double grant |
| M5 | Angle unlocks | Start `[0, 60]`, aim keys snap, receive 45 and it becomes selectable |
| M6 | Power cap + overcharge | Charge past the cap, observe clamp and side spin |
| M7 | Item box unlocks, filler | Open boxes with a restricted set, only unlocked items appear |
| M8 | Ice trap | Send the trap from the server console, player freezes for the vanilla duration |
| M9 | Hole logic data | `hole_requirements.json` filled, apworld tests prove beatability for all option combos |
| M10 | Goal + `score_needed` | Reach goal with `score_needed=par`, server shows goal complete |
| M11 | Docs, YAML template, package | Friend generates and hosts using only the docs |
| M12 | Real multiworld run | Friend hosts, you play a full session |

Stages in the brief map as: Python only = M2, M9. Stub client = M1, M3, M4. In-game vs local server = M5-M10. Real run = M12.

## 5. Open questions

1. **Solo lobby**: is a one-player InviteOnly lobby acceptable, or do you want the mod to work in a populated lobby (only your slot's progress counts)? Everything above assumes the first. 
Invite Only is perfect. For testing I may have my friend who hosts running the mod in one lobby, and me running it in another since we cannot play different holes in the same lobby. 
2. **Power cap UX**: when the cap is hit, should the bar visibly stop at the cap with the overcharge zone beyond it, or should it just clamp silently?
Visibly stop if possible but a silent clamp is acceptable. The overcharge zone is a nice visual cue, but not essential.
3. **Special swings**: should the cap apply to RocketDriver and JumboBurger swings, or only regular swings?
Apply to all swings. The cap is a progression item, so it should affect all swings true percentage cap. 
4. **Course gating**: prefer (a) a custom hole set of only unlocked holes, or (b) all holes playable, only unlocked ones send checks?
A. Only allow Players to select and start a match with unlocked holes. If a player tries to start a match with a locked hole, show a message and prevent the match from starting or simply grey out the hole and prevent them from making it an active course at all.
5. **Driving range**: keep it as a location (82 total) as in the brief?
If doable, yes. Every Player spawns in the driving range before they pick other holes anyway.
6. **Putt reach**: can I treat "0° reaches about 300 m on flat ground" as correct? It comes from your physics reference, but I have not checked it against real holes. It decides how many holes are sphere 1 with the {0, 60} start.
Yes and no. The phyicis reference is correct, but that's not an actual 300m in game. Wind drag heavily affects how far an actual put can go when hit at 100% on flat ground. Every hole is completable in PuttOnly mode, though it can be difficult to do so. The 60 degrees is mostly to allow players to easily skip heavy altitude changes without needing to spend 5 minutes putting up a hill sort of deal since some holes have a very drastic start in front of a mountain. 
7. **Ice trap**: is vanilla duration fine for v1?
Yes.
8. **Messages**: OK with a custom on-screen overlay for received items, since the game has no free-text feed?
Yes, that is fine. The overlay should be small and not intrusive, but it is a good way to show received items and other important messages. Other games use poptracker `E:\Downloads\poptracker_0-36-0_win64\poptracker` such as Minecraft which can be used to track what a player has received in a multiworld. The overlay should be similar to that or use that directly. If possible maybe even edit the match settings menu to grey out any items a player has not received when looking at the odds for different items in the item box.
9. **Hole labelling**: are you willing to play-test the holes with a debug command to fill `hole_requirements.json`, or should I try to derive a first pass from the physics tables and have you correct it?
Yes, I am willing to play-test the holes with a debug command to fill `hole_requirements.json`. I can provide feedback and corrections based on my testing.
10. **Naming**: do you want a unique mod name and GUID (e.g. `com.sbg.archipelago`)?
Yes, a unique mod name and GUID would be good to avoid conflicts with other mods. Something like `com.sbg.archipelago` would work well.

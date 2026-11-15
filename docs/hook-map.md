# SBG Archipelago: hook map

Source: fresh `ilspycmd` dump of the **installed** `GameAssembly.dll` / `SharedAssembly.dll`
(game files dated 2026-10-24), not the older `SBGL-BirdieMod/SBG Game Assembly Reference` dump.
Line numbers refer to that fresh dump; regenerate it with
`ilspycmd "<game>/Super Battle Golf_Data/Managed/GameAssembly.dll" -p -o <dir>` and re-grep after a game update.
Nothing here has been tested in game. "Patch" means a Harmony patch, as in `Mods/PuttOnly`.

## 0. Runtime facts

| Item | Finding |
|---|---|
| Runtime | Mono (managed `GameAssembly.dll` in `Managed/`), BepInEx 5 + Harmony, netstandard2.1 plugins |
| Networking | Mirror. Host is authoritative; clients send `[Command]`s |
| Libraries shipped by the game | `Newtonsoft.Json.dll`, `netstandard.dll`, `System.Net.Http.dll`, `Mirror.*` |
| Build template | `Mods/PuttOnly/PuttOnly.csproj` (publicized `GameAssembly`/`SharedAssembly`, copy to game + Thunderstore profile). `SBGL-TemplateMod` is broken, do not use |
| AP client library | `Archipelago.MultiClient.Net` (netstandard2.0 build) should load. Its Newtonsoft dependency is already in the game, so check the version it expects against the shipped one, and ship the library DLL beside the plugin |
| Game-folder extras | `MLLoader/` and `Mods/` exist beside `BepInEx/` (MelonLoader remnants?). Not investigated |

## 1. Hole start / end, score, par, penalties

| Need | Symbol | Notes |
|---|---|---|
| Hole completed (holed out) | `CourseManager.InformPlayerScored(PlayerGolfer, GolfHole)` -> `InformPlayerScoredInternal` (`CourseManager.cs:1668`, `:2548`) | Server only. Fires once per player per hole (guards against double scoring). **Best check trigger.** Patch as a postfix on the host |
| Strokes this hole | `PlayerState.matchStrokes` (via `CourseManager.TryGetPlayerState(PlayerInfo, out PlayerState)`) | Includes penalty strokes. `playerState.matchStrokes <= 1` is treated as a hole-in-one |
| Par | `CourseManager.GetCurrentHolePar()` (`:1794`) / `HoleData.Par` | |
| Score label | `CourseManager.GetStrokesUnderParType(int)` (`:4676`) -> `StrokesUnderParType` {None, Par, Birdie, Eagle, Albatross, Condor, HoleInOne} | `strokesUnderPar = par - matchStrokes`. Reuse this for `score_needed`. Note `HoleInOne` is checked first, so a hole-in-one on a par 3 reports HoleInOne, not Eagle |
| Penalty strokes | `CourseManager.AddPenaltyStroke(PlayerGolfer, bool suppressPopup)` (`:1728`, `:3167`) | Adds 1 to `courseStrokes` and `matchStrokes` |
| Player outcome per hole | `PlayerMatchResolution` {None, Scored, Eliminated, Spectator...} via `CourseManager.SetPlayerMatchResolution` (`:1736`) | `Scored` = completed. `Eliminated` covers out of bounds, water and timeout |
| Elimination reasons | `EliminationReason` incl. `OutOfBounds`, `FellIntoWater`, `TimedOut` | A timeout is an elimination, **not** a completion |
| Match state | `CourseManager.MatchState` enum {Initializing, HoleOverview, TeeOff, Ongoing, CountingDownToEnd, Overtime, Ended}; `OnMatchStateChanged` (`:4264`) | Use `Ongoing`/`Ended` as hole start/end signals |
| Hole identity | `HoleData.GlobalIndex`, `ParentCourseIndex`, `ParentCourse`, `Scene` (`SceneReference`), `LocalizedName`; `CourseManager.CurrentHoleGlobalIndex` / `CurrentHoleCourseIndex` + change events (`:1262`) | **`GlobalIndex` is the stable hole ID** for AP location names |
| Hole-skip dev command | `[CCommand("skipHole")]` `CourseManager.SkipHole` (`:1284`) | Server only. Useful for test flow |
| Driving range | `DrivingRangeManager.HasInstance`; `InformPlayerScoredInternal` has a driving-range branch (no placement, `wins++` always) | Scoring works the same way, so it can be a location |
| Hole-in-one / chip-in etc. | `isChipIn`, `isSpeedrun` flags in `InformPlayerScoredInternal` | Not needed for v1 |

Hole counts (from `sbg_speedrun_data.md`, 1.3): Coast 18, Desert 18, Forest 18, Snow 18, City 9 = **81**.
The hole list itself (`CourseData.Holes`, `HoleData` assets) is Unity asset data, **not in the DLLs**. Names and
`GlobalIndex` values must be read at runtime (`GameManager.AllCourses.Courses[*].Holes`) and exported once into a data file.

## 2. Launch angle (pitch)

| Need | Symbol | Notes |
|---|---|---|
| Set angle | `PlayerGolfer.SetPitchInternal(float pitch, bool suppressHotkeySelection)` (`PlayerGolfer.cs:1967`) | Private. Clamps to `[0, GolfSettings.MaxSwingPitch]`. Every path funnels here: `SetPitch`, `ApplySwingPitchPreset`, `CycleSwingPitchPreset`, mouse/stick adjust. **Prefix and snap `pitch` to the nearest unlocked angle** (`PuttOnly` patches the same method) |
| Presets | `GolfSettings.HotkeySwingPresets` (`float[]`), `PlayerGolfer.GetSwingPreset/ApplySwingPitchPreset/CycleSwingPitchPreset` (`:1280-1300`), `GetPitchPresetIndex` (`:1987`) | Presets are only hotkeys. Aim is **continuous**, so the "four angles" idea needs a snap rule |
| Max / initial | `GolfSettings.MaxSwingPitch`, `InitialSwingPitch` | Values live in the Unity asset, read at runtime |
| Host validation | `Hittable.CmdHitWithGolfSwing(...)` -> `UserCode_CmdHitWithGolfSwing__...` (`Hittable.cs:808`, `:2725`) | The command sends `worldDirection` and `isPutt`, **not** the pitch. The host never validates pitch. Reuse `PuttOnly/Patches/PatchHostSwingCommand.cs` (runtime name-prefix lookup) if host-side enforcement is wanted |
| Swing direction | `PlayerGolfer.GetSwingDirection(pitch)` (`:2336`) | `AngleAxis(-pitch, right) * forward` |
| Hotkey UI | `Hotkeys.SetPitchInternal` (`Hotkeys.cs:364`), `Hotkeys.Select`, `PlayerInput.cs:456` preset loop | Locked presets should be hidden or greyed here. UI patch not yet scoped |

Because `SetPitchInternal` is private and local, enforcement on the self-hosted player's own machine is enough in solo play.

## 3. Power / charge

| Need | Symbol | Notes |
|---|---|---|
| Charge value | `PlayerGolfer.SwingNormalizedCharge` (0 .. `1 + GolfSettings.MaxSwingOvercharge`), `SwingNormalizedPower` | Charge > 1 = overcharge. `isPerfectShot = charge in (0.99, 1]` |
| Charge update | `PlayerGolfer.UpdateSwingNormalizedPower(bool forSwingRelease, bool isForcedFumble)` (`:2269`) | Computes charge from hold time, then maps to power (`SwingType` Regular, RocketDriver, JumboBurgerGiant). **Patch a postfix: clamp `SwingNormalizedCharge` / `SwingNormalizedPower` to `cap` (+ allowed overcharge)** |
| Overcharge side spin | `PlayerGolfer.SwingRoutine` (`:1379`): `sideSpin = Random(-1,1) * MaxSwingFumbleSideSpin` when `isOvercharged` **and** `MatchSetupRules.Rule.OverchargeSidespin` is on | The vanilla "overcharge" penalty is already side spin. Your idea of "cap + 15% with sidespin" maps onto this: charge above the cap is overcharge. Needs a cap-relative `isOvercharged` instead of the `> 1` test, or a separate patch |
| Lobby rule | `MatchSetupRules.Rule.SwingPower` (percent), applied in `Hittable.cs:853` (`GetSwingHitSpeed(...) * GetValue(Rule.SwingPower)`) and read at `PlayerGolfer.cs:747/838` | Scales **hit speed on the host** and also rescales the power bar. A global lobby setting, not a per-player cap, so only usable as a blunt alternative |
| Power bar UI | `SwingPowerBarUi.SetNormalizedPower(charge, power)`, `ReleaseSwingCharge`, `CancelSwingCharge` | Show the cap marker here |
| Power selector 1-5 | **Not found** | No discrete power levels. Physics ref says ~28 distinct charge levels |

## 4. Item boxes and inventory

| Need | Symbol | Notes |
|---|---|---|
| Box pickup / grant | `ItemSpawner.TryGiveItemToPlayer` (local function in `OnBUpdate`, `ItemSpawner.cs:266-288`): `settings.GetRandomItemFor(player)` then `PlayerInventory.ServerTryAddItem(item, itemData.MaxUses)` | Server only. Item is rolled **at pickup**, not at spawn |
| Roll | `ItemSpawnerSettings.GetRandomItemFor(PlayerInfo)` (`ItemSpawnerSettings.cs:134`) -> `GetItemPoolFor` (distance-behind-leader pools, ahead-of-ball pool, driving range uses pool 0) -> `ItemPool.GetWeightedRandomItem()` (`ItemPool.cs:73`) | **Best hook**: postfix `GetRandomItemFor` (or prefix `GetWeightedRandomItem`) and re-roll or replace with an unlocked item |
| Pool data | `ItemPool.SpawnChances` (`ItemSpawnChance{item, spawnChanceWeight}`), runtime copies in `ItemSpawnerSettings.runtimeItemPools` | Weights can be edited at runtime on the **runtime** instances. `MatchSetupRules` also builds a per-pool item list for the lobby UI (`MatchSetupRules.cs:544-597`) |
| Item types | `ItemType`: Coffee, DuelingPistol, ElephantGun, Airhorn, SpringBoots, GolfCart, RocketLauncher, Landmine, Electromagnet, OrbitalLaser, RocketDriver, FreezeBomb, SmokeBomb, FlashCamera, Thunderstorm, Railgun, JumboBurger (17) | |
| Direct grant (filler) | `PlayerInventory.ServerTryAddItem(ItemType, int uses)`; `HasSpaceForItem(out slot)` | Host only. Use `GameManager.AllItems.TryGetItemData(type, out ItemData)` for `MaxUses` |
| Lobby item rules | `MatchSetupRules` item-pool dropdown (`currentItemPoolIndex`, `UpdateCurrentItemPool`) | The player already sets the item preset in the lobby. AP only narrows it further |

## 5. Freeze trap

| Need | Symbol | Notes |
|---|---|---|
| Freeze state | `Hittable.frozenState` SyncVar (`FrozenState` {None, Chilled, Frozen}), `NetworkfrozenState`, `FrozenStateChanged` (`Hittable.cs:47`, `:180`) | `FrozenPlayerState` (OnGround/InAir) is only the movement sub-state |
| Freeze logic | `Hittable.HitWithItemInternal` (`:1313`): `if (isServer && itemType == FreezeBomb && settings.Item.IsAffectedByFreezeBomb) ServerFreeze();` | `ServerFreeze` is a **local function** (async): sets `NetworkfrozenState = Frozen`, waits `ItemSettings.FreezeBombFreezeDuration`, then thaws. Also calls `Movement.ServerInformKnockedOut` for the knockout |
| Cleanest trigger | `Hittable.HitWithItem(ItemType.FreezeBomb, ItemUseId.Invalid, ..., itemUser: null, isReflected: false, isInSpecialState: false, canHitWithNoUser: true, ...)` (`:1257`) on the **local player's** `PlayerInfo.AsHittable` | `canHitWithNoUser: true` lets it run with no shooter. `PlayerMovement.CanBeFrozenBy(null, ...)` (`PlayerMovement.cs:1677`) must pass. **Not yet verified that a null `itemUser` is accepted end to end** |
| Duration | `GameManager.ItemSettings.FreezeBombFreezeDuration` (`ItemSettings.cs:535`) | Global. A configurable trap duration means writing this field around the call (it is a private-set property, publicized assembly can set it) or patching the wait loop. Risky, so v1 should use the vanilla duration |
| Immunity gates | `CanBeAffectedByFreeze` (Jumbo Burger form -> only Chilled), `MatchSetupRules.Rule.FreezingTeammateProtection` | |

## 6. Courses, scenes, wind

| Need | Symbol | Notes |
|---|---|---|
| Course list | `GameManager.AllCourses.Courses` (`CourseData[]`); `CourseData.Holes` (`HoleData[]`), `LocalizedName`, `includeAllHoles`, `difficultyCourse` | |
| Custom hole set | `MatchSetupMenu.CustomCourseData`, `RandomCourseData`; `SetNonStandardCourseMessage{globalHoleIndices[], isRandom}` (`CourseManager.cs:3387`) | The lobby can already host an arbitrary list of holes by `GlobalIndex`. The mod can build the playable set from unlocked holes with no lobby UI patch |
| Server set course | `CourseManager.ServerSetCourse(CourseData)` (`:1786`) | |
| Wind | `MatchSetupRules.Rule.Wind` (int/`WindType`; `0` = off, `4` = driving-range random), read in `WindManager.cs:308-338` | Set the rule to 0 for AP so the no-wind logic holds. Lobby-setting only, no per-hole override seen |
| Solo / private | `BNetworkManager.IsOffline`, `LobbyMode {Public, Friends, InviteOnly}` (`BNetworkManager.cs:83`) | A lobby of one is a normal host. Offline = Steam not logged in. A solo InviteOnly lobby works as "single player" |

## 7. UI, messages, console, persistence

| Need | Finding |
|---|---|
| Console | `[CCommand("name", "help", false, false, serverOnly = ...)]` static methods, scanned from all assemblies (`DevConsole` in SharedAssembly). Pattern: `Mods/PuttOnly/PuttOnlyCommand.cs`. Names must be unique across all mods or the console breaks |
| Received-item / trap message | **No generic toast found.** `InfoFeed` (`InfoFeed.cs`) only has typed per-event messages (`ShowStrokesMessage`, `ShowItemHitMessage`...), none take free text. `TextChatManager` / `TextChatUi` exist but are a networked player chat. Recommendation: own small `OnGUI`/uGUI overlay in the mod, plus `Debug.Log` to the console. Chat injection not investigated |
| Connection UI | Simplest: BepInEx config entries (server, slot, password) + console commands `apConnect`, `apStatus`. An in-game screen is optional later |
| Save / progress | **No game save system relevant to a run found** (`GameSettings.TutorialProgress` is tutorial only). Persist the received-item index and offline check queue as a JSON file under `BepInEx/config/SBG-Archipelago/<seed>_<slot>.json` |

## 8. Not found or not investigated

- The 1-5 power selector from the brief (does not exist).
- Pitch validation on the server (does not exist; commands carry direction only).
- A free-text toast / feed API.
- Actual hole names, scene names and `GlobalIndex` values (asset data; export at runtime).
- Whether a null `itemUser` freeze completes cleanly; whether timing out or going out of bounds still counts any strokes.
- `RocketDriver` / `JumboBurger` special swing types and how a power cap interacts with them.
- `MLLoader/` and `Mods/` folders next to `BepInEx/` in the game directory.

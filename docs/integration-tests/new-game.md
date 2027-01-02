# Integration tests: New Game world, headquarters and intel visibility

Feature spec: [`docs/features/new-game.md`](../features/new-game.md). Requirements: REQ-020, REQ-021, REQ-022. All numbers are MOCK; interpretations are chosen, owner may change.

**How to run** (from the repo root, after `dotnet build game` and `godot --headless --path game --import`):

```bash
godot --headless --path game --script "$PWD/tests/integration/new_game.gd"   # exit 0 = pass
```

Not part of CI. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Not executed: anything on a device.

`new_game.gd` runs on the legacy start (a main scene entered without New Game: fixed MOCK world seed 1, `MockData.WorldSeed`); the real New Game flow is covered by `new_game_ui.gd` below. With seed 1: the player starts in the Slums, Crimson Hand in the Smithy Close, Silver Serpents in Warehouse Row, Iron Syndicate in Bathhouse Row.

| ID | Check | Result (implementer, 2026-12-29) |
|---|---|---|
| NG-01 | The map data has the 35 Tor-Caelis districts, no "Thieves' Warren" and no "The Warrens" (removed 2026-12-29 with the 28-district mock), and Slums has type Slums | Pass (rewritten 2026-12-29, run on the new map) |
| NG-02 | The player's own starting district shows "Control 60  (territory)" with intel 0 | Pass |
| NG-03 | A rival's start, other rivals' starts, a neutral district and a further district show "Unknown: need intel" and no rival note | Pass |
| NG-04 | Every district lists Gather Intel, open | Pass |
| NG-05 | Holdings shows one holding, "Headquarters", in Slums | Pass |
| NG-06 | No label on the Holdings screen contains "Thieves" | Pass |
| NG-07 | `game/data/maps/` holds the map files (`tor_caelis.json` named "Tor-Caelis"); each has a name, at least 20 districts and unique district ids; the old `mock_city_districts.json` is gone (added by the configurable generator card, 2026-12-29) | Pass |

Not covered through the UI: a successful Gather Intel raising intel (no MOCK roster character has Gather Information, so the mission cannot be started from the dialog); it is covered by the Core unit tests `GatherIntelWiringTests`. Changed cases in other scripts: `map_select.gd` MAP-06..MAP-08 (Market Square is now unknown with no intel; the rival note needs intel; the list is derived: 14 rows in a Market district), MAP-09 and MAP-11 (the headquarters is the Slums), `mission_play.gd` MP-09 (start control 60), `mission_dialog.gd` MD-10 (Bribe Guards is locked in the market, opened through `OpenMissionDialog`), `lists_screens.gd` LS-05..LS-06 and `guild_roster_flow.gd` GR-10 (Holdings shows only the Headquarters; LS-07 removed with the inventory drill-down).

All 18 integration scripts were re-run after the configurable generator card (maps moved to `game/data/maps/`, two more MOCK rival guilds, `MapCatalogue`); all exit 0. The New Game settings screen does not exist yet, so the settings (enemy count, recruits, gold, seed text) are covered only by the Core unit tests (`NewGameSettingsTests`, `WorldTests`, `MapCatalogueTests`, `LowerIntelTests`); the title's New Game starts with the default settings (covered by NGU-01..NGU-06 below).

## New Game in the UI (2026-12-29, New Game UI card)

Script: `tests/integration/new_game_ui.gd` (run like `new_game.gd`; exit 0 = pass). It uses the real flow: the title scene and its New Game button (a fresh clock seed), and for fixed seeds the DEBUG panel's new-game call (`MapScreen.DebugNewGame`, debug builds only). Seed 1 starts the player in the Slums; seed 4 in Customs Quay and gives one starting character Gather Information (found by probing seeds 1..30). Rival ownership is checked in the render model (`MapView.DisplayOwnerOf`, what the renderer draws from): a district not drawn as `Rival` has no rival colour. Headless uses the dummy renderer, so no pixels are inspected.

| ID | Check | Result (implementer, 2026-12-29) |
|---|---|---|
| NGU-01 | New Game twice from the title draws two different clock seeds, and the DEBUG label shows the seed | Pass |
| NGU-02 | Seed 1 starts in the Slums, seed 4 in Customs Quay (different starting districts); the map is at zoom 1 with the starting district in view | Pass |
| NGU-03 | Guild screen: two characters (the default since 2027-01-01), each "Level 1" with exactly one skill chip; status bar `GOLD 160` | Pass |
| NGU-04 | Hires screen: three candidates (three Hire buttons) | Pass |
| NGU-05 | One district drawn as yours, with the star; one star in all; Holdings has one row, "Headquarters", in Customs Quay | Pass |
| NGU-06 | No intel: 27 districts Unknown, none Rival, none Neutral, no last-known date | Pass |
| NGU-07 | An unknown district's pane: the note "Unknown: you need intel here to see who controls it", control line "Unknown: need intel", control bar hidden, no rival note, six intel pips, Gather Intel open | Pass |
| NGU-08 | The own district's pane shows "★ Headquarters" and "Control 60  (territory)" | Pass |
| NGU-09 | DEBUG intel 1 reveals a district (Neutral); with intel 1 everywhere the map shows 1 You, 3 Rival, 24 Neutral, 0 Unknown | Pass |
| NGU-10 | A real Gather Intel mission (dialog, character with Gather Information, three game days) succeeds with the MOCK mission seed; intel pips 1; the district is no longer Unknown | Pass |
| NGU-11 | About 1,200 label and button texts over the Map, Guild, Hires and Holdings screens and the headquarters pane: none contains "Thieves", "Headquarters" is present | Pass |
| NGU-12 | The DEBUG panel exists with the seed, the typed-seed field and button, the fixed-seed button and the intel button | Pass |

Not covered: the "hatched when older than today" case (a known snapshot is always fresh in this version: intel never decays and the snapshot is refreshed every day; the renderer path is unchanged otherwise); a typed seed in the text field (the same call as NGU-02); any look on a device. Changed in `lose_condition.gd` LC-01, LC-11, LC-14: a New Game now has 4 characters (was 6) and LC-11 three candidates (was 4).

## New Game settings screen (2026-12-29, settings screen card)

Feature spec: [`docs/features/new-game.md`](../features/new-game.md) "Settings screen". Requirement: REQ-023. Script `tests/integration/new_game_settings.gd`:

```bash
godot --headless --path game --script "$PWD/tests/integration/new_game_settings.gd"   # exit 0 = pass
```

Real flow: title scene, New Game button, the settings screen (the screen's own methods stand in for typing: the same code the text boxes call), Start, the main scene. Not part of CI; nothing run on a device (the on-screen keyboard behaviour is not tested).

| ID | Check | Result (implementer, 2026-12-29) |
|---|---|---|
| NGS-01 | New Game opens the settings screen, not the map | Pass |
| NGS-02 | Defaults 3 enemies, "Tor-Caelis" selected (the only map), gold 160, recruits 2 (defaults changed 2027-01-01), a seed shown and the box empty; exactly the five owner-listed panels; no reset button | Pass |
| NGS-03 | Back returns to the title | Pass |
| NGS-04 | The same typed seed (77) and settings twice give the same headquarters district and the same five characters; seed 78 gives other characters | Pass |
| NGS-05 | Enemy guilds 5 / 1 / default give 5 / 1 / 3 rival districts (intel raised everywhere through DEBUG) | Pass |
| NGS-06 | Starting recruits 2 / 8 give 2 / 8 characters on the Guild screen (every guild's count is unit tested in Core) | Pass |
| NGS-07 | Starting gold 5000 and 0 show "GOLD 5,000" and "GOLD 0" in the status bar; the default shows "GOLD 160" | Pass |
| NGS-08 | Seed text "alpha" gives the same number on two screens, trimmed gives the same, "Alpha" differs, "12345" is 12345, typing updates the line at once, blank returns to the random seed | Pass |
| NGS-09 | Reroll changes the seed each time and clears typed text; Start uses the seed shown (DEBUG panel on the map shows it); the settings seed line is not on the map | Pass |
| NGS-10 | Out of range clamps with a message: gold 99999, -50, "abc"; enemies 9 and 0; recruits 0 and 20; plus at the limit; an in-range value clears the message | Pass |
| NGS-11 | Steppers move by one | Pass |
| NGS-12 | 5 enemies with 8 recruits (51 portraits of 54) starts with 8 characters | Pass |
| NGS-13 | At 360 and 390 px wide: no button or field under 44 px, Start and Back inside the viewport and under the scroll area, content taller than the scroll area with no sideways overflow, the seed field scrolls into the visible area with Start still visible | Pass |
| NGS-14 | Continue Game stays a no-op | Pass |

Not executed: on-screen keyboard on a phone (blocked by environment), touch, rendering, iOS.

## Custom city files: import and export (2026-12-29, city file card, run by the implementer)

Script: `tests/integration/custom_maps.gd` (CF-01..CF-10). Run: `godot --headless --path game --script "$PWD/tests/integration/custom_maps.gd"` (exit 0 = pass). It points the game at a temporary custom maps folder (`user://cf_test_maps`, through the `AG_USER_MAPS` variable) and deletes it again at the end. Real flow: title New Game, the settings screen (reads the folder when it opens), Start, the main scene.

| Case | Checks | Result |
|---|---|---|
| CF-01 | A valid custom file shows in the Map list as "Grid City (Custom)", enabled; the built-in "Tor-Caelis" is first and not labelled | PASS |
| CF-02 | Four bad files (unknown type plus a long shortName, not JSON, empty, an id already used by the built-in map) are listed greyed (disabled) with file name and first problem; a `_` file and a `.txt` are not listed | PASS |
| CF-03 | A bad file cannot be selected; the good one can | PASS |
| CF-04 | New Game on the custom city with 7 seeds (1, 2, 3, 7, 42, 99, 4242), 4 enemies: the map shown is the custom one, the headquarters is one of its districts, exactly one district is the player's, a tap hits the right custom district | PASS (7 of 7) |
| CF-05 | Mission availability follows the type: the Noble district lists Burglary, the Park district does not and lists Gather Intel | PASS |
| CF-06 | The folder is read again when the screen opens: an added file appears, a removed one disappears | PASS |
| CF-07 | Export maps writes `<folder>/exports/tor_caelis.json`, the message holds the full path, the file has `formatVersion` 1, id `tor_caelis`, the same 35 district ids and polygons as the built-in file | PASS |
| CF-08 | The exported file, copied up one folder under another id, loads as a custom map; the exports folder itself is not read as maps | PASS |
| CF-09 | New Game on that re-imported 35 district copy starts | PASS |
| CF-10 | With no custom folder the list is just "Tor-Caelis" and nothing crashes | PASS |

Other scripts re-run after this change: all 22 scripts in `tests/integration` pass (`new_game.gd` NG-07 now skips files whose name starts with `_`, because the city template `_template.json` is in the maps folder and is not a map; the check itself is unchanged). `lists_screens.gd` needs `godot --headless --path game --import` first in a fresh worktree (portraits not imported yet); after the import it passes. Unit tests: 473 pass (`CityFileTests`, `CustomMapTests`).

Not executed (blocked by environment): Android file access (where `user://maps/` really is on a device, `adb push`, reading and writing there), the look of the greyed entries and the path hint on a phone, and anything iOS.

## Infamy 0 and a Gather Information start (2026-12-30, infamy / starting skill / mission lists card, run by implementer)

Owner statements: "Infamy starts at 0 for a new game." and "At least one of the initial characters you start with should have Gather Information." (verbatim in [new-game.md](../features/new-game.md)). Branch `agfxgame` on `hermes` 4cea3a6.

| ID | Check | Result |
|---|---|---|
| NG-08 | A New Game starts with `GuildState.Infamy` 0 (40 seeds) | Pass (xUnit `InfamyTests`) |
| NG-09 | The player's guild always starts with a character holding Gather Information 1, for 1 to 8 recruits and 150 seeds each (1,200 worlds) | Pass (xUnit `StartingGatherInformationTests`) |
| NG-10 | Every guild (5 enemies) starts the same way; every holder has Cha 10 or more; every character is level 1 with all counts 0 and one skill that the stat rule allows | Pass (xUnit) |
| NG-11 | Stats that cannot reach Cha 10 are re-rolled from the seeded stream, deterministically (same settings, same characters); a stat range that cannot reach 10 leaves the random skills alone | Pass (xUnit) |
| NG-12 | The status bar shows 10 pips with 0 lit at a New Game (`main_ui_layout.gd` MUI-16) | Pass (headless) |

Not executed: the Guild screen on a device; iOS.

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
| NG-01 | The district data has "The Warrens" (type Slums) and no "Thieves' Warren" | Pass |
| NG-02 | The player's own starting district shows "Control 60  (territory)" with intel 0 | Pass |
| NG-03 | A rival's start, other rivals' starts, a neutral district and The Warrens show "Unknown: need intel" and no rival note | Pass |
| NG-04 | Every district lists Gather Intel, open | Pass |
| NG-05 | Holdings shows one holding, "Headquarters", in Slums | Pass |
| NG-06 | No label on the Holdings screen contains "Thieves" | Pass |
| NG-07 | `game/data/maps/` holds the map files (`old_city.json` named "Old City"); each has a name, at least 20 districts and unique district ids; the old `mock_city_districts.json` is gone (added by the configurable generator card, 2026-12-29) | Pass |

Not covered through the UI: a successful Gather Intel raising intel (no MOCK roster character has Gather Information, so the mission cannot be started from the dialog); it is covered by the Core unit tests `GatherIntelWiringTests`. Changed cases in other scripts: `map_select.gd` MAP-06..MAP-08 (Market Square is now unknown with no intel; the rival note needs intel; the list is derived: 14 rows in a Market district), MAP-09 and MAP-11 (the headquarters is the Slums), `mission_play.gd` MP-09 (start control 60), `mission_dialog.gd` MD-10 (Bribe Guards is locked in the market, opened through `OpenMissionDialog`), `lists_screens.gd` LS-05..LS-06 and `guild_roster_flow.gd` GR-10 (Holdings shows only the Headquarters; LS-07 removed with the inventory drill-down).

All 18 integration scripts were re-run after the configurable generator card (maps moved to `game/data/maps/`, two more MOCK rival guilds, `MapCatalogue`); all exit 0. The New Game settings screen does not exist yet, so the settings (enemy count, recruits, gold, seed text) are covered only by the Core unit tests (`NewGameSettingsTests`, `WorldTests`, `MapCatalogueTests`, `LowerIntelTests`); the title's New Game starts with the default settings (covered by NGU-01..NGU-06 below).

## New Game in the UI (2026-12-29, New Game UI card)

Script: `tests/integration/new_game_ui.gd` (run like `new_game.gd`; exit 0 = pass). It uses the real flow: the title scene and its New Game button (a fresh clock seed), and for fixed seeds the DEBUG panel's new-game call (`MapScreen.DebugNewGame`, debug builds only). Seed 1 starts the player in the Slums; seed 4 in Customs Quay and gives one starting character Gather Information (found by probing seeds 1..30). Rival ownership is checked in the render model (`MapView.DisplayOwnerOf`, what the renderer draws from): a district not drawn as `Rival` has no rival colour. Headless uses the dummy renderer, so no pixels are inspected.

| ID | Check | Result (implementer, 2026-12-29) |
|---|---|---|
| NGU-01 | New Game twice from the title draws two different clock seeds, and the DEBUG label shows the seed | Pass |
| NGU-02 | Seed 1 starts in the Slums, seed 4 in Customs Quay (different starting districts); the map is at zoom 1 with the starting district in view | Pass |
| NGU-03 | Guild screen: four characters, each "Level 1" with exactly one skill chip; status bar `GOLD 1,240` | Pass |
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

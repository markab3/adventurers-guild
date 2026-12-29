# Integration tests: New Game world, headquarters and intel visibility

Feature spec: [`docs/features/new-game.md`](../features/new-game.md). Requirements: REQ-020, REQ-021, REQ-022. All numbers are MOCK; interpretations are chosen, owner may change.

**How to run** (from the repo root, after `dotnet build game` and `godot --headless --path game --import`):

```bash
godot --headless --path game --script "$PWD/tests/integration/new_game.gd"   # exit 0 = pass
```

Not part of CI. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Not executed: anything on a device.

The running game uses the fixed MOCK world seed 1 (`MockData.WorldSeed`) until the wiring card: the player starts in the Slums, Crimson Hand in the Smithy Close, Silver Serpents in Warehouse Row, Iron Syndicate in Bathhouse Row.

| ID | Check | Result (implementer, 2026-12-29) |
|---|---|---|
| NG-01 | The district data has "The Warrens" (type Slums) and no "Thieves' Warren" | Pass |
| NG-02 | The player's own starting district shows "Control 60  (territory)" with intel 0 | Pass |
| NG-03 | A rival's start, other rivals' starts, a neutral district and The Warrens show "Unknown: need intel" and no rival note | Pass |
| NG-04 | Every district lists Gather Intel, open | Pass |
| NG-05 | Holdings shows one holding, "Headquarters", in Slums | Pass |
| NG-06 | No label on the Holdings screen contains "Thieves" | Pass |

Not covered through the UI: a successful Gather Intel raising intel (no MOCK roster character has Gather Information, so the mission cannot be started from the dialog); it is covered by the Core unit tests `GatherIntelWiringTests`. Changed cases in other scripts: `map_select.gd` MAP-06..MAP-08 (Market Square is now unknown with no intel; the rival note needs intel; the list is derived: 14 rows in a Market district), MAP-09 and MAP-11 (the headquarters is the Slums), `mission_play.gd` MP-09 (start control 60), `mission_dialog.gd` MD-10 (Bribe Guards is locked in the market, opened through `OpenMissionDialog`), `lists_screens.gd` LS-05..LS-06 and `guild_roster_flow.gd` GR-10 (Holdings shows only the Headquarters; LS-07 removed with the inventory drill-down).

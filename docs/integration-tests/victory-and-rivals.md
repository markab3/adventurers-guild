# Integration tests: Victory and Rivals (lose condition: no characters)

Feature spec: [`victory-and-rivals.md`](../features/victory-and-rivals.md) (section "No characters: BUILT"), with [`main-ui.md`](../features/main-ui.md) (game-over popover) and REQ-019. The owner statement of 2026-12-29 is recorded verbatim in the first two files. The Core rules are covered by xUnit (`DissolveTests.cs`: dissolved after the last drop, not dissolved with one left, wounded and imprisoned count, empty-at-start is not a loss, event fires once, hiring refused after dissolution, no month end afterwards, running missions discarded, locked time state); this pass checks the UI flow end to end.

**Spec basis (owner):** when you run out of characters a popover says "You no longer have any more characters and your guild is dissolved." with an OK button, and OK goes back to the main menu (the title screen). **Chosen, owner may change:** the popover waits for the month-end card, the clock is paused and locked, Android back does nothing, popover look and size, a roster that starts empty is not a loss. The no-holdings half is not built and has no cases.

**Tested:** branch `aglose` on `hermes` at `186742a` plus this card, 2026-12-29, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Run by the implementer.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/lose_condition.gd"   # LC-01..LC-15
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

The script uses the real scene flow (`change_scene_to_file` to the title, New Game, OK back to the title, New Game again), the DEBUG set-gold control and the DEBUG roster buttons on the Hires screen (debug builds only, marked for removal). The headless root window delivers no pushed input, so real taps (LC-15) are pushed into a SubViewport.

## Cases

| ID | Purpose | Steps | Expected | Status |
|---|---|---|---|---|
| LC-01 | A normal game has no popover | Title, New Game | Main scene, no popover, `1 January 1312`, 4 characters (generated start), `GOLD 1,240` | Passed |
| LC-02 | One character left is not a loss | DEBUG `Keep one`, set Play | 1 character, no popover, game not over, speed still Play | Passed |
| LC-03 | Last character dropped at month end: month-end card first | DEBUG gold 0, run 31 days | `1 February 1312`, game over, gold 0; no mission card; one month-end card saying `The guild has no characters left.`; popover not shown yet | Passed |
| LC-04 | Clock paused, time buttons inert | Press Play and 2x, `SetSpeed(2)`, advance the clock | Speed 0, date unchanged, Pause shown selected | Passed |
| LC-05 | Popover after the card is dismissed | Dismiss the month-end card | Popover shows; text exactly `You no longer have any more characters and your guild is dissolved.`; one button `OK`, at least 44 px | Passed |
| LC-06 | Modal | Inspect the popover | Last child of Main (over everything), covers the scene, popover and scrim both stop the mouse | Passed |
| LC-07 | No further result cards | Look at cards | No queued or showing result card | Passed |
| LC-08 | Android back does nothing | Read `SceneTree.quit_on_go_back` | False while the popover shows (this checks the setting, not a device back press) | Passed |
| LC-09 | OK returns to the title | Press OK | Current scene is the title: `Underhanded Empire`, New Game, Continue Game; back-button setting restored | Passed |
| LC-10 | Continue Game stays a no-op | Press Continue Game | Still on the title | Passed |
| LC-11 | New Game is fresh | Press New Game | No popover; gold 1,240; 4 characters; `1 January 1312`; 3 candidates; clock paused with no cards; Play works again | Passed |
| LC-12 | DEBUG `Empty roster`: popover at once | Hires, `Empty roster` | Popover with the exact text immediately (no month-end card), speed 0 | Passed |
| LC-13 | No hiring after dissolution | Force-press a Hire button | Roster stays 0, gold unchanged | Passed |
| LC-14 | OK again, third game fresh | OK, New Game | Title, then 4 characters, 1,240 gold, 1 January 1312 | Passed |
| LC-15 | Real touches under the scrim (SubViewport 390 x 844) | Tap Play before and after game over; tap 2x and the Guild tab under the popover | Play works normally (control); under the popover speed stays 0 and the tab does not change; OK button 250 x 76; popover covers 390 x 844 | Passed |
| LC-16 | Look and fit on a phone (360 and 390 px), real Android back button, a real month end on a device | Phone or emulator | Readable, nothing clipped, back does nothing | Not executed: no device, emulator or renderer on this host. iOS impossible here |

## Findings

- **Fixed in this card:** a second New Game showed the previous game's gold in the status bar (`Main` called `ShowGold` before `MissionPlay.Begin` created the new guild). LC-11 caught it.
- **Fixed in this card:** the popover was created with anchors only and had size 0 in the headless root window; it now uses `SetAnchorsAndOffsetsPreset` (LC-06).
- **Expected behaviour change:** `game_clock.gd` GC-13 runs 360 game days; with the MOCK economy (no income) the guild would be dissolved and the clock locked before that. The case now sets gold to 1,000,000 through the DEBUG control first. No assertion was loosened.
- Observation (not a defect): with no income, the MOCK purse covers only a few month ends, so a long game now ends with this popover.

## Not executed

- The Android back button, popover look on a phone, a release export (no DEBUG buttons): no device or emulator. iOS: impossible on this host.
- The month-end card that dropped the last character while a mission result card is also showing (the popover must wait for both): covered by the logic (`ResultToasts.IsClear`), not by a dedicated script case.

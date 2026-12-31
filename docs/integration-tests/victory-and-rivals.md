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

## Card 2 of 4: elimination, Root Out Enemy Holding, Call in Hit, win and no-holdings loss (2026-12-30, run by the implementer)

Spec: [victory-and-rivals.md](../features/victory-and-rivals.md) "Built: standing, elimination and the end of the game", [mission-resolution.md](../features/mission-resolution.md) "Targets and elimination effects". Owner statements of 2026-12-30 are verbatim in those files and in [rival-ai.md](../features/rival-ai.md); the interpretations (standing, tie rule, victory and no-holdings texts, targets, intel gate) are labelled chosen, owner may change. **Tested:** branch `agdm2core` on `hermes` at `1f3b7ec` plus this card, Linux Mint, Godot 4.3 mono, .NET SDK 8.

- **Core logic is covered by xUnit** (`EliminationTests.cs`, 43 new tests, 869 in total pass, among them 4 end-to-end tests on generated worlds): target lists (Root Out holdings, Call in Hit presence by holding or control), the intel gate per guild (a rival needs its own intel), own holdings and characters never targeted, eliminated guilds never targeted, Start refusals (no intel, no target, invalid target, a target for a mission that takes none), the offers locked "Need intel here", Gather Intel raising a rival's own intel, Root Out success, failure and target already gone, a destroyed Headquarters eliminating a one-holding guild (characters disbanded, control zeroed, districts neutral), Call in Hit killing a random character, a killed character leaving the mission it was on, a killed last character eliminating (its running mission dropped), a rival eliminating the player (no holdings and no characters, the `Dissolved` event, `Lost`), idempotence, no negative control, the player's no-characters path through the same elimination, the month-end drop of the last character, every ordering of the end of the game (rival out, last rival out so the player wins, player out first, last two out together with the player among them is a loss, player standing while all others fall at once is a win, one `Ended` event), nothing processed after the end (runner, month end, planner), the planner never starting the two missions and never being refused, a conquering player on generated worlds with 1, 3 and 5 rivals, and a year of play on generated worlds.
- **Headless Godot scripts re-run**: all scripts in `tests/integration/` pass with the same counts as before (checked: `lose_condition.gd` 30, `mission_rules_ui.gd` 86, `mission_play.gd` 28, `rivals_flow.gd` 23, `missions_reqs.gd` 14, `mission_dialog.gd` 41, `new_game.gd` 18, `game_clock.gd` 16 checks, 0 FAIL); the dissolved popover and its owner text are unchanged.
- **Existing tests changed (the spec changed, not a loosened assertion):** `tests/integration/map_select.gd` MAP-06 now expects 6 locked rows (Root Out Enemy Holding and Call in Hit join, both with the reason "Need intel here"; Root Out was locked "Needs Intel 3+" before); `AnEliminatedRival_StartsNothing_AndItsControlStaysAsItWas` is now `..._AndItsControlIsGone` (an eliminated guild's control is zeroed; the earlier "territory stays" rule is superseded, [rival-ai.md](../features/rival-ai.md)); five planner tests that run an unattended player for months now give the player gold (`AddGold(100_000)`), because without hires the wages end the guild and an eliminated guild loses its holdings and control, which those tests did not expect.
- **Not executed:** the no-holdings and victory popover texts in the real UI (nothing in the UI can destroy a holding or kill a rival yet; the popover reuse is a placeholder for the UI card), the player's auto-picked target flow in the dialog, a device. iOS: impossible on this host.

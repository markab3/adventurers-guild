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
| LC-01 | A normal game has no popover | Title, New Game | Main scene, no popover, `1 January 1312`, 2 characters (generated start, the defaults since 2027-01-01), `GOLD 160` | Passed |
| LC-02 | One character left is not a loss | DEBUG `Keep one`, set Play | 1 character, no popover, game not over, speed still Play | Passed |
| LC-03 | Last character dropped at month end: month-end card first | DEBUG gold 0, run 31 days | `1 February 1312`, game over, gold 0; no mission card; one month-end card saying `The guild has no characters left.`; popover not shown yet | Passed |
| LC-04 | Clock paused, time buttons inert | Press Play and 2x, `SetSpeed(2)`, advance the clock | Speed 0, date unchanged, Pause shown selected | Passed |
| LC-05 | Popover after the card is dismissed | Dismiss the month-end card | Popover shows; text exactly `You no longer have any more characters and your guild is dissolved.`; one button `OK`, at least 44 px | Passed |
| LC-06 | Modal | Inspect the popover | Last child of Main (over everything), covers the scene, popover and scrim both stop the mouse | Passed |
| LC-07 | No further result cards | Look at cards | No queued or showing result card | Passed |
| LC-08 | Android back does nothing | Read `SceneTree.quit_on_go_back` | False while the popover shows (this checks the setting, not a device back press) | Passed |
| LC-09 | OK returns to the title | Press OK | Current scene is the title: `Underhanded Empire`, New Game, Continue Game; back-button setting restored | Passed |
| LC-10 | Continue Game stays a no-op | Press Continue Game | Still on the title | Passed |
| LC-11 | New Game is fresh | Press New Game | No popover; gold 160; 2 characters; `1 January 1312`; 3 candidates; clock paused with no cards; Play works again | Passed |
| LC-12 | DEBUG `Empty roster`: popover at once | Hires, `Empty roster` | Popover with the exact text immediately (no month-end card), speed 0 | Passed |
| LC-13 | No hiring after dissolution | Force-press a Hire button | Roster stays 0, gold unchanged | Passed |
| LC-14 | OK again, third game fresh | OK, New Game | Title, then 2 characters, 160 gold, 1 January 1312 | Passed |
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

## Card 4 of 4: victory and no-holdings popovers, target picker, loss cards, rival DEBUG controls (2026-12-30, run by the implementer)

Spec: [victory-and-rivals.md](../features/victory-and-rivals.md) "Built: the victory and no-holdings popovers, loss cards, target picker and rival DEBUG controls", [missions.md](../features/missions.md), [main-ui.md](../features/main-ui.md). Owner statements (verbatim there and in [rival-ai.md](../features/rival-ai.md)): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". The texts, picker layout, cards and the notification of the player's own losses are **chosen, owner may change** (the owner has not asked for notifications).

**Tested:** branch `agdm4ui` (on `agdm3ai`, the rival AI card), 2026-12-30, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Headless dummy renderer. **Not tested on a device.**

```bash
dotnet build game && godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/victory_and_targets.gd"   # VT-01..VT-14, 54 checks
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none   # 979 passed
```

Real flow: title, New Game, settings, Start; the DEBUG panel (debug builds, marked for removal) buttons and hooks set the situations up (rivals switched off, skills, intel 5 and a second rival holding granted, 100 chance forced, a rival started on a Root Out or Call in Hit against the player or another rival). Time is advanced with `Main.AdvanceClock`.

| ID | Purpose | Expected | Status |
|---|---|---|---|
| VT-01 | Picker, 0 targets | Intel 0: Root Out and Call in Hit listed locked "Need intel 5 here"; intel 5 where no rival holds anything: Root Out locked "No target here" | Passed |
| VT-02 | Picker, 1 target | Dialog opens at intel 5 beside a rival Headquarters; one row, preselected, guild name, colour (the guild's) and kind "Headquarters"; chance line and requirement checklist as before; Start waits for the team; no goal word in any UI text | Passed |
| VT-03 | Picker, 2 targets | A second rival holding: two rows, none preselected, Start says "Choose a target"; picking the second enables Start | Passed |
| VT-04 | Root Out result card | Safehouse destroyed: card line "Safehouse of the Crimson Hand destroyed"; the rival keeps 1 holding and stands; no "has fallen" | Passed |
| VT-05 | Call in Hit | Four agent rows (portrait, name, the guild name), none preselected; card "A Crimson Hand agent was eliminated"; the rival has 3 characters | Passed |
| VT-06 | Guild falls | Last holding rooted out: "Headquarters of the Crimson Hand destroyed" and "The Crimson Hand has fallen"; two rivals still stand; no game over | Passed |
| VT-07 | Victory after the player's own last mission | One rival; the mission eliminates it: game over, result card shows, popover waits; after Dismiss `VictoryPopover` with "Every rival guild has fallen. Tor-Caelis is yours." and one OK; clock locked; scrim covers the scene; OK to the title; New Game fresh | Passed |
| VT-08 | Scripted run to the win | Three rivals eliminated one by one with the DEBUG button: no popover before the last, then the victory popover; every DEBUG block says ELIMINATED | Passed |
| VT-09 | Force a win under a month-end card | Popover waits behind the card; after Dismiss the victory popover; OK to the title | Passed |
| VT-10 | No-holdings loss | Force the loss under a month-end card: waits; then `NoHoldingsPopover` "You no longer have any holdings and your guild is dissolved." with one OK; no other popover; OK to the title; New Game fresh | Passed |
| VT-11 | Loss by a rival's Root Out | A rival roots out the player's Headquarters: loss card "Your Headquarters in <district> was destroyed", popover waits, then the no-holdings popover | Passed |
| VT-12 | The player is told | A rival destroys the player's Safehouse: card "Your Safehouse in <district> was destroyed", no result card; the map drops the Safehouse mark at once, keeps the Headquarters and ownership; the Holdings screen no longer lists it. A rival's Call in Hit: card "<name> was killed by Crimson Hand"; the roster is one smaller | Passed |
| VT-13 | Rival-vs-rival is silent | A rival roots out another's last holding (it falls) and a third hits a character: no result card, no loss card, no UI text with "destroyed", "eliminated", "has fallen" or "was killed"; no game over | Passed |
| VT-14 | A year | 365 days at 2x, 3 rivals playing (seed 21): no error; ended on day 365 (no win, no loss in that run); 181 UI texts outside the DEBUG panel hold no rival goal | Passed |

- **Also run, all pass, 0 errors in the output:** the other 25 scripts in `tests/integration/` (characters_flow, city_map_sections, coastal_map, custom_maps, district_rewards_flow, district_rewards, game_clock, gold_ui, guild_layout, guild_roster_flow, level_up_flow, lists_screens, lose_condition, main_ui_layout, map_select, mission_dialog, mission_play, mission_rules_ui, missions_reqs, new_game, new_game_settings, new_game_ui, progression_mock_data, rivals_flow, title_time_controls); `rivals_performance.gd` was not re-run.
- **Existing tests changed:** none removed or weakened. Two xUnit tests in `RivalNoticeTests.cs` gained an assertion on the new `CardText`.
- **Found, not fixed:** the 365-day run (VT-14) ends on day 365 for this seed; the win and loss paths inside a year are covered by VT-07 to VT-11 with DEBUG help, and in Core by `EliminationTests.cs`. How often a year ends in a win or loss is in the simulation report in [rival-ai.md](../features/rival-ai.md). The Guild screen "In <district>" line and the Events log screen/toast are not built (other cards).
- **Not executed:** a device or emulator (look on 360 and 390 px, the Android back button, touch), iOS (impossible on this host), the picker with several rows on a real small screen (the rows scroll with the character list; layout checked only by node sizes).

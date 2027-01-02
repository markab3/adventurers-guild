# Integration tests: missions

Pass 2026-12-28 #1, on `hermes` at `9779f22`. Spec: [missions.md](../features/missions.md), REQ-001, REQ-002, REQ-003 in [requirements.md](../spec/requirements.md). The earlier pass (2026-12-27 #1) wrote the cases with nothing to run; PRs #13 to #15 have since added the mission dialog, `MissionEligibility` (Core) and `tests/integration/mission_dialog.gd` (MD-01..MD-10, the implementer's own check). That is why missions was picked: it was not covered and is now executable.

**Status: covered for the owner-stated rules that exist in code (Pickpocket skill rule, away or injured refusal, no control minimum for Pickpocket, locked Shakedown). No findings.** District control values, mission lock flags, team sizes and characters are MOCK data (`game/scripts/mock/MockData.cs`). The lock flag is a hard-coded MOCK boolean, not computed from control, so REQ-002 and REQ-003 cannot be tested as rules yet.

## Commands run (this pass)

| Command | Result |
|---|---|
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` | 54 passed, 0 failed, 0 skipped |
| `dotnet build game` | 0 warnings, 0 errors |
| `godot --headless --path game --import` | Ran (the known harmless EditorSettings error printed) |
| `godot --headless --path game --script "$PWD/tests/integration/mission_dialog.gd"` | RESULT: PASS, 0 failures (existing implementer script, MD-01..MD-10, not modified) |
| `godot --headless --path game --script "$PWD/tests/integration/map_select.gd"` | RESULT: PASS, 0 failures |
| `godot --headless --path game --script "$PWD/tests/integration/missions_reqs.gd"` (new) | RESULT: PASS, 0 failures; run 3 times, same result each time |

## Cases

Automated cases are in `tests/integration/missions_reqs.gd` (new). They tap the real scene in a 390x844 SubViewport: pick a district on the map, tap a mission row, tap character rows, Send and Cancel. The MOCK roster has Doran with Thievery 1 (the boundary), Brakk with 0 and Mira with 3.

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed / Status |
|---|---|---|---|---|---|
| MI-01 | A Thievery-1 character (REQ-001 says Pickpocketing; chosen: Thievery) can be assigned to Pickpocket in the market | App loaded; Doran has Thievery 1 | Tap Market Square, tap Pickpocket, tap Doran, tap Send | Row enabled, Send enabled, dialog closes (REQ-001) | Passed. Caveat: the market's MOCK control is 18, not the lowest value |
| MI-01b | A character sent away is refused for other missions | MI-01 done | Tap Gather Intel, look at Doran, tap his row | Greyed with reason "Away on a mission: Pickpocket, Market Square"; tapping selects nothing; Send stays disabled (main-ui.md: ineligible characters) | Passed |
| MI-02 | Thievery level 0 is refused | Brakk has no Thievery | Open Pickpocket, look at Brakk, tap the row | Disabled with reason "Needs Thievery 1+ (has 0)"; no selection; Send disabled (missions.md "level 1 or more") | Passed. Brakk is enabled for Gather Intel (no stated rule, none invented): passed |
| MI-03 | Pickpocket needs no minimum control | Districts at control 0 (graveyard), 18 (market), 72 (slums) in the MOCK file | Select each, check the Pickpocket row; open the dialog in the graveyard | Unlocked at every value; dialog opens (REQ-001) | Passed at 0, 18, 72. The values are MOCK and nothing computes the lock from control, so this shows only that the UI does not gate Pickpocket |
| MI-04 | Pickpocket is offered in the market only | none | List the districts that show Pickpocket | TBD: the spec names the market only as the example | Informational, no pass/fail: MOCK offers it in 9 of 11 districts (not docks, not the_warrens). Spec undefined |
| MI-05 | Shakedown is gated by high control | Market at MOCK control 18 | Tap Shakedown | Locked, opens nothing (REQ-002) | Passed for the one MOCK case. Below/at/above "high" not executed: value TBD, lock is a hard-coded MOCK flag |
| MI-06 | Success chance rises with control and intel | Two districts equal except control | Compare chance | Not lower at higher control or intel (REQ-003) | Not executed: formulas TBD and no resolution code (Send only marks Away) |
| MI-07 | Phone UI to assign a character | App on a phone | Open a district and assign | Layout and touch beyond the mockups not specified | Not executed, blocked by environment: no device or emulator; headless uses a dummy renderer so nothing is drawn and touch feel cannot be judged. iOS impossible on this host |

`mission_dialog.gd` (MD-01..MD-10: locked mission does nothing, dialog content, reasons for level 0, away and injured, selection, Send and Cancel, team sizes) was re-run and passed; it is not duplicated here. The Core rules are covered by `MissionEligibilityTests` (inside the 54 passed).

## Not executed

- Phone, emulator, touch, performance, rendering, iOS: blocked by environment (no device, emulator or renderer; iOS impossible on Linux).
- REQ-002 threshold behaviour and REQ-003 monotonicity: spec values TBD, no resolution code.
- Mission outcomes, duration, rewards: undecided by the owner; Send only marks Away in MOCK state.

## Findings

None. Observation, not a defect: mission lock flags and control values are MOCK, so a later pass must re-test REQ-002 and REQ-003 once the owner defines "high" and the formulas and code computes them.

## Update: mission logic in Core (2026-12-28, mission logic card)

The mission model, coverage, status and runner now exist as pure Core logic. They are covered by xUnit (`tests/AdventurersGuild.Core.Tests/MissionTests.cs`: catalogue and MOCK data, non-cumulative coverage, one character covering two requirements, two characters covering two, CanStart size edges, busy/wounded/imprisoned exclusion, determinism with a seed, success path gold, counts and pending level-up, failure consequences, characters freed, runner driven by a real `GameClock` at 1x, 2x and paused). No Godot integration script exists for it because **the UI is not wired to the runner yet**: the dialog still runs the MOCK Send, so MI-06 (chance rises with control and intel) stays not executed (the MOCK chance ignores control, intel and infamy: formula TBD). A later UI card must add headless cases for assigning through the runner and for showing busy, wounded and imprisoned status.

## Update: playable missions in the UI (2026-12-28, playable missions card, run by the implementer)

The UI now runs on the Core mission logic (`MissionRunner` on the `GameClock`). Several older cases above describe the earlier MOCK behaviour and are superseded as follows (the scripts were updated in the same card; the old rows are kept as history):

- MI-01b: the started character is **Busy**: reason `Busy: Pickpocket in Market Square` (was `Away on a mission: ...`); the button is now called Start (was Send).
- MI-02: the Pickpocket rule is the mission's skill requirement `Thievery 1` (MOCK). Brakk (Thievery 0) is no longer greyed; he can be picked, but Start stays disabled and reads `Missing Thievery 1`.
- MI-06 is still not executed: the MOCK success chance ignores control, intel and infamy (formula TBD).

New and changed scripts (all headless, `godot --headless --path game --script "$PWD/tests/integration/<name>.gd"`):

| Script | Cases | What it checks |
|---|---|---|
| `mission_dialog.gd` | MD-01..MD-11 | Dialog content, requirement checklist (one line, two lines for Heist), Busy and Wounded reasons, Start text for each missing thing, team size limits (1 to 2, 2 to 3, single agent), selection moves, Cancel, Start makes Busy |
| `mission_play.gd` (new) | MP-01..MP-11 | MOCK start (Sela Busy, Jory Wounded 24 days, strip shows 1); start Pickpocket with Mira through the UI; strip rows with progress and days left; Paused for 30 s changes nothing; half a day fills 5 percent of a 10-day mission; result card on the finishing day (day 10); gold, Guild status and strip agree with the card; Burglary finishes on day 20; Jory 24 -> 4 days; up to 150 Patrol missions (20 days each) in the Slums, with the DEBUG gold control topping up gold before each so month-end wages do not drop characters until a level-up arrow, a control loss (panel value follows) and a wounded status with remaining days were seen; no stuck Busy state |
| `missions_reqs.gd`, `guild_roster_flow.gd`, `lists_screens.gd` | MI-01..MI-05, GR-08, GR-09, LS-02 | Updated for Start, Busy and Wounded texts |

Results this pass (implementer, Linux host, headless dummy renderer): `dotnet test AdventurersGuildCore.sln` 238 passed; all 12 scripts in `tests/integration/` returned `RESULT: PASS`. The `mission_play.gd` outcomes use the MOCK seed (`MockData.MissionSeed`, 4217): Pickpocket by Mira failed and she was imprisoned for 10 days; Burglary by Sela failed and she was imprisoned for 10 days; the Patrol loop saw its level-up, control loss and wound inside 34 missions. The checks compare the card, status, gold and control with each other, so a different seed or MOCK table does not break them, except the MOCK recovery days (30 wounded, 50 imprisoned since 2026-12-29; were 6 and 10) and the MOCK durations (Pickpocket 10, Burglary 20, Patrol 20), the 5 control lost and the 24-day starting wound, which are asserted as MOCK values.

Not executed (blocked by environment): phone, touch, rendering and layout on a real screen (the headless font metrics are larger than real ones, so the dialog's fit on 360 x 640 cannot be judged), iOS (impossible on this host). Not tested on a device.

## Missions listed per district type (2026-12-30, run by implementer)

Owner statement: "Don't show all missions for all districts - only the ones allowed for the district." (verbatim in [missions.md](../features/missions.md), with the table of owner-stated and chosen rows). Branch `agfxgame` on `hermes` 4cea3a6.

| ID | Check | Result |
|---|---|---|
| MI-08 | For every district type in `district_types.json` (17, including the new `BlackMarket`) the listed missions are exactly the anywhere missions plus those whose type list names it (written-out table and derived from the data) | Pass (xUnit `DistrictMissionListTests`) |
| MI-09 | Every type lists Gather Intel, Patrol and Bribe Guards; Residential does not list Smuggle Contraband; Slums list Pickpocket, Fence Items and the anywhere missions only; Docks and gates list Make Contact with Supplier and Smuggle Contraband; Market lists Pickpocket and Shakedown | Pass (xUnit) |
| MI-10 | Allowed but not unlocked missions are listed locked with the reason (Docks at control 0: Make Contact "Needs Control 20+", Smuggle "Needs a supplier contact"); Make Contact unlocks at control 20 | Pass (xUnit) |
| MI-11 | Every one of the 35 Tor-Caelis districts lists exactly its type's missions; Off Market is `BlackMarket`, Market stays `Market`; the city-file validator accepts the map; a New Game works on a map using every legal type | Pass (xUnit) |
| MI-12 | The map's action pane for a Market district lists 10 missions, none of them Smuggle Contraband, 5 locked (`map_select.gd` MAP-06) | Pass (headless) |

All 24 integration scripts exit 0 after the change (one script, `map_select.gd` MAP-06, was updated for the new list: 14 rows with 8 locked became 10 rows with 5 locked, because the owner changed which missions a district lists). `dotnet test`: 530 passed, 0 failed.

Not executed: the pane on a device; iOS.

## Mission resolution logic (2026-12-30, mission resolution card, run by the implementer)

Spec: [mission-resolution.md](../features/mission-resolution.md), REQ-027 to REQ-039. Run in the card's worktree on the branch `agms2core`.

| Command | Result |
|---|---|
| `dotnet test tests/AdventurersGuild.Core.Tests` | 715 passed, 0 failed (new: `MissionResolutionTests.cs`, rewritten failure and chance tests in `MissionTests.cs`, district tests in `StartingStateAndDistrictMissionTests.cs`) |
| `dotnet build game/AdventurersGuild.sln` | 0 warnings, 0 errors |
| `godot --headless --path game --script "$PWD/tests/integration/<each>.gd"` for all 23 scripts | RESULT: PASS for all 23 |

Changed: `mission_dialog.gd` (MD-03, MD-07, MD-10) because the largest team is now `teamMin` + 3 by rule: the dialog shows "1 to 4 agents" for Pickpocket, accepts a third pick, Gather Intel takes extras, Bribe Guards shows "2 to 5 agents". These expectations followed the old MOCK team sizes; the owner rule (3 extras) changed them.

Covered in xUnit: base 50 and 80, +20 per level above the minimum (levels 0 to 3, best character only, two level 1 characters stay level 1), flat +20 per optional skill, extras 10, 15, 20, a fourth extra refused (chance, coverage, Start), clamp at 0 and 100, the Heist worked example (105 clamped to 100); every band boundary of every mission, the band table validated at load, the Safehouse bonus (10 becomes 30, cap at 100, only the player's Safehouse in that district counts), determinism with a seed, the distribution over 20,000 seeded runs against the band widths, Killed removing one participant from the roster, the last character dissolving the guild, other participants freed; infamy for all six outcomes, success, the cap, once per mission, Safehouse to Clean Getaway; Establish cost at Start and no refund, holding on success only, "Not enough gold (need 50)", one of each per district, "Already established", a rival unaffected, the 32 Safehouse and 5 Storehouse districts and Scry's two districts exact against `tor_caelis.json`, every other mission's type rule unchanged.

Not executed: the Android build, a device or emulator (the UI changed only in the result card lines, the Start refusal text and the district check), iOS (impossible on this host).

## Mission rules in the UI (2026-12-30, card "Mission rules in the UI", run by the implementer)

Spec: [mission-resolution.md](../features/mission-resolution.md), [main-ui.md](../features/main-ui.md) "Mission rules in the UI", [guild-assets.md](../features/guild-assets.md). Run in the card's worktree on the branch `agms3ui` (based on `agms2core`, PR #54, which had not merged when the card ran).

| Command | Result |
|---|---|
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` | 719 passed, 0 failed (4 new: `DebugForcedRollTests.cs`) |
| `dotnet build game` | 0 errors |
| `godot --headless --path game --script "$PWD/tests/integration/mission_rules_ui.gd"` (new) | RESULT: PASS, 0 failures, 87 checks; run twice, same result |
| the other 23 scripts in `tests/integration/` | RESULT: PASS for all (unchanged scripts) |

New script `mission_rules_ui.gd` (headless, the real `main.tscn` in a 390 x 844 SubViewport; failures are forced with the DEBUG controls `MapScreen.DebugForceChance` / `DebugForceScore`; Sela's MOCK Burglary is run to its end first so it does not take the forced roll):

| ID | What it checks |
|---|---|
| MR-01 to MR-05 | The chance line for an empty team, one character (requirement bonus and optional skill, clamp text "-> capped at 100"), another character, the first and second extra (+10, +5), and unticking; the counter "Extra characters N of 3"; the checklist headed Optional with covered or not and by whom; Gather Intel base 80 |
| MR-06 | Extras cap at 3: with four characters ticked (1 + 3 extras) a fifth tap is refused and the counter stays 3 of 3 |
| MR-07 | Scry absent from Northreach (Residential) and from Docks, present in the Academy and the Temple |
| MR-08 to MR-10 | Establish Storehouse in Docks: the list row shows "50 gold", the dialog shows "costs 50 gold"; with 40 gold Start is disabled with "Not enough gold (need 50)" and nothing is charged; with 1,000 gold Start takes 50 (gold 950) |
| MR-08 (2026-12-30) | Owner: control is needed to establish. In Docks, not held: both Establish rows are locked and read "Need control of this district · 50 gold"; after the DEBUG player-takes hook the rows are open and the cases above run unchanged |
| MR-11 to MR-14 | On success the card says "Storehouse established in Docks"; the map marks Docks; Holdings lists the Headquarters and the Storehouse (icon, name, kind tag, district); the Storehouse opens the inventory view (capacity "0 of 40", "Empty", Back; text changed on card 5 of 7) and Back returns; the action pane lists the holding and greys Establish Storehouse "Already established"; district lists spot-checked (Warehouse both, Citadel neither) |
| MR-15, MR-16 | A Safehouse (given with the DEBUG button) is marked on the map and shows the info card "Adds 20 to the failure score of missions in this district..."; a Heist failure with score 22 in that district shows "Fight Broke Out", "Failure score: 42", "Safehouse bonus +20", "Infamy +1" and one lit pip |
| MR-17 | A fresh game per outcome, Heist with a forced chance 0 and score 3, 20, 35, 50, 70, 90: the card shows Character Killed, Character Captured, Character Wounded, Fight Broke Out, Close Call, Clean Getaway, the score line, no Safehouse line, "Infamy +1" with one lit pip for all but Clean Getaway (no line, no pip), the affected character with a portrait for the first three; Killed removes the named character from the Guild screen (6 to 5), the others leave the roster unchanged |
| MR-18 | With one character left, Burglary and a forced Killed: the card shows Character Killed, the dissolved popover is absent until the card is dismissed, then present |

Not executed: the Android build and any run on a device or emulator (touch, how the dialog fits a real phone, the look of the icons and map marks, which headless does not draw), iOS (impossible on this host). The infamy cap message ("Infamy stays at the maximum") is not covered by a headless case.

Findings (not fixed, separate work): the MOCK roster has nobody with Streetwise, so Establish Safehouse cannot be started in the legacy MOCK game (the DEBUG "Give Safehouse here" button stands in); the dialog rows are 72 px high (the card text said 44 px, which is the minimum touch height of buttons).

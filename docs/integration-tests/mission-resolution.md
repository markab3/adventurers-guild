# Integration tests: mission-resolution

Feature: [mission-resolution.md](../features/mission-resolution.md). Requirements: REQ-027 to REQ-035 and REQ-039 (chance, outcomes, bands, Safehouse, infamy); REQ-036 to REQ-038 are covered by `mission_rules_ui.gd` (MR-07 to MR-15) and are not repeated. Pass 2026-12-31 #2, on `hermes` at `f57dccf`.

Why this feature: it is the only feature file with built, owner-stated behaviour that had no integration record of its own; [missions.md](missions.md) only quotes the implementer's runs. No earlier finding is fixed-pending (the one open finding, F-1 in [infamy.md](infamy.md), has no fix on `hermes`), so no covered feature was revisited.

The idea of this pass: the existing xUnit and `mission_rules_ui.gd` tests assert numbers that were typed into the tests. These new tests take the band table and the worked examples from the **document itself** (parsed from the markdown), so a change to the data or to the document that makes them disagree is caught. Every band number is MOCK (the owner gave none); the tests check that the game does what the document says, not that the numbers are right.

## Run

```bash
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none --filter "FullyQualifiedName~MissionResolutionDocConformance"   # MRES-01..MRES-05 (52 tests)
godot --headless --path game --import   # once per worktree
godot --headless --path game --script "$PWD/tests/integration/mission_resolution_flow.gd"                                   # MRES-06..MRES-12
```

## Cases

| Id | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| MRES-01 | The document's band table and the shipped mission data describe the same 19 missions and the same bands | `docs/features/mission-resolution.md`, `Data/mock_missions.json` | xUnit parses the table and compares every row with the catalogue (including the "none" cells and the last bound 100) | Same missions, same bands, last bound 100 (doc "The failure score and the bands") | 20 tests (1 + 19 rows) pass | Passed |
| MRES-02 | Through the real `MissionRunner`, every band bound, the score one above it, 0 and 100 give the document's outcome, without a Safehouse and with one (+20, capped at 100) | Per mission; MOCK gating (district, skills, team, cost, target) removed so only the bands are under test | Forced failing roll, forced score, advance to the finish day, read outcome and score | Outcome of the first band whose bound is at or above the score; Safehouse adds 20 capped at 100 (REQ-034, REQ-035) | 19 missions x all boundaries x 2: all agree with the document | Passed |
| MRES-03 | The document's four Heist failure examples | Heist, Pearl | Scores 22, 22+Safehouse, 4+Safehouse, 90+Safehouse | Captured; Fight Broke Out (42); Captured (24, Killed avoided); Clean Getaway (100) | As written | Passed |
| MRES-04 | The document's worked chance examples (Heist 105 clamped to 100, Heist 50, Gather Intel 80, Pickpocket 90, Assassinate 70, Patrol 65, Root Out 70, Establish Storehouse 80) and Root Out with seven assigned refused | Rows built with the skills written in the table; optional skills removed as the table says "none listed" except the Heist row | `MissionChance.SuccessChance`, `MissionRunner.Start` | The sums of the table; "refused, more than 3 extras" (REQ-027 to REQ-032) | All equal; refused (reason contains "at most") | Passed |
| MRES-05 | Infamy change per outcome (Clean Getaway 0, every other failure 1, once per mission) | Heist with three characters | Forced scores 0, 10, 30, 45, 70, 90 | 1, 1, 1, 1, 1, 0 (REQ-039) | As expected | Passed |
| MRES-06 | A player sees the document's outcome on the result card for every score at and around each bound of Pickpocket (0, 15, 16, 25, 26, 55, 56, 100) | Fresh legacy start, gold 5000, Pickpocket in the Market with Doran | Force chance 0 and the score with the DEBUG controls, Start, advance 10 days | Card title "Pickpocket: failure", outcome name from the document row, "Failure score: N", "Infamy +1" except for Clean Getaway | All 8 as expected | Passed |
| MRES-07 | Gather Intel base 80 (REQ-028) in the dialog; Gather Intel's bands through the UI | Gather Intel dialog in the Market | Read the chance line with an empty team | "Success chance 80%: base 80" | Line as expected. The legacy MOCK roster has nobody with Gather Information, so no character can start it and the bands were **not run through the UI** (Core covers all 19 rows in MRES-02) | Chance line passed; UI bands not executed (environment: MOCK roster) |
| MRES-08 | Captured and Wounded hit exactly one participant; Close Call hurts nobody; days left (MOCK 50 and 30) | Team of three (Doran, Mira, Pim) | Score 10 (Captured), score 20 (Wounded), score 40 (Close Call, Doran alone) | One of three "Imprisoned, 50 days left" or "Wounded, 30 days left" on the Guild screen, the others Idle; Close Call nobody (doc "Outcome effects") | One hurt, two free each time; card names the victim and the return date | Passed |
| MRES-09 | The Safehouse adds 20 to the score, capped at 100, only for a Safehouse of the player in the mission's district; the card says so | Safehouse in the Market (DEBUG "Give Safehouse") | Rolled 5, 6, 30, 80 and 100 in the Market; a Safehouse in the Docks and a score of 5 in the Market | Score 25, 26, 50, 100, 100 with the matching outcome and the line "Safehouse bonus +20"; no bonus line from the Docks Safehouse (REQ-035) | As expected | Passed |
| MRES-10 | A success pays the reward (MOCK 40 gold), shows no outcome and no infamy line, leaves the character free | Forced chance 100 | Pickpocket, 10 days | "Pickpocket: success", "Reward: 40 gold", gold +40 (REQ-033) | As expected | Passed |
| MRES-11 | A failure pays nothing | Forced chance 0, score 90 | Pickpocket, 10 days | Gold unchanged, no reward line | As expected | Passed |
| MRES-12 | Forced chance 100 always succeeds (3 fresh games) | | | 3 of 3 successes | 3 of 3. This tests the forced path only; the 50 percent rate is `MissionResolutionTests.TheDistribution_OverManySeededRuns` | Passed |
| MRES-13 | The natural 50 percent success rate seen from the UI | | | REQ-027 | Not run through the UI: it needs hundreds of missions per statistic and the game stalls after about 13 game months of one game (finding F-1). The rate is covered in Core (`SuccessChanceTests`, the seeded distribution test) | Not executed (covered by xUnit) |
| MRES-14 | What Close Call and Fight Broke Out do beyond the card; how control, intel and infamy enter the chance | | | Open questions in the spec (REQ-003, REQ-005, doc "Open Questions") | Spec undefined | Not executed (spec undefined) |
| MRES-15 | Look of the result card, layout and touch on a phone | Phone | | | No device, emulator or renderer on this host; headless uses the dummy renderer. iOS impossible on Linux | Not executed, blocked by environment |

Existing coverage that this pass relies on and did not change: `mission_rules_ui.gd` (MR-01 to MR-30: chance line pieces, extras counter, every failure outcome of Heist, Establish missions, Safehouse card), `mission_play.gd`, `mission_dialog.gd`, and the Core `MissionResolutionTests`.

## Commands run (this pass)

| Command | Result |
|---|---|
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` (twice) | 1064 passed, 0 failed, 0 skipped (1012 before, 52 new) |
| `godot --headless --path game --script "$PWD/tests/integration/mission_resolution_flow.gd"` (3 times) | `RESULT: PASS (0 failure(s))` each time |
| every other `tests/integration/*.gd` (30 scripts, `rivals_performance.gd` and the skipped-by-default `year_stall_repro.gd` left out) | all `RESULT: PASS` |

## Findings

None open from this pass. Observations, not defects:

- The worked-example table in the document lists the Pickpocket, Assassinate Official and others with "none listed" optional skills, while the shipped MOCK data now lists optional skills for them (Pickpocket: Stealth). The document says the table is MOCK and the examples are about the arithmetic, so MRES-04 builds those rows without optional skills as the table says. No action.
- Two failures in my first drafts were my own errors: the seven-assigned Root Out case ran into the target gate first ("Need intel 5 here"), and Gather Intel cannot be started by anyone in the legacy MOCK roster. Both were fixed in the test, not the game.

## Not executed

- Gather Intel bands through the UI (no character with Gather Information in the legacy MOCK start; Core covers them).
- Natural success rate through the UI (long runs hit F-1; covered in Core).
- Phone, touch, rendering, real frame times: blocked by environment (no device, emulator or renderer). iOS: impossible on this host.

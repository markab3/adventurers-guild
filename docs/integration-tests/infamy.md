# Integration tests: infamy

Feature: [infamy.md](../features/infamy.md). Requirements: REQ-005 (scale and effects: effects TBD), REQ-039 (failures raise infamy), REQ-040 (cap 10). Pass 2026-12-31 #1, on `hermes` at `3f16c5c`.

Script: `tests/integration/infamy_flow.gd` (IN-01..IN-08, 23 checks), run headless against the real main scene with the real Core logic. Known failure repro: `tests/integration/year_stall_repro.gd` (finding F-1, skipped by default).

Why this feature: it was the only feature with owner-stated, built behaviour and no integration record of its own (REQ-039 and REQ-040 were built on 2026-12-30; `mission_rules_ui.gd` MR-16/MR-17 only check a single failure from 0). No earlier finding was open, so no covered feature was revisited.

## Run

```bash
godot --headless --path game --import   # once per worktree
godot --headless --path game --script "$PWD/tests/integration/infamy_flow.gd"
AG_RUN_KNOWN_FAILURES=1 godot --headless --path game --script "$PWD/tests/integration/year_stall_repro.gd"   # F-1
```

Missions are Pickpocket in the Market (MOCK, 10 days, bands: Wounded to 25, Close Call to 55, Clean Getaway to 100) played one at a time, with the DEBUG roll controls (`DebugForceChance`, `DebugForceScore`, debug builds only) because a forced roll applies to the next mission to resolve. Gold is raised first with the DEBUG gold control so wages never dissolve the guild.

## Cases

| Id | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| IN-01 | Infamy starts at 0 (owner 2026-12-30), ten pips drawn | Fresh main scene (legacy start) | Read the status bar pips; let the settling mission finish (forced success) | 10 pips, 0 lit; still 0 after a success | 0 of 10 lit, 0 after the settling mission | Passed |
| IN-02 | A success adds 0 (REQ-039) | IN-01 | Pickpocket, forced chance 100, 10 days | Card "Pickpocket: success", no Infamy line, 0 pips | As expected | Passed |
| IN-03 | Clean Getaway adds 0 (owner: "All failures other than clean Getaway") | IN-02 | Forced failure, score 90 | Card "Clean Getaway", no Infamy line, 0 pips | As expected | Passed |
| IN-04 | Each other failure adds exactly 1 and it accumulates; a success or Clean Getaway in between changes nothing | IN-03 | Four forced Close Calls, then a success, then a Clean Getaway | Card "Infamy +1" each time, pips 1, 2, 3, 4; still 4 after the success and after the Clean Getaway | As expected | Passed |
| IN-05 | Cap 10 (REQ-040): ten failures from 0 give 10, the eleventh adds nothing | IN-04 (4 lit) | Six more Close Calls, then two more | Pips 5..10; failures 11 and 12 show "Infamy stays at the maximum", 10 pips, still ten drawn | As expected | Passed |
| IN-06 | A New Game starts at 0 again | IN-05 (infamy 10) | `MapScreen.DebugNewGame(7)` (reloads the main scene, same path as New Game) | New scene, 0 of 10 pips lit | As expected | Passed |
| IN-07 | One failure with three characters adds 1, not 3 (REQ-039) | Fresh scene | Pickpocket with three characters, forced score 20 (Character Wounded) | Outcome "Character Wounded", "Infamy +1", 1 pip | As expected | Passed |
| IN-08 | Infamy changes no success chance (mission-resolution.md rule 7: no infamy term; effects TBD) | Fresh scene | Read the chance line with infamy 0, fail three times, read it again | Same line at infamy 0 and 3 | "Success chance 70%: base 50, optional Stealth +20" both times | Passed |
| IN-09 | Infamy persists over a long game: twelve Heists in a row (360 days) | Legacy start, gold 5000 | `year_stall_repro.gd` | Each mission resolves with a card; infamy reaches 10 and stays | Missions 1 to 9 resolve; mission 10 never resolves (finding F-1) | **Failed** (finding F-1) |
| IN-10 | What infamy does at any value (harder missions, authorities) | | | REQ-005: effects TBD | Spec undefined | Not executed (spec undefined) |
| IN-11 | Rival infamy is never shown to the player; the DEBUG panel shows it | | | infamy.md | Covered by unit tests (`RivalAggressionTests`, `MissionResolutionTests`) and `rivals_flow.gd` RV-xx; no new case | Not re-executed |
| IN-12 | Look of the ten pips on a phone, touch | Phone | | | No device, emulator or renderer on this host. iOS impossible | Not executed, blocked by environment |

## Finding F-1: the world stops after about 13 game months while the date keeps advancing (OPEN, no fix card)

- **Expected:** time passing resolves missions, pays the month end and lets rival missions finish, for as long as the guild stands (REQ-018, REQ-027, the clock rules in game-clock.md; no spec ends the game at a date).
- **Actual:** in the run below, the 10th Heist of a series (started 15 February 1313, due 17 March 1313) never resolved. For the next 90 game days the date advanced, but the gold stayed constant at 5,065 (no month end, no wages), the Events log stopped at "17 February 1313: The Silver Serpents killed Sabine Thorn in Slums", and the DEBUG rival panel still lists rival missions "until 17 February 1313" three months later. The guild had not dissolved (`GameOver` false, no popover), the roster was intact and Doran and Brakk showed "Busy: Heist in Pearl". No error or exception was printed (checked with `--verbose`). Deterministic: identical in 3 runs and in the earlier variants of the script.
- **Steps to reproduce:** `godot --headless --path game --import`, then `AG_RUN_KNOWN_FAILURES=1 godot --headless --path game --script "$PWD/tests/integration/year_stall_repro.gd"`. The script: legacy start, gold 5000, ten consecutive Heists in Pearl with Doran and Brakk, each forced to a Close Call (chance 0, score 70), 30 days each, dismissing result, loss and month-end cards. It fails at "failure 10: 'no card'" and, as a consequence, IN-05 (cap) and IN-06.
- **What it is not (evidence):** not a rival-only effect of elapsed time: a legacy game with no player missions run for 900 days (`seed 0`, ad hoc probe, not committed) kept paying month ends and kept rivals active throughout, including after one rival was eliminated (NoHoldings) around day 150. Not game over, not an open popover, not a hidden card (all card groups were empty; the loss cards "killed by Silver Serpents" that the rivals' kills raise are dismissed by the script).
- **Likely cause:** unresolved. The world's clock handlers (player mission runner, month end, rival planner) all stopped on the same day while the clock's date kept moving. The last event on that day is a rival's kill of a character ("Sabine Thorn"), so a rival Call in Hit resolving on 17 February 1313 is the suspect (hypothesis, not confirmed). I did not look for the cause in production code beyond this.
- **Fix kind:** unknown and likely wider than a one-line guard (it needs a debugger session on the clock/runner/planner chain). Per the owner rule (unsure means wider), **no fix card was filed; waiting for the owner.**
- **CI:** `year_stall_repro.gd` is skipped unless `AG_RUN_KNOWN_FAILURES=1`, with a reason naming F-1. The integration scripts are not run by CI (`docs/testing.md`), so nothing is left red.

## Not executed

- IN-10: infamy effects are not defined (REQ-005 TBD), nothing to test.
- IN-12: touch, pip look, any phone: blocked by environment (no device, emulator or renderer). iOS: impossible on this host.

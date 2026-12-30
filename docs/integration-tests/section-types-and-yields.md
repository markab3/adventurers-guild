# Integration tests: section types and yields (district rewards)

Pass 2026-12-30 #1, on `hermes` at `8cba273`. Spec: [section-types-and-yields.md](../features/section-types-and-yields.md), REQ-024 and REQ-025 (built), REQ-026 (not built), with the month-end rules in [monthly-cycle.md](../features/monthly-cycle.md).

**Update 2026-12-30 (card "Rival world rules"):** the player now also earns the MOCK district incomes, so SY-01 in `district_rewards_flow.gd` was changed: a starting district other than Slums and Docks may show one income line ("<District>: +N gold") and the gold check includes it; the Docks (30) and Slums (2 recruits) cases are unchanged. `lose_condition.gd` LC-03 allows the start district's income as leftover gold, and `mission_play.gd` MP-09 expects the Patrol success to add 5 control (MOCK). SY-11 (control changing mid-game) can now be tested through missions. All 24 integration scripts re-run: only the six `lists_screens.gd` portrait-load failures (LS-09) remain, as before this card (headless).

**Status: covered for the two owner-stated rewards that exist in code (Slums recruits, Docks gold). No findings.**

Why this feature: it is the only feature in COVERAGE.md still marked "Not covered" whose behaviour has been built since the last pass (PR #47, district rewards). The implementer's own script (`district_rewards.gd`, DR-01..DR-06) checks one Slums seed and one Docks seed; this pass adds independent checks over many seeds and the boundaries. infamy has no code (REQ-005 TBD) and was not picked.

Tested: Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8, headless (dummy renderer: nodes, text and state are real, nothing is drawn). Gold, wages, names and starting districts are MOCK or seeded. "Control" is the chosen reading (control at or above the threshold; a New Game's start district is controlled). The credit before wages and the 2 extras as hire candidates tagged SLUMS are chosen readings (section-types-and-yields.md Behaviour), not plain owner words.

Control of a district cannot change during play yet (no mission outcome changes control), so the only way to control the Slums or the Docks is to start there. The "not controlled" side is covered by every other starting district. Losing or gaining control mid-game, and a control just below the threshold, are covered by Core unit tests only (`DistrictRewardTests`), not through the UI.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/district_rewards_flow.gd"   # SY-01..SY-07 (new, about 30 s, 3 runs: identical)
godot --headless --path game --script "$PWD/tests/integration/district_rewards.gd"        # DR-01..DR-06 (implementer's)
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| SY-01 | The first month end gives exactly the reward of the starting district, for any start (REQ-024, REQ-025: only the Slums give recruits, only the Docks give gold, no other district gives a reward) | DEBUG New Game with seeds 0..59 (27 distinct starting districts, read from the Holdings screen) | For each seed: read gold and wages; run 31 days (1 Jan to 1 Feb); read the month-end card, the status bar gold and the Hires list | Slums start: card line `Slums: 2 extra recruits available`, no Docks line, gold = start - wages, 5 candidates (3 CITY, 2 SLUMS). Docks start: `Docks: +30 gold`, gold = start + 30 - wages, 3 candidates. Any other start: no reward line, gold = start - wages, 3 candidates | 60 of 60 as expected: Slums on seed 50, Docks on seed 57, 25 other districts | Passed |
| SY-02 | The Slums reward is monthly: the 2 extras come again each month, the list is new each month, no gold added (REQ-024 \"per month\") | Slums start (seed 50) | Run to 1 Feb, read the Hires list; run to 1 Mar, read it again | 1 Mar: 5 candidates, 2 SLUMS and 3 CITY; the names differ from February's; gold = start - 2 wages | As expected; gold 796 = 1240 - 2 x 222 | Passed |
| SY-03 | A SLUMS candidate can be hired like any other; the extras do not depend on the roster (REQ-024) | Slums start, after 1 Feb | Hire a SLUMS-tagged candidate; read the list and the Guild list; run to 1 Mar; read the list | Roster 4 + 1 = 5 and shows the name; list shows 4 candidates; on 1 Mar 5 candidates again with 2 SLUMS, and the hired name is not offered again | As expected | Passed |
| SY-04 | The Docks gold is credited on every month end of a year, not once (REQ-025 \"a month\") | Docks start (seed 57), DEBUG gold set to 100000 so nobody is dropped | Run 365 days (1 Jan 1312 to 1 Jan 1313) | 12 month ends: gold = 100000 + 12 x (30 - wages) | Date 1 January 1313; gold 97732 = 100000 + 12 x (30 - 219) | Passed |
| SY-05 | The Docks gold is credited before the wages (chosen reading, monthly-cycle.md) and boundaries of the pay rule (REQ-017, REQ-018) | Docks start, DEBUG gold = wages - 30, and a second game with wages - 31 | Run 31 days; read the card, the dropped lines and the gold | wages - 30: everyone paid, nobody dropped, gold 0. wages - 31: at least one dropped, gold >= 0 | wages 219: gold 189 -> none dropped, gold 0; gold 188 -> 1 dropped, gold 41 | Passed |
| SY-06 | A start with no reward gets none, even when the gold is short (REQ-024, REQ-025: no other district gives a reward) | Non-reward start (seed 0, wages 178), DEBUG gold = wages - 30 | Run 31 days | Someone is dropped (no +30 to save them), 3 candidates only | 1 dropped, 3 candidates | Passed |
| SY-07 | The Slums recruits do not depend on being able to pay | Slums start, DEBUG gold = wages - 1 | Run 31 days; read the Hires list | 5 candidates, 2 SLUMS (chosen reading: the reward is for controlling, not for paying) | 5 candidates, 2 SLUMS | Passed |
| SY-08 | The implementer's cases DR-01..DR-06 (no card before 1 Feb, one card on 1 Feb, Slums and Docks lines, gold, 5 and 3 rows) | seeds 119 and 62 | `district_rewards.gd` | See the script | All PASS, re-run this pass | Passed (re-run) |
| SY-09 | Core rules: reward table, control at the threshold, credit before wages, hire list, ids exist in the shipped map | none | `dotnet test` (`DistrictRewardTests`) | See the tests | All 473 tests pass | Passed (re-run) |
| SY-10 | Smuggle and Contact Supplier at the Docks (REQ-026), gate missions, rewards of other districts, Market and Off Market missions | n/a | n/a | Owner: not decided; mission names, team size and contact storage are open | Not executed: not built, spec open | Not executed (spec TBD / not built) |
| SY-11 | Losing control mid-game stops the reward; control one below the threshold | n/a | n/a | Control cannot change in play yet | Not executed through the UI: no way to change control in the app. Unit tests only (SY-09) | Not executed (not built) |
| SY-12 | Month-end card look, spacing and readability on a phone | Phone or emulator | Pass a month end | Readable | Not executed: no device, emulator or renderer. iOS impossible on this host | Not executed, blocked by environment |

Notes: the script reads the starting district from the headquarters row of the Holdings screen, not from a hard-coded seed table. Mission result cards that appear at the month end (MOCK missions can finish then) are dismissed so the queued month-end card shows. SY-04 sets the gold high first because with the starting gold the guild runs out of money by autumn and is dissolved (the clock locks): that is the intended lose condition (REQ-019), not a defect.

## Other runs this pass (same commit, with the new script in the tree)

| Command | Result |
|---|---|
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` | Passed: 473, failed 0, skipped 0 |
| `dotnet build game` and `godot --headless --path game --import` | OK (the usual EditorSettings message only) |
| All 23 `tests/integration/*.gd` scripts, one run each (22 existing + the new one) | All print `RESULT: PASS` |
| `district_rewards_flow.gd` | 3 further runs: PASS, identical output |

## Findings

None.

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

---

# Pass 2027-01-01 #1: the 2026-12-31 district rules (REQ-057, REQ-058; REQ-056 default 20)

On `hermes` at `7fa344e`. Spec: [section-types-and-yields.md](../features/section-types-and-yields.md) (section "Owner Statement: default reward 20, gates 30, Traveller's Hearth grants intel (2026-12-31)"), REQ-056, REQ-057, REQ-058.

Why this feature again: the record above (2026-12-30) predates PR #75 (`8475bcd`), which changed the spec and the code of this feature: default reward 40 to 20, all gates 30, and a new reward kind (the Traveller's Hearth grants intel in a random district each month). No finding of this feature is open, so this is not a fix re-test; the feature is "partly covered" and has new built behaviour without an integration record of its own. The implementer's `monthly_cycle_flow.gd` MC-01 (gold by start district, now with the gates at 30 and Commons at 20) and MC-11 (one seed: the card line and the 15 gold) cover the gold side and the card line; this pass adds the effect the player can see on the map (the Intel pips), the year, repeatability, the cap, control loss and the Events tab.

Tested: Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8, headless (dummy renderer: nodes, text and state are real, nothing is drawn). The amount +1, the uniform seeded pick and the card line are chosen readings (spec: chosen, owner may change); "Intel in a random district every month", "Docks and all gates are 30" and "default 20" are owner-stated. Intel is read as a player would: the district is tapped on the map (`MapArea.Select`) and the lit Intel pips of the action pane are counted. Rivals are switched off with the DEBUG control where the test needs a stable control of the Hearth (TH-01..TH-07); TH-08 runs with them on.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/travellers_hearth_flow.gd"   # TH-01..TH-08 (new, about 35 s, 3 runs: identical)
godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_flow.gd"       # MC-01, MC-08, MC-11 (implementer's, re-run)
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none   # TravellersHearthTests, DefaultRewardAndControlTests
```

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| TH-01 | A start in the Traveller's Hearth grants +1 intel in one district at the first month end, visible on the map (owner 2026-12-31, REQ-058) | DEBUG New Game on a seed that starts in the Hearth (seed 30, found by scanning seeds 0..299 on the Holdings screen), rivals off, gold 100000 | Count the lit Intel pips of all 35 districts on the map; run 31 days; read the month-end card; count again | One card line `Traveller's Hearth: +1 intel in <district>` and `Traveller's Hearth: +15 gold` (the Hearth keeps its Inns gold); the named district gains exactly one pip, no other district changes | Line `+1 intel in Warehouse`, `+15 gold` present, pips 0 to 1, only Warehouse changed | Passed |
| TH-02 | Every month of a year, and the pick is random (REQ-058 "every month", "random district") | As TH-01 | Play 12 month ends (1 Jan 1312 to 1 Jan 1313); each month the pips before and after | 12 cards each with one line; total pips +1 each month, the named district +1; the picks are not always one district | 12 picks: Warehouse, Temple, Docks, Moonstone, Artisans District, Marina, Big Hill, Ironhold, The Heights, Smugglers' Shore, Market, The Brambles (12 distinct); total pips 12 | Passed |
| TH-03 | The pick is seeded: the same game gives the same picks (chosen reading) | As TH-01, a second game on the same seed | Play the 12 month ends again | The same 12 districts in the same order | Identical to TH-02 | Passed |
| TH-04 | A start outside the Hearth gets no intel (REQ-058 is about the Hearth) | Seed 7 (starts in Market), rivals off | 3 month ends, pips before and after | No card line, no new pip | None, as expected | Passed |
| TH-05 | The cap: the pick is among the districts below intel 5; with all at 5 nothing happens and no line is shown (chosen reading) | Hearth start, rivals off; the DEBUG intel button sets 5 in 34 districts and 0 in Market | Month end 1: read card and pips. Then set Market to 5 as well; month end 2 | Month end 1: the line names Market (the only open district), pips 170 to 171. Month end 2: no intel line, the `+15 gold` line stays, pips stay at 175 | As expected: `+1 intel in Market`, then no line and `+15 gold` | Passed |
| TH-06 | All three gates pay 30 gold a month (owner 2026-12-31 "all gates are 30"), no intel | One start in each of North Gate (seed 61), Main Gate (seed 4), South Gate (seed 17) | First month end: read the card | `<Gate>: +30 gold`, `Headquarters: +80 gold`, no intel line | As expected for all three | Passed |
| TH-07 | The reward raises no notice (chosen: no rival is notified, the guild gets no event) | Hearth start, rivals off | 3 month ends, open the Events tab | No Events entry for the reward | 0 rows | Passed |
| TH-08 | The reward stops when the Hearth is lost (spec: "the reward stops the month after control is lost", looked up at each month end), with the rivals on | Hearth start (seed 37 since 2027-01-01; seed 30 was the first Hearth start but, after the random stream shifted, a rival move on the last day of a month dropped control below 50 between the read and the payout, a timing mismatch of the test and not of the rule), rivals on, gold 100000 | On the eve of each of 8 month ends read the Hearth's control on the map; read the card | While a control number is shown: lines present exactly when it is at or above 50 | Months 1 and 2: control 60 and 55, both lines present. Month 3 onward: the pane shows `Unknown: need intel`, and neither line is on the card (6 months). No mismatch where a number was shown | Passed (months 3 to 8 are consistent with lost control, but the control number was not shown, see O-1) |
| TH-09 | Gold amounts of the other districts, the Commons default 20, gates 30, Pearl 40 (REQ-056, REQ-057) | 40 seeds | `monthly_cycle_flow.gd` MC-01, MC-08 | See that record | Passed (re-run, the implementer's script) | Passed (re-run) |
| TH-10 | A rival holding the Hearth gets the reward too, unreported to the player (REQ-058) | Rival holds the Hearth | n/a | Not visible to the player by design | Not executed through the UI: by design nothing is shown to the player. Core `TravellersHearthTests` cover the rival side (re-run, pass) | Not executed (not observable) |
| TH-11 | Control of the Hearth gained and lost at the exact threshold, a tie holds nobody | n/a | n/a | n/a | Not executed through the UI: no way to set control in the app (missions change it by 5 at a time and rivals act randomly). Core unit tests only | Not executed (no way in the app) |
| TH-12 | Look of the extra card line on a phone | Phone or emulator | Pass a month end | Readable | Not executed: no device, emulator or renderer. iOS impossible on this host | Not executed, blocked by environment |

## Other runs this pass (same commit, with the new script in the tree)

| Command | Result |
|---|---|
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` | Passed: 1092, failed 0, skipped 0 |
| `dotnet build game` and `godot --headless --path game --import` | OK (the usual EditorSettings message only) |
| `travellers_hearth_flow.gd`, 3 runs | RESULT: PASS each, identical output |
| The 33 other `tests/integration/*.gd` scripts (`rivals_performance.gd`, measurement only, and `year_stall_repro.gd`, skipped by default, left out), one run each | All exit 0, 0 FAIL lines |

## Observations (not confirmed defects)

- O-1 (consistent with the spec, a design question): in TH-08 the player lost control of its own Headquarters district within two months (control 60, 55, then not shown) to the rivals' Patrol missions. The pane then says `Unknown: need intel` for the player's own HQ district. This is what [intel-levels.md](../features/intel-levels.md) defines: the player's intel starts at 0 in every district and level 0 shows "Unknown: you need intel here to see who controls it"; the line "Level 1: shows who controls the district" under the pips is the hint for the NEXT level, not the current one. Not a defect. Whether a guild should always see who holds the district of its own Headquarters is a question for the owner; the spec does not say.
- My first draft of TH-02 failed from month 3 because the rivals had taken the Hearth (the reward stops with control, as specified); the test now switches the rivals off for TH-01..TH-07 and TH-08 covers the rival case. My first draft of TH-07 matched "Gather Intel in" and "Traveller's Hearth" in rival failure notices (test error). Neither was a defect.

## Findings

None. No fix card filed.

# Integration tests: monthly cycle

Pass 2026-12-31 #3, on `hermes` at `3479db7`. Spec: [monthly-cycle.md](../features/monthly-cycle.md), with [guild-finances.md](../features/guild-finances.md) and [section-types-and-yields.md](../features/section-types-and-yields.md); REQ-007, REQ-017, REQ-018, REQ-053, REQ-054, REQ-056 in [requirements.md](../spec/requirements.md).

**Status: covered through the UI for the built rules. No findings.**

Why this feature: it is the one feature file whose built rules (monthly boundary, wages by level, district income from the document's table, the default gold (40 when tested, 20 since 2026-12-31), the monthly hire list) had no record of their own. Earlier records cover only parts: the Headquarters, Docks and Slums credits ([section-types-and-yields.md](section-types-and-yields.md) SY-01..SY-07), the drop rule and card ([guild-finances.md](guild-finances.md) GU-08..GU-11). No finding was open, so no covered feature was revisited.

Tested: Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8, headless (dummy renderer: nodes, text and state are real, nothing is drawn). Gold, hire fees, names and the district income table are MOCK except where the owner stated them (Headquarters 80, wages 20 + 5 per level past 1, default 40, Docks 30). The expected district income is typed into the script from the sentence "Final monthly gold of every district of the shipped map" in section-types-and-yields.md, not read from the game's data files.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_flow.gd"        # MC-01..MC-07 (about 90 s)
godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_level_wage.gd"  # MC-03b
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| MC-01 | First month end over many starting districts: gold change = Headquarters 80 + district income - wages (REQ-053, REQ-054, section-types-and-yields.md table) | New Game with seeds 0..39 (21 different start districts) | Read gold, status wages and the Guild rows' levels; run 31 days; read the month-end card and gold | One card titled `January 1312`; status wages = sum of 20 + 5 x (level - 1) over the Guild rows; the card's paid amount equals it; `Headquarters: +80 gold`; the start district's income line equals the document's value (none when 0); gold after = before + 80 + income - wages | As expected for all 40 seeds | Passed |
| MC-02 | No month end at the start or inside a month; exactly one on the first of the next month (monthly-cycle.md "When a month ends") | New Game, seed with a 5-gold district | Check cards at the start; advance one day at a time to 31 January; then one more day | 0 cards and unchanged gold on every day up to 31 January; on 1 February one card and the gold changes | As expected | Passed |
| MC-03 | A level-up raises the wage (REQ-054), shown on the status bar, paid at the next month end | New Game, 100,000 gold | DEBUG success button on the first character twice more (level 2, then 3); read levels, status wages; run 31 days | Levels 2 then 3; status wages +10 after the status bar refreshes; the card pays the new total; gold = before + 80 + income - total | As expected (see Observations for the refresh) | Passed |
| MC-03b | The same through a real mission: the bracket rises as soon as the result is in | Legacy MOCK start (Doran level 2), 100,000 gold | Forced success of a Pickpocket twice; read Doran's level, the status bar bracket and the Guild header; run to the next month end | After the first success no level change; after the second Doran is level 3 and the bracket and the Guild header read 150 (145 + 5); the card pays 150 | As expected (`monthly_cycle_level_wage.gd`, run 3 times) | Passed |
| MC-04 | A full year: one card per calendar month in order; December ends on 1 January 1313 | New Game, 100,000 gold, no missions | Advance 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 days, reading and dismissing the card after each | Cards `January 1312` .. `December 1312`, one each, in order; date `1 January 1313` | As expected | Passed |
| MC-05 | A long clock delta never skips or doubles a month end (game-clock.md "Clamp") | New Game, 100,000 gold | One 59 s tick at 1x | Date moves one day (2 January), no card, gold unchanged | As expected. Two month ends in one jump cannot be reached in the app; they are Core xUnit only (`GuildStateTests`) | Passed |
| MC-06 | The drop boundary with level wages: income counts before wages | New Game, two hires, first character at level 3 (wages 130, not a multiple of 20) | Set gold = wages - 80 - district income; run 31 days. Repeat with one gold less | Exact gold: nobody dropped, 0 gold left. One less: somebody dropped, gold >= 0 (REQ-018, order in monthly-cycle.md) | Exact: 0 dropped, gold 0. One less: 1 dropped, gold 19 | Passed |
| MC-07 | The hire list is regenerated each month, reproducible for a seed, never offers a rostered name | New Game, seed with a non-Slums start | Read the Hires list at the start, after 1 February and after 1 March; repeat with the same seed | Three CITY candidates each time; the three lists differ; the second run gives identical lists; no later candidate has a rostered name | As expected | Passed |
| MC-08 | A district with no control reward (Commons, Park) earns the default gold (REQ-056; 40 when first tested, 20 since 2026-12-31) | A seed that starts in Commons (seed 10) | Part of the MC-01 sweep | Income line `Commons: +20 gold` and gold change + 20 | As expected (inside MC-01) | Passed |
| MC-09 | Look of the month-end card on a phone, wrapping, touch | Phone or emulator | n/a | Readable, nothing clipped | Not executed: no device, emulator or renderer on this host. iOS impossible here | Not executed, blocked by environment |
| MC-11 | The Traveller's Hearth grants intel in a random district (REQ-058, owner 2026-12-31, added by the implementer of that card, not by the tester) | A seed that starts in the Traveller's Hearth (seed 30) | Run 31 days, read the month-end card | Lines `Traveller's Hearth: +1 intel in <district>` and `Traveller's Hearth: +15 gold` | As expected, `tests/integration/monthly_cycle_flow.gd` (seed 30: `+1 intel in Warehouse`), headless only | Passed 2026-12-31 (implementer run) |
| MC-10 | Warning before month end; income or upkeep of holdings other than the Headquarters | n/a | n/a | Not specified (monthly-cycle.md "Not built") | No rule to test | Not executed (spec undefined) |

Already covered elsewhere and not repeated: Docks 30 and Slums recruits ([section-types-and-yields.md](section-types-and-yields.md)), the card's dropped rows with portraits and the empty roster ([guild-finances.md](guild-finances.md)), the Core rules including two month ends in one call (xUnit).

## Observations (not defects)

- After the DEBUG success buttons on the Guild screen the status bar bracket keeps the old wages until the next change of the gold (the bracket refreshes on `MissionPlay.Changed`, which the DEBUG buttons do not raise). The real path (a mission result) refreshes at once (MC-03b). DEBUG controls are marked for removal, so this is not filed.
- A New Game's roster is random, so character names and skills differ per seed; the scripts read levels from the Guild rows and never hard-code a character.

## Findings

None.

## Existing tests re-run (same commit plus the two new scripts)

All 29 other `tests/integration/*.gd` scripts exit 0 with no FAIL (`rivals_performance.gd` is a measurement and `year_stall_repro.gd` a skipped known failure, both left out); `dotnet test`: 1064 passed, 0 failed, 0 skipped.

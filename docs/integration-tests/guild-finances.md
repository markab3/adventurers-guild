# Integration tests: Guild Finances (gold in the UI)

Feature spec: [`guild-finances.md`](../features/guild-finances.md) (UI section), with [`monthly-cycle.md`](../features/monthly-cycle.md) and [`guild-roster.md`](../features/guild-roster.md). Owner statement (2026-12-29) is recorded verbatim in those files. The Core rules (boundaries, drops, mission interaction) are covered by xUnit (`GuildStateTests.cs`, GR-22); this pass checks that the UI shows and uses them.

**Spec basis:** the gold is an actual value; hiring decreases it; at month end the wages are deducted; when gold cannot pay everyone random characters are dropped until it can (owner). Everything else (card wording, disabled Hire text, queueing, empty-roster text, `(-0)`, no pause) is **chosen, owner may change**. Gold, fees, wages, names and the two seeds (`MockData.MonthEndSeed`, `MockData.MissionSeed`) are MOCK, so the script compares what one part of the UI reports with another (card vs status bar vs Guild header vs Hires header) and never a hard-coded random roll.

**Tested:** branch `aggoldui` on `hermes` at `b59a03c` plus this card, 2026-12-29, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Run by the implementer.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/gold_ui.gd"   # GU-01..GU-11
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

The script uses the DEBUG set-gold control on the Hires screen (debug builds only, marked for removal) to reach the poor paths.

## Cases

| ID | Purpose | Steps | Expected | Observed | Status |
|---|---|---|---|---|---|
| GU-01 | Status bar shows real gold and wages due | Fresh app; read status bar and Guild header | `GOLD 1,240`, `(-380)` equal to the header total, 6 agents | As expected | Passed |
| GU-02 | Hires header shows the gold; Hire enabled when affordable | Open Hires | `Your gold: 1,240`, 4 rows, all Hire buttons enabled | As expected | Passed |
| GU-03 | Hire (real tap): candidate leaves the list, gold drops by the fee, wages rise by the wage | Tap Hire on the first candidate | 3 rows left, name gone; status gold and Hires header = 1,240 - fee; status wages = 380 + wage | Odo Flint, fee 122: gold 1118, wages 421 | Passed |
| GU-04 | Guild screen consistent after the hire | Open Guild | Hired name listed; `7 agents, 421 gold per month`; equals the status bar bracket | As expected | Passed |
| GU-05 | Too poor: Hire greyed with the reason over it; DEBUG control sets the gold | Set gold 50 through the DEBUG control | Every row: Hire disabled, `Not enough gold (need <fee>)`; Hires header and status bar show 50 | 3 rows greyed (cheapest fee 63) | Passed |
| GU-06 | A refused hire changes nothing | Emit `pressed` on a greyed Hire | 3 candidates, gold 50, wages unchanged | As expected | Passed |
| GU-07 | Boundary: gold equal to the fee allows the hire | Set gold to fee - 1, then fee | Greyed with reason at 62; enabled, no reason, at 63 | As expected | Passed |
| GU-08 | Month end, enough gold: wages deducted, one card, nobody dropped | Gold 5,000, run 31 days to 1 February | Card `Wages paid for January 1312: 421`; before 5,000, after 4,579 = status bar; no dropped rows; Dismiss works | As expected | Passed |
| GU-09 | A month-end card waits behind a showing mission result card | Same run; Sela's Burglary also finished | While the mission card shows: 0 month cards, 1 queued; after dismissing it the month card appears | 1 mission card showing, 1 queued, then shown | Passed |
| GU-10 | Month end, gold too low: random characters dropped, card lists each with portrait | Gold 150, run 28 days to 1 March | Card lists each dropped name (`left the guild: wages could not be paid`) with a portrait; those names are gone from the Guild list; roster count matches; paid <= 150; before 150, after = status gold; Guild header and status wages = wages paid | 5 dropped (7 to 2 agents), paid 125, gold 25 | Passed |
| GU-11 | Everyone dropped: empty roster stated plainly, zero everywhere | Gold 0, run 31 days to 1 April | `The guild has no characters left.`; `Wages paid for March 1312: 0`; status `GOLD 0 (-0)`; Guild `0 agents, 0 gold per month`, no rows | As expected | Passed |
| GU-12 | Look and fit on a phone (390 and 360 px wide): card height over the map, portrait rows, wrapped text, bracket fit, DEBUG control keyboard | Phone or emulator | Readable, nothing clipped | Not executed: no device, emulator or renderer on this host. iOS impossible here | Not executed, blocked by environment |

Existing scripts re-run: all 15 `tests/integration/*.gd` exit 0. `mission_play.gd`'s `dismiss_all` helper was extended to also dismiss month-end cards, because that script plays past 1 February and the new card covers the action pane (expected behaviour change, no assertion was loosened). `dotnet test`: 272 passed.

## District rewards at month end (2026-12-29, run by implementer)

Script `tests/integration/district_rewards.gd` (DEBUG panel "new game with seed": seed 119 starts in the Slums, seed 62 in the Docks; default settings). Result: passed.

| ID | Case | Expected | Actual | Result |
|---|---|---|---|---|
| DR-01/02 | 30 days, then the 31st | No month-end card before 1 February; one card on 1 February | As expected | Passed |
| DR-03/04 | Slums start | Card has `Slums: 2 extra recruits available`, no Docks line; gold = start gold minus wages | Lines: wages 218, gold 1,240 to 1,022, Slums line | Passed |
| DR-05 | Slums start, Hires screen after month end | 5 candidates: 3 tagged CITY, 2 tagged SLUMS | As expected | Passed |
| DR-06 | Docks start | Card has `Docks: +30 gold`, no Slums line; gold = start + 30 - wages; Hires has 3 candidates | Wages 223, gold 1,240 to 1,047 | Passed |

Not executed: phone look of the extra card lines, touch, device (no device or emulator on this host); iOS impossible here.

## Not executed

- The release export has no DEBUG control; only a debug build was exported and it was not run on a device.
- Whether the game should pause while the card shows, the wording, the card position and the owner's choice of what happens at zero characters: owner has not decided (open-questions item 1h).

## Findings

None. Observations (not defects): the Hires header no longer carries "Refreshes next month" (moved to the footnote) because the gold took its place; the month-end card is also shown when the player is on the Map (it floats over the action pane like mission cards).

## Update 2026-12-30: Headquarters income and wages by level (implementer)

Owner statement: "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1." Core rules are in `tests/AdventurersGuild.Core.Tests/EconomyTests.cs` (xUnit); the UI checks changed in these headless scripts, all run on the branch `agecon1`:

| Script | Check | Expected | Result |
|---|---|---|---|
| `gold_ui.gd` GU-02 | Every Hires candidate costs `20g/month` | All four rows end with `20g/month` | Passed |
| `gold_ui.gd` GU-08 | Month end with plenty of gold | One card with a `Headquarters: +80 gold` line; before + 80 - wages = after | Passed |
| `gold_ui.gd` GU-10 | Gold 50 (+80 Headquarters, below the wages due) | Random characters dropped, before + 80 - paid = after | Passed |
| `gold_ui.gd` GU-11 | Headquarters lost (DEBUG), gold 0 | Everyone dropped, empty-roster line | Passed |
| `district_rewards.gd` DR-04/06 | Slums and Docks seeds | gold = before + (30 for the Docks) + 80 - wages | Passed |
| `district_rewards_flow.gd` SY-01..SY-07 | 60 seeds and the edge cases | The card has the Headquarters line; the 80 is credited before wages (edge cases use two extra hires so the wages exceed the credit) | Passed |
| `lose_condition.gd`, `rivals_flow.gd` RV-12 | A lone character dropped at month end | Needs the Headquarters gone (DEBUG `DebugLoseHeadquarters`); popover after the card | Passed |
| `lists_screens.gd` LS-02, `main_ui_layout.gd` MUI-10 | Mira's wage, status bar bracket | `30g/mo`, `(-140)` | Passed |

Not executed: any run on a device or emulator (none on this host); iOS impossible here.

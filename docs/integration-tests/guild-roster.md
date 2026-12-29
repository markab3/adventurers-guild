# Integration tests: Guild Roster and Guild Assets (list screens)

Feature specs: [`guild-roster.md`](../features/guild-roster.md) and [`guild-assets.md`](../features/guild-assets.md) (both Draft), plus the owner screen statements in [`main-ui.md`](../features/main-ui.md). Grouped in one pass because the owner's three list screens (Guild, Hires, Holdings) share one UI and one MOCK state. Per-screen layout checks (LS-01..LS-08) already exist in `tests/integration/lists_screens.gd` and are recorded in [`main-ui.md`](main-ui.md) MUI-15; this pass adds the player flows across them.

**Spec basis (the only defined behaviour, all owner statements):**
1. A screen lists all your characters (a list only; no detail view).
2. A screen lists available hires: changes every month, base is 3 randomized candidates, possibly more from areas under your control.
3. A screen lists holdings (buildings) with drill down into storehouses for inventory.
4. REQ-001: a character with Pickpocketing 1+ (chosen: Thievery 1+, see missions.md) can take the Pickpocket mission (used for the cross-feature checks GR-08 and GR-09).

Not defined (open questions in the feature files, **not tested**): roster cap and starting roster, how recruitment works, removal/death/departure, the monthly refresh itself, fee payment, how many extras an area gives, other building types, storehouse capacity, items, HQ upgrades. All names, stats, wages, fees, items and slot counts are MOCK and only checked for consistency, never as rules. The monthly refresh and fee payment are not built, so there is nothing to test for them.

**Tested:** `hermes` at `2de17a2` plus this PR's script, 2026-12-28, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/guild_roster_flow.gd"   # GR-01..GR-10 (this pass)
godot --headless --path game --script "$PWD/tests/integration/lists_screens.gd"       # LS-01..LS-08 (earlier card)
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| GR-01 | Starting roster is listed with a total | Fresh app, MOCK state | Open Guild tab; read rows and header | 6 character rows (owner: list of all characters); header counts them | 6 rows; header `6 agents, 380 gold per month` | Passed |
| GR-02 | Hires offers 3 base candidates plus extras, all different people | Fresh app | Open Hires tab; read candidates | 3 base + MOCK extras (owner statement); names distinct | 4 candidates (3 City + 1 Slums), 4 distinct names | Passed |
| GR-03 | Candidates are stable within the month | GR-02 | Leave Hires, return | Same candidates (not regenerated) | Same 4 names in the same order | Passed |
| GR-04 | Double press on Hire adds one character only | GR-03 | Emit the Hire button's pressed signal twice in one frame | One candidate removed, roster 7, name listed once | 3 candidates left; roster 7; name once | Passed |
| GR-05 | Hiring everyone leaves an empty state | GR-04 | Tap Hire on every remaining row | No rows; message that no candidates are left | No rows; `No candidates left this month.` | Passed |
| GR-06 | Hired characters reach the roster with the data shown on Hires | GR-05 | Open Guild; compare each hire's stats, skills and wage with its Hires row | 10 rows; stats, skills, wage equal | 10 rows; all 4 hires match | Passed |
| GR-07 | Guild header total follows the roster | GR-06 | Read header | `10 agents, <380 + the 4 hire wages> gold per month` | `10 agents, 594 gold per month` (expected 594) | Passed |
| GR-08 | A hired character is a real roster member in the mission dialog (REQ-001) | GR-06 | Map, select Market Square, tap Pickpocket; read each hire's row | 10 rows; hire selectable; its Thievery level shows in the row only when 1+ (updated 2026-12-28: playable missions) | 10 rows; Marla Crane (3) eligible; the three with 0 greyed with that reason | Passed |
| GR-09 | A hire started on a mission shows as Busy in the Guild list | GR-08 | Start Pickpocket with a hire; open Guild | Status `Busy: Pickpocket in Market Square`; roster still 10 | As expected | Passed |
| GR-10 | Holdings drill down: HQ is inert, each storehouse shows its own inventory | Fresh state | Holdings; tap HQ; open Warehouse Row; Back; open Slums | HQ opens nothing; Warehouse Row 2 items, `3 of 40 slots used` (MOCK); Slums 6 items | As expected | Passed |
| GR-11 | Existing per-screen checks still pass | n/a | Run `lists_screens.gd` | All pass | `RESULT: PASS (0 failures)` | Passed |
| GR-12 | Core hire generator rules (seed repeatable, always 3 base, extras, ranges, bad input) | n/a | `dotnet test` | All pass | 54 passed, 0 failed, 0 skipped (whole Core suite, includes `HireGeneratorTests`) | Passed |
| GR-17 | Roster portraits are valid and distinct (owner, 2026-12-28: random portrait per character; no-repeat rule chosen) | Fresh app | Run `lists_screens.gd` (LS-09): read `PortraitId` of the 6 Guild rows and load each texture | Ids 1..54, all textures load, 6 different | Ids 2, 46, 54, 33, 1, 5 (MOCK seed 2813), all load, all different | Passed (headless, nothing drawn) |
| GR-18 | Hire cards show portraits that differ from the roster and each other; hiring keeps the portrait | GR-17 | `lists_screens.gd` LS-10, LS-04: read the 4 hire portraits, hire the first, read its Guild row | Valid ids, none in the roster, all different; same id after hiring | Ids 29, 38, 39, 51; hired id 29 unchanged in the Guild list | Passed (headless) |
| GR-19 | Names are random per character, not fixed | n/a | LS-02, MD-04 now require a non-empty name; the old fixed `Mira Quickfingers` check was removed because the MOCK roster names are generated (Core xUnit `CharacterGeneratorTests` covers determinism, uniqueness, exhaustion and range) | Names come from the MOCK lists | As expected | Passed |
| GR-20 | The portrait looks right (square frame, gold border, scaling quality) on a phone | Phone or emulator | Open Guild, Hires, mission dialog | Readable portraits | Not executed: no device, emulator or renderer on this host. iOS impossible here | Not executed, blocked by environment |
| GR-13 | Monthly refresh gives a new set of candidates | A month cycle | Advance the month | New candidates | Not executed: no month cycle exists (`MockData.HireSeed` is fixed); behaviour undefined beyond "changes every month" | Not executed (feature not built) |
| GR-14 | More candidates from controlled areas | Real control state | Gain control of a slum | Extra candidates | Not executed: extras are a hard-coded MOCK parameter, no control model; amount undefined by owner | Not executed (feature not built, spec TBD) |
| GR-15 | Roster cap; departure other than month-end dropping (fee payment on hire is now GR-21) | n/a | n/a | Undefined by the owner | Not executed: spec undefined (open questions) | Not executed (spec undefined) |
| GR-16 | Touch scrolling, tap targets, look, text fit on a phone | Phone or emulator | Use the three screens | Usable | Not executed: no device, emulator or renderer on this host. iOS impossible here | Not executed, blocked by environment |
| GR-21 | Hiring deducts the fee exactly once from the guild gold and the wages total follows the roster (REQ-015, REQ-016; guild finances card, 2026-12-29) | Fresh app, all 4 candidates hired through GR-04 and GR-05 | Read the fee of each candidate on the Hires screen before hiring; after hiring everyone read the status bar `GoldLabel` and `WagesLabel` | `GOLD 1,240 - sum of fees`; `(-<380 + sum of hire wages>)` | `GOLD 897` after fees 343; `(-581)` | Passed |
| GR-22 | Month-end pay, random drops, hire refusal with shortfall, mission interaction (Core logic) | n/a | `dotnet test` (`GuildStateTests.cs`: `GuildStateTests`, `MonthEndTests`) | Boundary detection 31 Jan, 28 Feb, 31 Dec 1312; fires once for a multi-day tick; two month ends in one jump in order; none at game start; enough gold pays all; short gold drops random characters until affordable, deterministic per seed, gold >= 0 and equal to before minus the remaining total; roster can empty; drop on an active mission (continues or cancelled with no reward) | 267 passed, 0 failed (whole Core suite) | Passed |
| GR-23 | Month-end result card, disabled Hire with "Not enough gold (need N)", live status bar after a month end | A running game past a month boundary | Play past 31 January | Result shown | Built and tested headless 2026-12-29: see [guild-finances.md](guild-finances.md) GU-01..GU-11 (`tests/integration/gold_ui.gd`). Phone look not executed | Passed (headless) |

Reproducibility: `guild_roster_flow.gd` ran three times with identical results (0 failures each). Other scripts re-run on the same commit and passed: `missions_reqs.gd`, `mission_dialog.gd`, `main_ui_layout.gd`, `map_select.gd`, `city_map_sections.gd`.

Note: the script reads names, stats, skills and wages from the screens at run time and compares them across screens, so it does not depend on the MOCK seed values. It does assume the current MOCK counts (6 starting agents, 4 candidates, 3 buildings, the Warehouse Row and Slums inventory sizes) and will need updating if that MOCK data changes.

| PR-01..PR-04 | MOCK roster and hired recruits hold only legal skills (owner stat rules); recruits have one level 1 skill | Fresh app, hire everyone | Run `tests/integration/progression_mock_data.gd`: read stats and skill chips of all 10 characters, compare with `skills.json` | Every skill is one of the 24, at a level the stat allows (10/13/16); each hired recruit has exactly one skill at level 1 | `RESULT: PASS (0 failures)` | Passed (headless; added by the progression logic card, run by the implementer) |

Note (progression logic card): GR-08 above was recorded with the earlier MOCK skills; hires now hold one random skill, `MockData.HireSeed` changed from 2612 to 2610 so that one hire has Thievery, and `guild_roster_flow.gd` was re-run and passed with Thievery in place of Pickpocketing.

## Findings

None. Observations (not defects, no spec to judge against): since 2026-12-29 hiring deducts the fee from the guild gold (GR-21); the Hires footnote says `Refreshes next month` but no refresh exists.

## Update (2026-12-29, random New Game card)

GR-10 (holdings with storehouse drill down) no longer applies: the MOCK storehouses and inventories are removed and Holdings shows only the Headquarters. `guild_roster_flow.gd` GR-10 and `lists_screens.gd` LS-05 and LS-06 now check the single Headquarters holding; LS-07 (Back from an inventory) was removed. See [new-game.md](new-game.md).

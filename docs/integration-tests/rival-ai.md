# Integration test record: rival-ai

Feature: [rival-ai.md](../features/rival-ai.md) (REQ-041 to REQ-044). Run by the implementers of the cards "Computer player" and "Rival debug view, month-end income card and simulation check" on 2026-12-30, not by the `lexmechanic` tester; a tester pass is still open.

**Status: covered by Core xUnit tests, the simulation tool and two headless Godot scripts. No findings.**

## Card "Rival debug view" (2026-12-30)

New script `tests/integration/rivals_flow.gd` (RV-01 to RV-14), run from the repo root with `godot --headless --path game --script "$PWD/tests/integration/rivals_flow.gd"` after `godot --headless --path game --import`. It uses the real flow (title, New Game settings screen with 1, 3 or 5 rivals, Start) and time through `Main.AdvanceClock`. Result: **23 PASS, 0 FAIL, 0 `ERROR` lines in the output** (the output is grepped for `SCRIPT ERROR` and `ERROR`, which Godot prints for any exception in game code; the 200 day run and all others finish without any).

| Case | What it checks |
|---|---|
| RV-01 | A 3 rival game: the DEBUG panel lists each rival with goal, gold 10,000, 4 characters, 1 district held, 0 missions |
| RV-02 | After one day every rival runs missions and all 4 characters are Busy |
| RV-03 | The rivals toggle exists and is ON by default; the fast-forward button and days box exist |
| RV-04 | About 1,800 UI texts (Label, Button, LineEdit, RichTextLabel, OptionButton items, every tooltip) of the map with three districts open and all four screens contain no goal name and no "goal"; the DEBUG panel does contain them (6 hits), so the scan is not blind |
| RV-05 | **200 days at 2x (top speed) with 3 rivals**: date exactly 200 days later, game not over, rivals still have characters and running missions |
| RV-06 | The same text scan after 200 days, with month-end cards showing and queued |
| RV-07 | The month-end card lists the district income line and its minimum width fits a 360 px phone |
| RV-08 | Rivals off for 40 days: no rival has a mission left; on again: they run missions the next day |
| RV-09 | Fast-forward 30 days: clock at speed 2 while running, date moved exactly 30 days over a few frames, the paused speed restored. With 12 extra districts the card shows 13 district lines in a 96 px scroll box with content to scroll |
| RV-10 | A rival takes a neutral district after the snapshot: the map still shows the old "Neutral" until the next game day, then "Rival" |
| RV-11 | A rival takes the player's headquarters district: drawn Unknown at once without intel, the panel shows the unknown note, the star stays; with intel 1 it shows Rival |
| RV-12 | The player can still lose characters: one character, no gold, month end: month-end card first, then the popover with the exact text; the DEBUG list still works |
| RV-13 | New Game with 1 rival and with 5 rivals works (4 characters, 1 district each) and 120 days run |
| RV-14 | The title scene opens afterwards |

`tests/integration/rivals_performance.gd` (not pass/fail beyond sanity) measures cost; numbers are in [rival-ai.md](../features/rival-ai.md) "Cost of the planner and the frame budget". They are headless, dummy renderer, this host only: **not device numbers**.

Unit tests: `dotnet test AdventurersGuildCore.sln`: **826 passed, 0 failed** (18 new in `RivalViewTests.cs`: snapshots diverge from the true holder for seeds 1 to 5, the daily refresh keeps an intel district at age 0, the player's lost district shows Unknown or the new holder at once, the snapshot records the truth at the next refresh, the visible model has no goal or mission, rivals off start nothing and running missions finish, spread planning equals planning in the clock event over 364 days for 1 to 5 rivals with one plan per frame, a second day arriving before the pump drains the first, cost counters).

Simulation: `dotnet run --project tools/RivalSim -- --seeds 1,2,3,4,5 --days 365 --enemies 3` (table in [rival-ai.md](../features/rival-ai.md)) and `--enemies 5 --timing`: no eliminated rival, 0 refused starts.

Regression: all other 24 headless scripts in `tests/integration/` re-run: 0 failures, 0 `ERROR` lines (`custom_maps.gd` found a real bug of this card's first draft, a map redraw against the wrong city when a New Game switches maps; fixed in `MapScreen.cs`, no test changed).

Debug APK: `godot --headless --path game --export-debug Android` completed ("Signing debug APK", "Verifying APK", end), `apksigner verify` passes (v1, v2, v3); 109,841,121 bytes, sha256 `889b7d06b00d48f9a8fd0ef9c1a3134b6f05e4cc4a5d1d089538d447ad8616ae`; copied to `~/.hermes/kanban/artifacts/adventurers-guild-debug.apk` and `~/.hermes/kanban/artifacts/ag-share/adventurers-guild-debug.apk`. It was never installed or run on a device.

## Card "Computer player" (2026-12-30)

- `dotnet test AdventurersGuildCore.sln`: 808 passed, 0 failed (28 new in `RivalPlannerTests.cs`, among them 200 seeds x 365 days with 1 to 5 rivals, same seed same history over 365 days, rivals busy every day for a year, the player's territory taken, elimination).
- `dotnet run --project tools/RivalSim -- --seeds 1,2,3,4,5,6,7,8 --days 365` (and `--days 90`, `--enemies 5`): rivals act every day, nobody is eliminated, no refused starts, the player's headquarters never taken.
- Headless scripts re-run with the planner wired into `MissionPlay.Begin`: `mission_play`, `game_clock`, `lose_condition`, `new_game`, `district_rewards_flow`, `mission_rules_ui`, `title_time_controls`; all exit 0 with every case PASS.
- `dotnet build game`: 0 warnings, 0 errors.

## Not executed (blocked by environment)

A real game on a phone or emulator: touch, how the DEBUG panel and the month-end scroll box look and feel, real frame times, the Android `user://` behaviour. iOS: impossible on this host.

## Card "Aggressive rivals: wages, infamy, limited knowledge, Domination strategy" (card 3 of 4, 2026-12-30)

Owner statements this card implements, verbatim: "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". Feature text: [rival-ai.md](../features/rival-ai.md) "Built: aggressive rivals". Run by the implementer, not the `lexmechanic` tester.

New Core xUnit file `tests/AdventurersGuild.Core.Tests/RivalAggressionTests.cs` (wages and drops, determinism, elimination of a rival that drops everyone, recovery by hiring, the `rivalsHire` flag, hiring caps, skill preference, candidate counts, rivals-off freeze, infamy over whole games, knowledge: no target without intel, nothing started on an unknown district across 12 games, snapshot staleness, own territory always known, Gather Intel raising only the acting guild's intel, Domination explores then attacks a holding at a fixed seed, weakest guild, a rival eliminating a rival with the world continuing, Call in Hit, skipping uncoverable missions, 20 seeds with 1, 3 and 5 rivals reporting how long the player survives, 200 seeds x 730 days with no exception and no refused start and the world invariants checked daily, world hash determinism, every game ends with a winner or day 730 with the distribution printed). Changed existing tests (spec changed): rival failures now add infamy; the goal distribution tests use `rivalGoalAssignment: Random`; the Income-strategy planner fixtures give the rivals intel 5 everywhere (they used to know the map); `EveryGoal_PlaysTheIncomeStrategy_ForNow` became "only Domination plays Domination". Result: all Core tests pass (`dotnet test tests/AdventurersGuild.Core.Tests`). `tests/integration/mission_play.gd` now switches the rivals off with the DEBUG toggle (MOCK Domination rivals would otherwise end the 400-day script's game); 28 PASS, 0 FAIL. Other headless scripts: see the PR. Not run on a device. Findings: none open; the simulation report and tuning are in the feature doc.

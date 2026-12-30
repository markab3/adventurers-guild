# Integration test record: rival-ai

Feature: [rival-ai.md](../features/rival-ai.md) (REQ-041 to REQ-044). Run by the implementer of card "Computer player" on 2026-12-30, not by the `lexmechanic` tester; a tester pass is still open.

**Status: the computer player has no UI, so it is covered by Core xUnit tests and the simulation tool, plus a regression run of the existing headless scripts. No findings.**

## What ran

- `dotnet test AdventurersGuildCore.sln`: 808 passed, 0 failed (28 new in `RivalPlannerTests.cs`, among them 200 seeds x 365 days with 1 to 5 rivals, same seed same history over 365 days, rivals busy every day for a year, the player's territory taken, elimination).
- `dotnet run --project tools/RivalSim -- --seeds 1,2,3,4,5,6,7,8 --days 365` (and `--days 90`, `--enemies 5`): rivals act every day, nobody is eliminated, no refused starts, the player's headquarters never taken. Results are in the pull request and summarised in [rival-ai.md](../features/rival-ai.md).
- Headless scripts re-run with the planner wired into `MissionPlay.Begin` (`godot --headless --path game --script "$PWD/tests/integration/<name>.gd"`): `mission_play`, `game_clock`, `lose_condition`, `new_game`, `district_rewards_flow`, `mission_rules_ui`, `title_time_controls`; all exit 0 with every case PASS.
- `dotnet build game`: 0 warnings, 0 errors.

## Not executed (blocked by environment)

A real game on a phone or emulator with rivals taking control over many minutes; the map and action pane do not show rival control changes yet (they follow the start territory), so there is no visible rival effect to test in the UI. iOS: impossible on this host.

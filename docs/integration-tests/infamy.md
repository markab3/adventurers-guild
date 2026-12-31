# Integration tests: infamy

Feature: [infamy.md](../features/infamy.md). Requirements: REQ-005 (scale and effects: effects TBD), REQ-039 (failures raise infamy), REQ-040 (cap 10). Pass 2026-12-31 #1, on `hermes` at `3f16c5c`.

Script: `tests/integration/infamy_flow.gd` (IN-01..IN-08, 23 checks), run headless against the real main scene with the real Core logic. Long-game regression for finding F-1 (closed): `tests/integration/year_stall_repro.gd` (IN-05, IN-06, IN-09) and the 5 year soak `tests/integration/long_soak.gd`.

Why this feature: it was the only feature with owner-stated, built behaviour and no integration record of its own (REQ-039 and REQ-040 were built on 2026-12-30; `mission_rules_ui.gd` MR-16/MR-17 only check a single failure from 0). No earlier finding was open, so no covered feature was revisited.

## Run

```bash
godot --headless --path game --import   # once per worktree
godot --headless --path game --script "$PWD/tests/integration/infamy_flow.gd"
godot --headless --path game --script "$PWD/tests/integration/year_stall_repro.gd"   # F-1 regression (closed)
godot --headless --path game --script "$PWD/tests/integration/long_soak.gd"           # 5 years, 3 rivals, 10 seeds (about 75 s)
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
| IN-09 | Infamy persists over a long game: twelve Heists in a row (360 days) | Legacy start, gold 5000 | `year_stall_repro.gd` | Each mission resolves with a card; infamy reaches 10 and stays | Missions 1 to 9 resolved and mission 10 never did (finding F-1); after the fix all twelve resolve and infamy reaches and stays at 10 | **Passed** after the F-1 fix (failed before) |
| IN-10 | What infamy does at any value (harder missions, authorities) | | | REQ-005: effects TBD | Spec undefined | Not executed (spec undefined) |
| IN-11 | Rival infamy is never shown to the player; the DEBUG panel shows it | | | infamy.md | Covered by unit tests (`RivalAggressionTests`, `MissionResolutionTests`) and `rivals_flow.gd` RV-xx; no new case | Not re-executed |
| IN-12 | Look of the ten pips on a phone, touch | Phone | | | No device, emulator or renderer on this host. iOS impossible | Not executed, blocked by environment |

## Finding F-1: the world stops after about 13 game months while the date keeps advancing (CLOSED)

- **Expected:** time passing resolves missions, pays the month end and lets rival missions finish, for as long as the guild stands (REQ-018, REQ-027, the clock rules in game-clock.md; no spec ends the game at a date).
- **Actual (before the fix):** in the run of `year_stall_repro.gd` the 10th Heist of a series (started 15 February 1313, due 17 March 1313) never resolved. For the next 90 game days the date advanced, but the gold stayed constant at 5,065, the Events log stopped at "17 February 1313: The Silver Serpents killed Sabine Thorn in Slums", and the DEBUG rival panel still listed rival missions "until 17 February 1313". No error was printed. Deterministic.
- **Root cause (found with evidence):** not an exception, not a modified collection, not an unsubscribing handler. The legacy MOCK start (a scene run without New Game: tests and the editor) paired the live guild (`MockData.Guild`, six MOCK characters: the guild the screens, the mission runner and the month end use) with a generated world whose own player guild (four other generated characters, never shown) was the one the rivals attacked. On 17 February 1313 a rival Call in Hit killed the last of those four ("Sabine Thorn"). `WorldState` then judged the player eliminated (NoCharacters) and `GameState` ended the game: `WorldState.IsOver` became true, so `MissionRunner.Advance`, the rival planner and `MonthEnd` all return at once. But the played guild still had its six characters, so `GuildState.Dissolved` never fired, `Main` showed no game over popover and left the clock running: the date advanced while nothing else did. The real New Game is not affected by this mismatch: there the played guild IS the world's player guild (`MockData.StartGenerated`); the soak below, run on real New Games, found no stall.
- **How it was proved:** temporary probes (removed again) in the failing headless run. One printed `MissionRunner.Advance`'s state each day: `over=False` up to 17 February 1313 and `over=True` from the settle of that day's mission result on, with `active=1 due=1` from 17 March. One in `GameState.End` printed `Lost cause=NoCharacters standing=Silver Serpents,Iron Syndicate` with the stack `MissionRunner.Resolve -> WorldState.SettleScope.Dispose -> Settle -> GameState.Evaluate`, while `Guild.IsDissolved` was false. A wrapper that ran every `DayAdvanced` handler in its own try/catch printed no exception during the whole run. The Core test `WorldStallTests.WhenTheWorldsPlayerGuildIsNotTheGuildPlayedWith_ItsLossStopsTheWorldButNotThePlayedGuild` reproduces the mismatch without Godot.
- **Fix:** the legacy start now builds the world around the live guild (`NewGameGenerator.Generate(GuildState playerGuild)`, `MockData.GenerateWorld(seed, guild)`, used by `MissionPlay.Begin`). Every rival, territory and hire of the seed is unchanged (tested). The six MOCK characters now start in the Headquarters district like any guild's characters (before, they had no location until sent on a mission), and rivals can now kill them, which is what the screens always said ("killed Sabine Thorn").
- **Loud handler failures (added with the fix):** `GameClock` runs each `DayAdvanced` handler on its own, so one failing handler cannot stop the others; a failure is counted (`HandlerFailures`), kept with its stack (`LastHandlerFailure`) and raised as `HandlerFailed`. `Main` writes it to the Godot output (`GD.PrintErr` and `GD.PushError`) and the DEBUG rivals panel shows "Day handler errors: N" with the last error. Nothing is swallowed (without a listener the failure goes to stderr). The Godot output path and the panel line are built and compiled but no handler has failed in any run, so they were not seen firing in the engine; the Core behaviour is unit tested.
- **Regression tests:** Core `WorldStallTests` (7 tests: the cause characterised, the fix, a failing handler reported without stopping the others, a 5 year 5 seed Core soak with zero handler failures); `year_stall_repro.gd` un-skipped (its IN-06 now reads the new scene as `infamy_flow.gd` does); `long_soak.gd`.
- **Soak (`long_soak.gd`, SOAK-01..SOAK-05):** a real New Game per seed 1..10 with 3 rivals, 5 game years (1826 days) at maximum speed in the main scene; the player runs Gather Intel in the Headquarters district every 10 days and dismisses the cards. Asserted per seed: the date advanced on every tick to the last day or to a real game over, the planner handled every day, month-end cards and gold changes kept coming, the player's missions resolved with cards, the rivals kept starting missions, the world is never over while the scene does not know it, and day handler exceptions logged = 0. Results in [COVERAGE.md](COVERAGE.md).

Debug APK (F-1 fix): `godot --headless --path game --export-debug Android` completed ("Signing debug APK", "Verifying APK", end), `apksigner verify` passes (v1, v2, v3); 109,992,839 bytes, sha256 `eace9ea8ac0e89db1842d4676d1b433616df1abc23db649aca101c87c484ea51`; copied to `~/.hermes/kanban/artifacts/adventurers-guild-debug.apk` and `~/.hermes/kanban/artifacts/ag-share/adventurers-guild-debug.apk` (same sha256). It was never installed or run on a device.

## Not executed

- IN-10: infamy effects are not defined (REQ-005 TBD), nothing to test.
- IN-12: touch, pip look, any phone: blocked by environment (no device, emulator or renderer). iOS: impossible on this host.

# Testing

How tests run for Adventurer's Guild, locally and in CI, and what a worker can and cannot verify. Based on `docs/notes/tooling-gaps.md` (background, not authoritative). Choices marked "chosen" can be changed by the owner.

## Test layers

| Layer | What | Where | Runs in CI |
|---|---|---|---|
| Unit tests (chosen) | Plain `dotnet test` (xUnit) on a Godot-free logic assembly | `tests/AdventurersGuild.Core.Tests`, testing `src/AdventurersGuild.Core` | Yes |
| Godot build and headless import | `dotnet build` of the Godot C# project, then `godot --headless --import` | `game/` | Yes |
| Integration tests | A worker (`lexmechanic` profile) exercises one feature at a time and records the result | `docs/integration-tests/` | No (manual / board driven) |
| Device tests | Running the app on an Android phone or emulator, touch input, performance | none | No, blocked by environment |
| iOS | Anything iOS | none | No, cannot run on the Linux host |

### Game rules are pure logic

Game rules (guild control of sections, monthly income and pay, mission eligibility by skill level, and so on) are plain logic. Put them in `src/AdventurersGuild.Core` (no Godot types) so they are unit tested with `dotnet test` without the Godot editor. Godot scenes and scripts in `game/` stay thin glue that call into Core. The rules themselves are not yet specified; see `docs/features/` and `docs/spec/requirements.md`.

## Running locally

Requires the .NET 8 SDK. Godot 4.3 mono is needed only for the Godot steps.

```bash
# Unit tests (the same command CI runs, plus the same hang protection)
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none

# Rival simulation (prints per rival goal, districts held, gold, missions, outcomes; test output only)
dotnet run --project tools/RivalSim -- --seeds 1,2,3 --days 365 --enemies 3
# Gold economy summary: average final gold of rivals and player, wage drops, early eliminations (card "payout by district", 2027-01-02)
dotnet run --project tools/RivalSim -c Release -- --seed-range 1-10 --days 365 --player bot --player-gold 160 > out.txt && python3 tools/RivalSim/gold_summary.py out.txt
# (add --timing for the cost per simulated day and the planner's worst days; run with -c Release for meaningful timings)

# Rival integration scripts (headless Godot, after `godot --headless --path game --import`)
godot --headless --path game --script "$PWD/tests/integration/rivals_flow.gd"          # RV-01..RV-14
godot --headless --path game --script "$PWD/tests/integration/year_stall_repro.gd"       # F-1 regression: 12 Heists in a row on the legacy start
godot --headless --path game --script "$PWD/tests/integration/long_soak.gd"              # SOAK-01..05: 5 years, 3 rivals, 10 seeds, nothing freezes, day handler exceptions reported (about 75 s)
godot --headless --path game --script "$PWD/tests/integration/rivals_performance.gd"   # measurement, prints timings
godot --headless --path game --script "$PWD/tests/integration/victory_and_targets.gd"  # VT-01..VT-14: popovers, target picker, cards, a year
godot --headless --path game --script "$PWD/tests/integration/events_and_intel_ui.gd"  # EI-01..EI-11: pane by intel level, notice toast and Events log, Events tab, locations
godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_flow.gd"      # MC-01..MC-08: month end, wages by level, income, hire list (about 90 s)
godot --headless --path game --script "$PWD/tests/integration/travellers_hearth_flow.gd"     # TH-01..TH-08: Traveller's Hearth intel reward, gates 30, cap, control loss (about 35 s)
godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_level_wage.gd"  # MC-03b: a level from a real mission raises the wage
godot --headless --path game --script "$PWD/tests/integration/touch_scroll.gd"            # TS-01..TS-19: drag, tap, momentum, bar, MouseFilter audit on every scroll area (synthetic touch events, not a real finger)
godot --headless --path game --script "$PWD/tests/integration/time_controls_clip.gd"        # TCC-01..TCC-06: time buttons whole, 8 px margins, top-most, with a 48 px notch (layout and paint order; headless draws nothing)
godot --headless --path game --script "$PWD/tests/integration/name_visibility.gd"           # NV-01..NV-08: skill names on the level-up screen and character names in the mission dialog stay visible, not overlapped by the reason, contrast 4.5:1 on greyed rows (360x740 and 390x844; the row-encloses-labels part needs a real display: godot --path game --rendering-driver opengl3 --script ...)
godot --headless --path game --script "$PWD/tests/integration/auto_pause.gd"                # AP-01..AP-06: the clock pauses while a result or month-end card shows, speed returns after Dismiss, Play or Pause pressed with a card up, rival toast does not pause (scripts that run the clock past cards call scene.SetAutoPause(false))
godot --headless --path game --script "$PWD/tests/integration/experience_flow.gd"           # XP-01..XP-10: experience shares on the result card and Guild rows, 0.25 and 0.34 examples, the 20 gold level-up fee on Save, refusals (2027-01-01)
godot --headless --path game --script "$PWD/tests/integration/experience_spec_flow.gd"      # XPD-01..XPD-07: XP table of every mission from the document, Heist split for 2/3/4, carry-over, fee for 2 and 3 levels, 30 gold case, month end with the level-up screen open (XPD-07a is a skip naming finding F-1; about 35 s)
godot --headless --path game --script "$PWD/tests/integration/perk_ui.gd"                   # PK-01..PK-05: the mission dialog's chance line shows "Perk: Artisans District +10" while the district is held (control 50 and 60), not at 49 (2027-01-02)
godot --headless --path game --script "$PWD/tests/integration/stealthy_ui.gd"                # ST-01..ST-06: the mission dialog's chance line lists "Infamy -6 (infamy 3)" and "Intel +8 (level 2)" on a stealthy mission (Burglary), a term only while it is not 0, and neither on Patrol (2027-01-02)
godot --headless --path game --script "$PWD/tests/integration/district_missions_ui.gd"           # DM-01..DM-09: district missions in the action pane (lock text and cost), Bribe Officials through a result card (Infamy -1, the pips), Jailbreak "Nobody to free", the chosen-district picker, the effect lines (2027-01-02)
godot --headless --path game --script "$PWD/tests/integration/items_ui.gd"                    # IC-01..IC-09: Storehouse drill-down with the capacity "N of 40" and the items, the Contacts section, the DEBUG buttons, the refusal at 40, the Guild screen unaffected (2027-01-02)
godot --headless --path game --script "$PWD/tests/integration/character_gender.gd"           # CG-01..CG-03: name and portrait gender data valid (40 and 40 names, 54 portraits), every roster and hire first name is from the list matching its portrait (2027-01-01)

# Godot C# build and headless import
dotnet build game
godot --headless --path game --import
```

Godot prints an `EditorSettings` error during headless `--import` on a host with no editor settings; it is harmless to the import (seen with 4.3.stable.mono).

## CI

Workflow `.github/workflows/ci.yml`, name `CI`, single job `build-and-test` on `ubuntu-latest`. Runs on pull requests into `hermes` and pushes to `hermes`.

- Job timeout: 15 minutes. The Godot step has its own 8 minute timeout.
- Hang timeout: `dotnet test --blame-hang --blame-hang-timeout 5m` names the stuck test and aborts it.
- Steps are gated on what exists. Without `project.godot` anywhere in the repo, the Godot steps are skipped with the message `SKIPPED Godot install, C# build and headless import`. Without a root `.sln`, restore/build/test are skipped with `SKIPPED restore/build/test`. Once the files exist they run for real, with no workflow change.
- Godot version: 4.3 stable mono (ADR-001 and the tooling note), downloaded from the official `godot-builds` GitHub releases.
- CI does not export an APK (no export templates, Android SDK or keystore on the runner), does not render, and does not run on any device. No secrets are used.
- Tests that are flaky, stall or hang and cannot be made reliable simply may be removed; unattended runs matter more than complete coverage. The PR must say which tests were removed.

## What a worker can and cannot verify

| Can | Cannot |
|---|---|
| `dotnet build` / `dotnet test` on logic code | Run the app on a phone or emulator (none attached; blocked by environment) |
| `godot --headless --import`, run scripts/scenes headless (dummy renderer, no frames) | Touch input, real performance, battery, store behaviour |
| Inspect an exported APK's contents and signature | Anything iOS: no Xcode, signing or simulator on Linux |
| Check the Android export when the SDK, JDK 17 and templates are installed on the host (not in CI) | Screenshots or video, unless Xvfb is installed and the Compatibility renderer works under software GL (unverified) |

Report only what was actually run, with commands and results. Anything needing a phone, emulator or iOS is reported "not executed, blocked by environment", never "passed".

## Integration test records

Layout:

```
docs/integration-tests/
├── COVERAGE.md        # one table: a row per feature tested
└── <feature>.md       # one file per feature, named after docs/features/<feature>.md
```

- `COVERAGE.md` has a row per feature: feature, link to its record, date last tested, result, and what was not executed because of the environment.
- Each `<feature>.md` records: what was tested and how (commands, build or commit tested), results per check, failures with evidence, and what was not executed and why.
- One feature per pass. Test and report only. A trivial failure may get a small fix card; anything touching wider behaviour waits for the owner.
- Files are created when a feature is first tested. `COVERAGE.md` also lists every feature with its status. Automated integration scripts live in `tests/integration/` (headless Godot, run by hand, not in CI).

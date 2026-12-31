# Integration Test Coverage

One row per feature that has been integration tested. Each row links to that feature's record file in this directory (`<feature>.md`, named after the file in `docs/features/`). See `docs/testing.md` for the layout and rules.

## Tested features

| Feature | Record | Last tested | Result | Not executed (blocked by environment) |
|---|---|---|---|---|
| intel-levels (intel scale 0 to 5, IntelView, character locations, rival operation notices; Core) | [intel-levels.md](intel-levels.md) | 2026-12-30 (Events and intel UI card, run by the implementer) | Passed: `events_and_intel_ui.gd` (EI-01..EI-11, 53 checks: pane by level, notice toast and log per level, Events tab badge and list, locations, Call in Hit picker at 4 and 5); xUnit for the Core logic (979 pass); all 27 headless scripts pass | Nothing run on a device; real text widths and the look of the toast and badge |
| victory-and-rivals (elimination, win, no-holdings loss; Core) | [victory-and-rivals.md](victory-and-rivals.md) (section "Card 2 of 4") | 2026-12-30 (card 2 of 4, run by the implementer) | Passed: xUnit for targets, intel gate, Root Out and Call in Hit effects, elimination, every win and loss ordering, game over; headless Godot scripts re-run, 0 FAIL | UI popovers for no holdings and victory, the target picker, a device: not built or no device. iOS: impossible on this host |
| victory-and-rivals (victory and no-holdings popovers, target picker, loss and result cards, rival DEBUG controls, a year; UI) | [victory-and-rivals.md](victory-and-rivals.md) (section "Card 4 of 4") | 2026-12-30 (card 4 of 4, run by the implementer) | Passed: `victory_and_targets.gd` VT-01..VT-14 (54 checks) and the 25 other headless scripts, 979 xUnit tests | Device, Android back button, iOS, look on a phone |
| missions | [missions.md](missions.md) | 2026-12-30 (mission rules UI, `mission_rules_ui.gd`, run by the implementer; earlier: pass 2026-12-28 #1) | Passed: Pickpocket rule (level 1 allowed, level 0 refused), away or injured refused, Pickpocket unlocked at MOCK control 0/18/72, locked Shakedown opens nothing, `mission_dialog.gd` re-run; no findings; mission resolution logic (REQ-027 to REQ-039) run by the implementer 2026-12-30, see missions.md | REQ-002 threshold and REQ-003 (values TBD, lock flags MOCK), outcomes, phone, touch, rendering: spec undefined or no device/emulator/renderer. iOS: impossible on this host |
| game-clock (date display, speed buttons) | [main-ui.md](main-ui.md) (section "Pass: game clock and date display") | 2026-12-28 (game clock card, run by implementer) | Passed: 1x, 2x, Pause, clamp, fractions, speed from code, real clicks, other tabs, year rollover, date at the left of the status bar, status bar fit at 390 and 360 px (GC-01..GC-15) plus Core xUnit | Real time on a device, touch, rendering: no device/emulator/renderer. iOS: impossible on this host |
| city-map | [city-map.md](city-map.md) | 2026-12-29 (coastal map and flavor text card, run by implementer; before it the Tor-Caelis 35-district map) | Passed: coastal renderer and district flavor text (`coastal_map.gd` CST-01..CST-12, CST-12 added 2026-12-30 for taps on the open ground outside the wall: 35 districts tappable, water, river, walls and gates never take a tap, flavor shown or absent, labels at min and max zoom, static layers not redrawn on pan, New Game with 5 seeds; headless draw timings recorded); 35 districts on `tor_caelis.json` (all integration scripts re-run, 400 unit tests); earlier 28 MOCK districts, drag, wheel, pinch, clamps (MAP-09..MAP-15), 11 MOCK districts earlier (distinct, non-grid, non-overlapping, inside the map), tap-to-select and action pane (MAP-01..MAP-08), hit test unit tests; no findings | Shading by control threshold (no rules defined), real map art, real-finger touch, rendering: no device/emulator/Xvfb. iOS: impossible on this host |
| main-ui | [main-ui.md](main-ui.md) | 2026-12-27 (UI shell card, run by implementer) | Passed: status bar top, tab bar bottom, 4 tabs >= 44 px, tab switching, MOCK status values, portrait settings; old left/right test obsolete (owner change); no findings | Pressed-stone look, safe area on a device, touch, real text heights: no device, emulator, renderer or Xvfb. iOS: impossible on this host |
| character-progression (level-up button and screen) | [character-progression.md](character-progression.md) | 2026-12-28 (level-up UI card, run by implementer) | Passed: level and counts on rows, arrow only with pending level-ups (48 px), level-up screen with 24 skills and three circles, pinned Save and Cancel, greyed rows with reasons, draft, Save, Cancel, double tap, DEBUG control and two pending level-ups (LU-01..LU-15); all other `tests/integration` scripts and `dotnet test` (162) re-run; no findings | Look, touch and scrolling of buttons on a device, release build without the DEBUG control: no device/emulator/renderer. iOS: impossible on this host |
| characters | [characters.md](characters.md) | 2026-12-29 (pass 2026-12-29 #1) | Passed: level thresholds 1..200 successes (REQ-008, chosen reading), stats static after level-ups, saved level-up and played missions, recruits start at level 1 with 0 and 0 and keep card data, counts per character (CH-01..CH-05); all 12 other integration scripts and `dotnet test` (238) re-run; no findings | Level 2 district recruits, stat items, edge cases (spec TBD); portrait look, touch, phone: no device/emulator/renderer. iOS: impossible on this host |
| guild-roster, guild-assets (list screens) | [guild-roster.md](guild-roster.md) | 2026-12-28 (pass 2026-12-28 #2) | Passed: hire flow (double press, hire all, empty state), hired data carried into the Guild list, header totals, hired character in the mission dialog (REQ-001) and Away status, Holdings drill down for both storehouses, `lists_screens.gd` and Core `HireGeneratorTests` re-run; no findings | Monthly refresh, extras from control, fee, cap, departure (spec undefined or not built); phone, touch, rendering: no device/emulator/renderer. iOS: impossible on this host |
| guild-finances (gold in the UI) | [guild-finances.md](guild-finances.md) | 2026-12-29 (guild finances UI card, run by implementer) | Passed: status bar gold and wages, hire reduces gold and moves the character, greyed Hire with reason, boundary fee, refused hire changes nothing, month-end pay, queueing behind a mission card, seeded drops listed with portraits, empty roster, both screens consistent (GU-01..GU-11); all 15 integration scripts and `dotnet test` (272) re-run; no findings | Phone look and fit, touch, DEBUG control keyboard, release export: no device/emulator/renderer. iOS: impossible on this host |
| victory-and-rivals (lose condition: no characters) | [victory-and-rivals.md](victory-and-rivals.md) | 2026-12-29 (lose condition card, run by implementer) | Passed: month-end card then popover with the exact text, one OK button, clock paused and locked, time buttons inert, real taps swallowed by the scrim, OK to the title, Continue no-op, New Game fresh (gold, roster, date), DEBUG roster buttons, no hiring after dissolution (LC-01..LC-15) plus Core xUnit (`DissolveTests`); all 16 integration scripts re-run; one status bar gold bug found and fixed | Phone look, real Android back button, release export: no device/emulator/renderer. iOS: impossible on this host |
| section-types-and-yields (Slums recruits, Docks gold) | [section-types-and-yields.md](section-types-and-yields.md) | 2026-12-30 (pass 2026-12-30 #1) | Passed: first month end gives exactly the reward of the starting district over 60 seeds (27 districts), Slums extras every month and hireable, Docks gold on 12 month ends, credit before wages boundary, no reward elsewhere even when gold is short (SY-01..SY-07, `district_rewards_flow.gd`); `district_rewards.gd` and all 23 integration scripts re-run, `dotnet test` (473); no findings | REQ-026 Smuggle and Contact Supplier, gate and other district rewards (not built, spec open); control changing mid-game (no way in the app, unit tests only); phone look, touch: no device/emulator/renderer. iOS: impossible on this host |
| new-game (random start, headquarters, intel visibility) | [new-game.md](new-game.md) | 2026-12-30 (infamy 0, Gather Information start and per-district mission lists, run by implementer; before it 2026-12-29 New Game UI card) | Passed: NG-01..NG-06, NGU-01..NGU-12 and NGS-01..NGS-14 (settings screen, 2026-12-29) and CF-01..CF-10 (custom city files: import, greyed bad files, New Game on a custom city with 7 seeds, Export maps, re-import; city file card, run by implementer, see [new-game.md](new-game.md)) headless (title New Game, fresh seeds, four characters, one territory and holding, unknown districts hidden until intel, Gather Intel reveals, no "Thieves' Warren" text); Core unit tests | Device; Android file access for custom cities (path of `user://maps/`, adb push); the hatched last-known case (cannot occur yet); the on-screen keyboard (no device) |
| rival-ai (computer player, Income strategy; rival view) | [rival-ai.md](rival-ai.md) | 2026-12-30 (cards "Computer player" and "Rival debug view", run by implementer) | Passed: Core xUnit (46 new over both cards, 200 seeds x 365 days, spread equals sync), `tools/RivalSim`, new `rivals_flow.gd` (RV-01..RV-14: 200 days at 2x with 3 rivals, goals never in UI text, DEBUG panel, rivals toggle, fast-forward, month-end card, lost district, dissolved popover, 1 and 5 rivals), `rivals_performance.gd`, all 24 other headless scripts re-run; no findings | Phone, touch, real rendering and real frame times: no device/emulator/renderer. iOS: impossible on this host |

## All features and status

Derived from `docs/features/README.md`, `docs/spec/overview.md` and the project scene. `docs/spec/requirements.md` defines no REQ entries yet, and the feature files other than main-ui hold owner statements without rules, so most features have **nothing testable defined** at this point. A feature becomes testable when the owner defines rules (REQ entries or Behaviour sections).

| Feature | Status | Note |
|---|---|---|
| main-ui | [main-ui.md](main-ui.md) | 2026-12-27 (UI shell card, run by implementer) | Passed: status bar top, tab bar bottom, 4 tabs >= 44 px, tab switching, MOCK status values, portrait settings; old left/right test obsolete (owner change); no findings | Pressed-stone look, safe area on a device, touch, real text heights: no device, emulator, renderer or Xvfb. iOS: impossible on this host |
| guild-roster | Covered 2026-12-28 (pass 2026-12-28 #2), no findings open | Owner-stated Guild and Hires screens tested end to end against MOCK state (GR-01..GR-09). Roster rules (cap, recruitment, departure), monthly refresh and fee are undefined or not built. See [guild-roster.md](guild-roster.md) |
| characters | Covered 2026-12-29 (pass 2026-12-29 #1), no findings open | Level thresholds (REQ-008), static stats, recruit start, per-character counts tested end to end (CH-01..CH-05, `characters_flow.gd`); portraits and names: GR-17..GR-20; skills: [character-progression.md](character-progression.md). Level 2 district recruits, stat items, edge cases TBD. See [characters.md](characters.md) |
| city-map | Covered 2026-12-25 (partial), no findings open | Section-shape statements and tap-to-select are tested against the MOCK district file (2026-12-27). Control threshold and shading rule are undefined (CMP-07) |
| section-types-and-yields | Partly covered 2026-12-30 (pass 2026-12-30 #1), no findings open | The two owner-stated rewards that are built (REQ-024 Slums recruits, REQ-025 Docks gold) tested end to end (SY-01..SY-07). REQ-026, gate missions and rewards of other districts are not built or not decided. See [section-types-and-yields.md](section-types-and-yields.md) |
| missions | Covered 2026-12-28 (pass 2026-12-28 #1), no findings open | Owner-stated eligibility rules tested through the UI (MI-01..MI-05). REQ-002 and REQ-003 values and formulas are TBD and lock flags are MOCK. See [missions.md](missions.md) |
| infamy | Not covered | REQ-005 scale and effects TBD; no code |
| victory-and-rivals | Partly covered 2026-12-29 (implementer, lose condition card) | No-characters lose condition tested (LC-01..LC-15, REQ-019, [victory-and-rivals.md](victory-and-rivals.md)). Win conditions, rivals (REQ-006) and the no-holdings half of REQ-004 have no code |
| guild-assets | Covered 2026-12-28 (pass 2026-12-28 #2), no findings open | Holdings list and storehouse drill down tested (GR-10, plus `lists_screens.gd`). Other buildings, capacity, items and HQ upgrades are undefined. See [guild-roster.md](guild-roster.md) |
| monthly-cycle | Partly covered 2026-12-29 (implementer, guild finances card) | Month-end pay and dropping tested as Core logic (xUnit, GR-22) and through the UI with the result card (GU-01..GU-11, [guild-finances.md](guild-finances.md)); gold and wages in the status bar after hiring (GR-21). Income from sections is not built. See [guild-roster.md](guild-roster.md) |

Open findings: none.

No remaining feature has anything testable defined: the other six (guild-roster, characters, section-types-and-yields, missions, guild-assets, monthly-cycle) have owner statements only and no code beyond the spike. Further passes need the owner to define REQ entries or Behaviour sections (PR #5 `agmissionsspec`, open when this pass ran, adds mission design to the spec).

## Pass #3 audit (2026-12-25, on `hermes` at `843f6fc`)

No new feature was covered in pass #3: nothing testable is defined for any uncovered feature.

- `docs/spec/requirements.md` still defines no REQ entries.
- The six uncovered feature files (guild-roster, characters, section-types-and-yields, missions, guild-assets, monthly-cycle) hold owner statements only; their Behaviour, Data and Edge Cases sections are TBD.
- No code exists for them: `src/AdventurersGuild.Core` holds only `Greeter.cs`, and `game/` only the main scene and `Main.cs`. A search of `src`, `game` and `tests` for pickpocket, roster, mission and storehouse found nothing.
- main-ui and city-map are covered with no open findings, so there is no fix to re-test. `dotnet test AdventurersGuildCore.sln` was re-run for the audit: 1 passed, 0 failed.
- PR #5 (`agmissionsspec`, mission and district intel design) was still OPEN and unmerged. Missions, monthly-cycle, section-types-and-yields and city-map would become testable once it merges and the owner confirms the rules; the next pass should start with those.

## Pass 2026-12-26 #1 audit (on `hermes` at `9499c22`)

No new feature was covered: nothing testable is defined for any uncovered feature. Nothing has changed since the pass #3 audit.

- `docs/spec/requirements.md` still defines no REQ entries (Functional, Non-Functional and Platform are all TBD).
- The six uncovered feature files (guild-roster, characters, section-types-and-yields, missions, guild-assets, monthly-cycle) were re-read: each has owner statements only; Behaviour, Data and Edge Cases are TBD, and every rule is listed under Open Questions as not decided. Testing them would mean inventing rules, which the card forbids.
- `hermes` has had no commit since the pass #3 merge (`9499c22`). PR #5 (`agmissionsspec`) is still OPEN, so the mission and district intel design is not on `hermes`.
- No findings are open, so there is no fix to re-test on main-ui or city-map.
- Run: `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`: 1 passed, 0 failed, 0 skipped (the greeter placeholder test only). Godot headless and the `tests/integration/*.gd` scripts were not re-run: no production change since they last passed.
- Not executed, blocked by environment: anything on a phone or emulator, touch, performance, iOS.

Next pass: wait until PR #5 or another spec PR merges and the owner confirms the rules; then start with missions, monthly-cycle, section-types-and-yields.

## Pass 2026-12-27 #1 (on `hermes` at `a63c08e`)

PR #5 (`agmissionsspec`) has merged, so `docs/spec/requirements.md` now defines REQ-001 to REQ-007 and missions, infamy and victory-and-rivals have owner statements.

- Testable in principle: REQ-001 (Pickpocket eligibility, no control minimum). REQ-002, REQ-003, REQ-005 and REQ-007 depend on TBD values or formulas. REQ-004 (win/lose) and REQ-006 (rival guilds) need a game state model.
- No implementation exists for any of them (`src/AdventurersGuild.Core` has only `Greeter.cs`; `game/` only `Main.cs`). Automated tests would have to invent the API.
- Cases MI-01 to MI-07 are written in [missions.md](missions.md), all **not executed**. Missions stays "Not covered" because nothing was run. No findings.
- Baseline: `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`: 1 passed, 0 failed.

Next pass: when Core gets mission eligibility code, automate MI-01 to MI-03 and mark missions covered.

## Pass 2026-12-28 #2 (on `hermes` at `2de17a2`)

Picked guild-roster and guild-assets together: PR #15 (Guild, Hires and Holdings screens) merged after the last pass, so they are the only uncovered features with built behaviour and owner statements to test. The remaining uncovered features (characters, section-types-and-yields, infamy, victory-and-rivals, monthly-cycle) still have no code and no testable rules (REQ-004 to REQ-007 need a game state model or TBD values).

- New script `tests/integration/guild_roster_flow.gd` (GR-01..GR-10), run three times: 0 failures each. Re-run on the same commit: `lists_screens.gd`, `missions_reqs.gd`, `mission_dialog.gd`, `main_ui_layout.gd`, `map_select.gd`, `city_map_sections.gd` all PASS; `dotnet test`: 54 passed, 0 failed, 0 skipped.
- Findings: none.
- Not executed: monthly refresh, extras from control, fee, cap, departure (not built or undefined); touch, rendering, phone (blocked by environment); iOS (impossible on this host).

## Pass 2026-12-29 #1 (on `hermes` at `d13f416`)

Picked characters: it was the only "partly covered" feature with owner statements that are built (REQ-008 thresholds, static stats, recruit start). Remaining uncovered features have no code and no testable rule: section-types-and-yields (Behaviour TBD), infamy (REQ-005 TBD), victory-and-rivals (REQ-004 and REQ-006 need a game state model), monthly-cycle (REQ-007 TBD). No finding is open, so no earlier feature was revisited.

- New script `tests/integration/characters_flow.gd` (CH-01..CH-05), run 3 times: 0 failures each. All 12 other scripts re-run: PASS. `dotnet test`: 238 passed, 0 failed, 0 skipped.
- Findings: none. No fix card filed.
- Not executed: level 2 district recruits, stat items, characters edge cases (spec TBD); portrait look, touch, phone (blocked by environment); iOS (impossible on this host).

## Pass 2026-12-30 #1 (on `hermes` at `8cba273`)

Picked section-types-and-yields: PR #47 built the owner-stated Slums and Docks rewards after the last pass, and it was the only "Not covered" feature with built behaviour. Still without code or testable rule: infamy (REQ-005 TBD), the win half of victory-and-rivals and rivals (REQ-004, REQ-006). No finding was open, so no earlier feature was revisited.

- New script `tests/integration/district_rewards_flow.gd` (SY-01..SY-07), run 4 times: 0 failures each. All 23 integration scripts re-run: PASS. `dotnet test`: 473 passed, 0 failed, 0 skipped.
- Findings: none. No fix card filed. Two failures in my first draft of the script were my own errors (wrong roster size, starting gold too low for a full year, which dissolves the guild by design) and were fixed in the test, not the game.
- Not executed: REQ-026 and gate missions (not built, spec open); control changes mid-game (not possible in the app); phone, touch, rendering (blocked by environment); iOS (impossible on this host).

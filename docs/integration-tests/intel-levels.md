# Integration test record: intel levels, character locations, rival operation notices

Spec: [intel-levels.md](../features/intel-levels.md) (owner statements verbatim there; "Built: Core logic" lists the chosen readings), [missions.md](../features/missions.md), [characters.md](../features/characters.md), [guild-roster.md](../features/guild-roster.md). Requirements: REQ-050 to REQ-052.

## 2026-12-30, card "Intel levels, character locations, rival operation notices as logic" (run by the implementer)

Core logic only; the UI for notices, the level 5 pane, the location text and the target picker is not built, so there is nothing to tap.

| Area | How it was checked | Result |
|---|---|---|
| Scale 0 to 5, Gather Intel cap, LowerIntel | xUnit `IntelViewTests` (player and rival over six Gather Intel missions) | Passed |
| IntelView levels 0 to 5, any guild, lower levels included, own and eliminated guilds excluded | `IntelViewTests` | Passed |
| Per-guild snapshots | `IntelViewTests.ARivalsSnapshotFollowsTheSameRules_AsThePlayers`; the existing `WorldTests` visibility tests unchanged | Passed |
| Character location: New Game (20 seeds, every guild), hires, rival recruits, move on start, persists, wounded or imprisoned keep it, killed or disbanded leave, a character on a mission is in its district, planner rivals over 60 days | `CharacterLocationTests` | Passed |
| Targets: intel 4 none, intel 5 holdings and characters, moved-away character gone, own excluded, rivals the same, kill removes the chosen character, last character eliminates | `IntelTargetTests`, `EliminationTests` | Passed |
| Notices: levels 0 to 5, failure at every level (one entry), own operations, simultaneous, nothing at start, level at the moment of completion, cancelled mission, determinism over 200 planner days, rival feeds | `RivalOperationNoticeTests` | Passed |
| Events log: capacity 100, order, loss notices | `EventLogTests`, `LossNoticeTests` | Passed |
| Planner hooks and a 365 day planner run with 0 refused starts | `PlannerHookTests` | Passed |
| Whole suite | `dotnet test AdventurersGuildCore.sln`: 942 passed, 0 failed | Passed |
| Headless Godot scripts | all 26 in `tests/integration/` re-run (`godot --headless --path game --script ...`): RESULT PASS in each | Passed |

**Existing tests changed because the spec changed** (not loosened): `EliminationTests.cs` (targets need intel 5, Call in Hit targets a character, text "Need intel 5 here", "No target here"), the intel cap 6 to 5 in `WorldTests`, `MissionResolutionTests`, `RivalFixtures`, `map_select.gd` MAP-06 (five pips, "Need intel 5 here"), `new_game_ui.gd` NGU-07 (five pips).

**Not executed:** anything on a device; the UI of notices, the pane and the Guild screen location (built by the next card, below); save and load (no save system exists).

## 2026-12-30, card "Events screen, intel panes by level, character locations in the UI" (run by the implementer)

New script `tests/integration/events_and_intel_ui.gd` (53 checks, cases EI-01..EI-11), run: `godot --headless --path game --script "$PWD/tests/integration/events_and_intel_ui.gd"`. Real flow: title, New Game, settings, Start; the DEBUG panel's buttons and hooks (debug builds, marked for removal) set intel 0 to 5 and make a rival run Patrol (success or forced failure); rivals off; time through `Main.AdvanceClock`, the toast clock through `EventToasts.Advance` (nothing real is waited). Owner statements asserted: the five levels, the location rule, notices at completion with a failure message naming who and what. Texts, toast, badge and layout are chosen, owner may change.

| Case | Checked | Result |
|---|---|---|
| EI-01 | Action pane at intel 0 to 5 (set by the DEBUG buttons `DebugIntel0..5`): pips lit, owner shown from 1, "Operation notices: level 2 (no details)" / "level 3 (what)" / "level 4 (what and who)", no notices line at 0 and 1, "Rivals here" only at 5, the "next level" hint text at each level | Passed (6 levels) |
| EI-02 | Level 5 section: rival holding (kind, owner name and colour), four rival characters (portrait, name, guild, role), no rival mission; a rival's Patrol then appears without a tap ("Patrol · <guild> · until <date>"); nothing is raised (no toast, no unread) when it STARTS | Passed |
| EI-03 | A scripted rival Patrol per intel level 0 to 5: no toast at 0 and 1; at 2 "A rival operation took place in Docks."; at 3 "A rival ran Patrol in Docks."; at 4 and 5 "Crimson Hand ran Patrol in Docks."; a forced failure at intel 0 and at 3 gives ONE toast "The Crimson Hand failed Patrol in Docks." | Passed |
| EI-04 | Toast lasts 3 seconds (still showing at 2.9, next after 3.0) and two same-day notices queue (one shows, one waits, one panel on screen, none left after 6 s) | Passed |
| EI-05 | Events tab badge counts the 9 entries not yet seen ("9"); the Events screen lists them newest first with the game date of the completion; the badge is gone after showing it; an entry arriving while the screen shows is listed at once and not counted | Passed |
| EI-06 | Tapping the newest entry shows the map with that district selected, its pane open and the district centred in the map view (label within 30 px of the centre) | Passed |
| EI-07 | A rival destroys the player's Safehouse: a toast, an Events log entry "The Silver Serpents destroyed your Safehouse in Market." and the earlier loss card | Passed |
| EI-08 | Call in Hit and Root Out locked "Need intel 5 here" at intel 4; at intel 5 the Call in Hit picker lists the enemy characters located in the district (3: the fourth is away on an earlier Patrol, the owner's rule), the same names as the pane's "Rivals here" | Passed |
| EI-09 | No rival goal word in 676 UI texts (map pane at intel 5, Events list) and none on the Guild screen | Passed |
| EI-10 | New Game: all four characters "In <HQ district>" on the Guild screen; a character sent on Patrol is "In Market · Patrol" at once, the other three stay at the headquarters; after the mission it stays "In Market" without the mission name | Passed |
| EI-11 | The mission dialog shows "In <district>" under every character, and the moved character's new district afterwards | Passed |

Other checks: `main_ui_layout.gd` MUI-06, MUI-07 (five tabs) and the new MUI-18 (five labels fit at 360, 390 and 1080 px wide; at 360 px the buttons are 59, 59, 59, 84 and 67 px for texts of 34, 41, 41, 68 and 51 px) pass. All 27 headless scripts in `tests/integration/` pass (0 failures, 0 script errors); `dotnet test AdventurersGuildCore.sln`: 979 passed, 0 failed (no Core change). Debug APK: `godot --headless --path game --export-debug Android` completed ("Signing debug APK", "Verifying APK", end), `apksigner verify` passes (v1, v2, v3); 109,980,551 bytes, sha256 `d81965ebbd6f50a33e372722193b96bad22044d7629d708d62c76784741c77e0`; copied to `~/.hermes/kanban/artifacts/adventurers-guild-debug.apk` and `~/.hermes/kanban/artifacts/ag-share/adventurers-guild-debug.apk` (both copies have the same sha256). It was never installed or run on a device.

**Existing tests changed because the spec changed** (not loosened): `main_ui_layout.gd` (five tabs and screens instead of four). No other test was edited.

**Not executed:** anything on a device (the toast and badge look, touch, the on-phone tab widths, the real text metrics: the headless widths use the dummy renderer's font); rival characters being visible only at intel 5 on the map (the map shows no character markers, not requested).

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

**Not executed:** anything on a device; the UI of notices, the pane and the Guild screen location (not built); save and load (no save system exists).

# Integration tests: characters

Pass 2026-12-29 #1, on `hermes` at `d13f416`. Spec: [characters.md](../features/characters.md), REQ-008 in [requirements.md](../spec/requirements.md). Portraits and names are recorded in [guild-roster.md](guild-roster.md) (GR-17..GR-20); the level-up screen and skills (REQ-009..011) in [character-progression.md](character-progression.md). This pass adds the independent, end-to-end checks of the other owner statements that were built and not yet tested by the tester profile.

**Status: covered for the owner-stated rules that exist in code. No findings.**

Why this feature: it is the only feature that is not fully covered and has owner statements that are built (level thresholds, static stats, recruit start). Section types and yields, infamy, victory and rivals, and monthly cycle have no code and no testable rule (TBD), so there is nothing to run.

Tested: Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8, headless (dummy renderer: nodes, text and state are real, nothing is drawn). All character values are MOCK. The level thresholds read as "successes since the previous level-up" are a chosen reading (characters.md), not a plain owner number.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/characters_flow.gd"   # CH-01..CH-05 (new, 3 runs: identical)
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed | Status |
|---|---|---|---|---|---|---|
| CH-01 | Level follows successful missions: 1, 2, 3, 5, 8, 13, 21, 34, 55, then 55 each (REQ-008, characters.md table; reading chosen) | Fresh app, Brakk level 1, 0 attempted, 0 succeeded | Guild tab: press the DEBUG success button 200 times; read the row's level and counts after every press | Level up at running totals 1, 3, 6, 11, 19, 32, 53, 87, 142, then every 55 (197): 200 successes = level 11; counts equal the presses | All 200 steps match; level 11 at 200 | Passed |
| CH-02 | Stats are static after generation (owner: "stats are static after the character is initially generated") | Fresh app, stats of the 6 characters recorded | Earn 10 levels on Brakk; open his level-up screen, take a skill level, Save; start Pickpocket with Mira and run 12 game days | All 6 stats arrays unchanged after each step | Unchanged after each step | Passed |
| CH-03 | A recruit starts at level 1 with no missions and keeps its card data (owner: "starts at level 1") | Hires tab, 4 candidates | Read each card's name and stats; hire all; read the Guild rows | 4 new rows with the same name and stats, Level 1, 0 attempted, 0 succeeded | As expected for all 4 | Passed |
| CH-04 | One character's progress does not touch another's | CH-01 | Compare Mira's row before and after | Unchanged | `Level 3 · Missions: 6 attempted, 4 succeeded` both times | Passed |
| CH-05 | Counts: an attempt without success adds an attempt only; a played mission adds an attempt | Brakk 0 and 0; Mira 6 and 4 | 3 DEBUG attempts on Brakk; Mira's Pickpocket finishes | Brakk 3 and 0, level 1; Mira 7 attempted (successes unchanged on a failure, or one more on a success) | Brakk 3 and 0; Mira `7 attempted, 4 succeeded` (MOCK seed 4217: the mission failed) | Passed |
| CH-06 | Skills and stat gates (REQ-009..011) | n/a | Covered by `level_up_flow.gd` (LU-07..LU-14), `progression_mock_data.gd` (PR-01..PR-04) and `ProgressionTests` / `GeneratedSkillsTests` | See [character-progression.md](character-progression.md) | Re-run this pass: all PASS | Passed (earlier cases, re-run) |
| CH-07 | Portraits and names per character | n/a | See GR-17..GR-20 in [guild-roster.md](guild-roster.md); `lists_screens.gd` re-run | See that file | PASS | Passed (headless) |
| CH-08 | Level 2 district recruits with an extra skill | n/a | n/a | Owner: "we will get to that" | Not executed: not decided, not built | Not executed (spec TBD) |
| CH-09 | Item that grants an extra stat point | n/a | n/a | Owner: only a possibility | Not executed: not decided, not built | Not executed (spec TBD) |
| CH-10 | Stat list ranges, death, injury effects on stats, edge cases | n/a | n/a | Spec: Edge Cases TBD | Not executed: spec undefined | Not executed (spec TBD) |
| CH-11 | Portrait look, touch, readability on a phone | Phone or emulator | Open Guild, Hires | Readable | Not executed: no device, emulator or renderer. iOS impossible on this host | Not executed, blocked by environment |

Notes on CH-05: the outcome of Mira's mission depends on the MOCK seed (`MockData.MissionSeed`), so the script checks only what holds for either outcome (attempts rose; successes did not fall or exceed attempts). The script dismisses the result cards before hiring, because they cover the tab bar.

## Other runs this pass (same commit)

| Command | Result |
|---|---|
| `dotnet build game` | 0 errors |
| `godot --headless --path game --import` | Ran (known harmless EditorSettings error) |
| `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` | 238 passed, 0 failed, 0 skipped |
| All other 12 scripts in `tests/integration/` | Each `RESULT: PASS` |

## Not executed

- CH-08..CH-11 as listed: spec undefined, not built, or no device.
- A negative run of `characters_flow.gd` (proving each check can fail) was not done: it would need a production change, which this pass may not make.

## Findings

None.

## Added by the implementer, 2027-01-01 (names match portrait gender)

Not part of pass 2026-12-29 #1. `tests/integration/character_gender.gd` (headless, nothing drawn; run with `godot --headless --path game --script "$PWD/tests/integration/character_gender.gd"`):

| ID | Purpose | Expected (source) | Status |
|---|---|---|---|
| CG-01 | The data files are valid | At least 40 male and 40 female first names, none in both lists; `portrait_gender.json` has ids 1..54 with a value M or F; ids 1-27 F and 28-54 M (owner, 2027-01-01) | Passed (headless) |
| CG-02 | The six starting roster characters | Each first name is from the list matching its portrait (owner, 2027-01-01) | Passed (headless) |
| CG-03 | The hire candidates | Same check | Passed (headless) |

The per-seed checks (many seeds, every portrait, determinism, no repeats) are Core xUnit: `CharacterGeneratorTests` and `CharacterDataFileTests`. Portrait genders other than the ChatGPT sets are unverified image-model readings; a check against the pictures themselves is the owner's.

## Added by the implementer, 2027-01-01 (roles removed; 2 characters and 160 gold by default)

Owner statements of 2027-01-01 (verbatim in [`../features/characters.md`](../features/characters.md) and [`../features/new-game.md`](../features/new-game.md)). `tests/integration/no_roles.gd` (headless, nothing drawn; run with `godot --headless --path game --script "$PWD/tests/integration/no_roles.gd"`). The scan looks at every label under a character for the old MOCK role pool (Pickpocket, Burglar, Strong-arm, Lookout, Fence) plus Enforcer, as whole words; status lines that name a mission ("Busy: Pickpocket in Market") and the reason band are skipped, because a mission name is not a role.

| ID | Purpose | Expected (source) | Status |
|---|---|---|---|
| NR-00 | The scan works | It reports "Burglar · Idle", "Fence" and "strong-arm" but not "Pickpocketing 2" or "Thievery 3" | Passed (headless) |
| NR-01 | Guild rows | No role word in any label; every row has a `StatusLabel` holding the status alone (no "role · status", no `RoleStatusLabel`) (owner, 2027-01-01) | Passed (headless) |
| NR-02 | Level-up screen header and the whole screen | No role word | Passed (headless) |
| NR-03 | Hires cards | No role word, no `RoleLabel` | Passed (headless) |
| NR-04 | Mission dialog character rows | No role word; the detail line is only the counting skills ("Thievery 3"); a character with none has no detail line (hidden) | Passed (headless) |

The target picker rows (Call in Hit) and the intel 5 rival characters list are checked in `victory_and_targets.gd` VT-05 (the detail is exactly the guild name) and `events_and_intel_ui.gd` EI-02 (`CharacterGuild` is exactly the guild name). The Core side (no `Role` member on `GuildMember`, `HireCandidate`, `HirePool`, `VisibleCharacter`, `CharacterIdentity`; defaults 2 and 160 for the player and every rival; Gather Information for 1, 2 and 3 recruits over 300 seeds) is xUnit `NoRolesAndStartDefaultsTests`.

Changes to existing scripts in the same pass, all following the owner statements and not weakening a check: `lists_screens.gd` LS-02, `level_up_flow.gd` LU-03, `mission_dialog.gd` MD-04 and MD-05, `mission_play.gd`, `mission_resolution_flow.gd`, `guild_roster_flow.gd` (`RoleStatusLabel` became `StatusLabel`, the role part of the expected text is gone); `new_game_settings.gd` NGS-02, NGS-07 and NGS-11, `new_game_ui.gd` NGU-03 and `lose_condition.gd` LC-01, LC-11 and LC-14 (defaults 2 characters, 160 gold). Scripts written for four starting characters or 1,240 gold now ask for them explicitly: the start helpers of `rivals_flow.gd`, `notice_tap.gd`, `events_and_intel_ui.gd`, `victory_and_targets.gd` and `rivals_performance.gd` call `SetRecruits(4)`, and `district_rewards_flow.gd` uses the new DEBUG `DebugNewGameWith(seed, 1240, 4)`. The legacy MOCK start (six MOCK characters, no New Game) keeps its rivals at 4 characters and 1,240 gold (`MockData.LegacySettings`), so every screen script built on it is unchanged. `travellers_hearth_flow.gd` uses the second Hearth-start seed (37), see TH-08 in [section-types-and-yields.md](section-types-and-yields.md).

Known, not caused by this change: `rivals_performance.gd` RP-02 ("planner handled the days") fails on `hermes` before this change as well (`PlannerStats` reports days=31 after 365 days); not fixed here.

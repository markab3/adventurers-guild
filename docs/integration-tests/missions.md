# Integration tests: missions

Pass 2026-12-27 #1, on `hermes` at `a63c08e`. Spec: [missions.md](../features/missions.md), REQ-001, REQ-002, REQ-003 in [requirements.md](../spec/requirements.md).

**Status: cases written, none executed.** The spec now defines REQ-001 to REQ-003 (PR #5 merged), but the repo has no implementation to drive: `src/AdventurersGuild.Core` holds only `Greeter.cs`, `game/` only `Main.cs` and the main scene, and a search of `src`, `game` and `tests` for mission, pickpocket, control, intel and assignment code finds nothing. An automated test would have to invent the API (class and method names, how control and skill are stored), which the card forbids. No finding is raised: unimplemented code is not a defect.

Baseline run: `dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`: 1 passed, 0 failed, 0 skipped (the Greeter placeholder only).

## Cases

| ID | Purpose | Preconditions | Steps | Expected (source) | Observed / Status |
|---|---|---|---|---|---|
| MI-01 | A Pickpocketing-1 character can be assigned to Pickpocket in the market at the lowest control | A guild with a character with Pickpocketing level 1; market district at its lowest control value | Assign the character to the Pickpocket mission in the market | Assignment is accepted (REQ-001) | Not executed: no mission/assignment code exists |
| MI-02 | Pickpocketing level 0 is not eligible | Same, character has Pickpocketing level 0 | Try to assign to Pickpocket in the market | Rejected (missions.md: "level 1 or more"; the level-0 boundary follows from that wording) | Not executed: no code |
| MI-03 | Pickpocket needs no minimum control, also at higher control | Pickpocketing-1 character; market at several control values | Assign at each value | Accepted at every control value (REQ-001) | Not executed: no code |
| MI-04 | Pickpocket is offered in the market only | Pickpocketing-1 character | Try to assign to Pickpocket in another district type | TBD: the spec names the market only as the example and does not say other districts are barred | Not executed: spec undefined and no code |
| MI-05 | Shakedown gated by high control | Control values below, at and above "high" | Try to start Shakedown at each value | Refused below, allowed at or above (REQ-002) | Blocked: the value of "high" is TBD in the spec, and no code |
| MI-06 | Success chance is monotonic in control and intel | Two districts equal except control (then intel) | Compare success chance | Higher control (or intel) is not lower (REQ-003) | Blocked: formulas TBD, and no code |
| MI-07 | Phone UI to assign a character to a mission | App on a phone | Open the roster, pick a character and a mission | Not specified (no UI spec) | Not executed, blocked by environment (no device or emulator) and spec undefined |

MI-01 to MI-03 become automatable as plain xUnit tests in `tests/AdventurersGuild.Core.Tests` as soon as Core has an eligibility rule (docs/testing.md, "Game rules are pure logic").

## Findings

None.

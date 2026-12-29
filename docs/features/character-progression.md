# Character Progression

**Status:** Draft

## Summary

How characters gain levels and skills, and the level-up screen. Owner statements of 2026-12-28 are recorded verbatim; every interpretation is marked "chosen, owner may change". No mission resolution exists, so nothing earns levels in play yet. **Built so far (2026-12-28): the rules as pure logic in `src/AdventurersGuild.Core` (`Progression.cs`, `Skills.cs`, data in `Data/skills.json`) with unit tests. No screen, Guild button or DEBUG control exists yet (later cards).**

## Owner Statements

- Levels and counts (owner, 2026-12-28), verbatim: "Characters have a level and a running count of missions attempted and missions successfully completed. Characters gain a level when they successfully complete missions, scaling per fibbonacci sequence. So to gain a level at level 1, successfully complete 1 mission. To gain the next level, you must successfully complete 2. Then 3, 5, 8, 13, 21, 34, 55. Repeat at 55, but realistically I don't think it will get to that point in a game."
- Level-up screen (owner, 2026-12-28), verbatim: "When a character earns a level, put a button with a green upward arrow on their profile row in the guild screen that lists characters. Clicking that button opens a screen that shows the information from the listing at the top and then lists all skills below. Skills have up to three levels. Show a circle for each level next to each skill and fill in with dark blue if the character already has that skill at that level. Click on a skill name to level it up. Have save and cancel buttons pinned to the bottom of the screen."
- Skill requirements (owner, 2026-12-28), verbatim: "Skills have a stat basis. To take the first level in a skill you must have 10 in the relevant stat. Second requires 13, third 16. You have to take level 1 before level 2 before level 3 of course."

The skill list with stat basis is in [characters.md](characters.md).

## Requirements Satisfied

REQ-008, REQ-009, REQ-010, REQ-011

## Behaviour

### Earning a level

Owner-stated: a character gains a level by successfully completing missions, following 1, 2, 3, 5, 8, 13, 21, 34, 55 and then repeating at 55. Table and chosen readings (counted since the previous level-up, start at level 1, no maximum level): [characters.md](characters.md) "Levels and mission counts".

Chosen, owner may change: each level earned adds one **pending level-up** to the character. A pending level-up is spent by taking one skill level (one click on one skill) on the level-up screen. Reason: the owner did not say how many skill levels a level grants.

### The level-up button

Owner-stated: when a character earns a level, a button with a green upward arrow appears on the character's row in the Guild screen. Chosen, owner may change: the button stays visible while the character has one or more pending level-ups (unspent level-ups stay pending) and disappears when none are left. See [guild-roster.md](guild-roster.md).

### The level-up screen

Owner-stated: tapping the button opens a screen that shows the information from the Guild listing at the top and all skills below. Each skill has up to three levels, shown as a circle per level next to the skill, filled dark blue where the character already has that level. Clicking a skill's name levels it up. Save and Cancel buttons are pinned to the bottom of the screen.

Chosen, owner may change:

- Top: the same content as the Guild listing row (portrait, name, role, status, wage, six stat scores), plus the number of pending level-ups.
- Skills: one row per skill of the 24-skill list, with its stat basis. Three circles per row, outline only for levels not held, dark blue fill for held levels.
- A click on a skill name takes its next level if all hold: the character has a pending level-up not yet used on this screen; the lower skill levels are held; the stat is at least 10 / 13 / 16 for skill level 1 / 2 / 3; the skill is below level 3. The circle fills at once, as a pending change.
- A skill that fails a rule is greyed with the reason shown, in the same style as the ineligible rows in the mission dialog (for example "Needs Dex 13 (has 11)").
- Changes are staged. **Save** commits them (skill levels updated, pending level-ups reduced by the number spent) and closes the screen. **Cancel** discards them and closes it. Both buttons stay on screen at the bottom while the skill list scrolls.

### Debug control (temporary)

Mission attempt and success counts have no source until the owner decides mission resolution (see [missions.md](missions.md)). So the level-up flow can be exercised, debug builds carry a clearly labelled **DEBUG** control that records one mission attempt on a character and optionally one success. It does not resolve missions, calculate success or give rewards. It must not exist in release builds and is to be removed once mission resolution exists.

## Logic (built, Core)

- `SkillCatalogue`: the 24 skills and their `Stat` (enum Str, Dex, Con, Int, Wis, Cha) read from `src/AdventurersGuild.Core/Data/skills.json`, embedded in the assembly. The list is data, not code.
- `LevelThresholds.SuccessesNeeded(level)`: 1, 2, 3, 5, 8, 13, 21, 34, 55 for levels 1 to 9, then 55 for every later level (chosen reading, see characters.md).
- `CharacterProgression` (immutable): level, missions attempted, missions succeeded, successes since the last level-up, pending level-ups, skill levels (0 to 3, by skill name). `RecordMission(success)` adds one attempt, and on success one success; reaching the threshold gives one level, one pending level-up and restarts the count. One success counts once, so one call never gives two levels; unspent pending level-ups accumulate. `NewHire()` is level 1 with all counts 0.
- `SkillRules.CanTake(scores, character, catalogue, skill)` returns allowed, or a reason. Reason order (chosen): unknown skill; `Already at level 3`; `Needs Dex 13 (has 11)` (stat for the next level: 10, 13, 16); `No pending level-up`. The stat comes before "no pending" so a skill's own restriction still shows when nothing can be spent. `CanTakeLevel` adds, for an explicit level, `Needs Stealth 1 first` (previous level not held) and `Already has Stealth 2`. `Take` spends one pending level-up and raises that skill by one level.
- `LevelUpDraft` (Save/Cancel): `Take` stages choices against the pending level-ups without changing the character; `Commit()` (Save) returns the progression with all choices applied; `Cancel()` drops them and returns the original. Staging more than the pending count is refused. Undoing a single staged choice is not supported (open question). A committed or cancelled draft is closed.
- Pickpocket eligibility (`MissionEligibility`) uses Thievery level 1 or more (chosen, replaces the owner's earlier Pickpocketing, see missions.md).
- Generated recruits (`HireGenerator` with a `SkillCatalogue`): owner (2026-12-28) level 1 with ONE random skill at level 1 that their stats allow (stat 10 or more in the skill's stat; Con has no skill). A recruit whose five skill stats are all below 10 gets no skill. The MOCK stat values stay MOCK. Stats never change after generation (owner: no stat growth); nothing in the logic modifies `AbilityScores`.

## Data

Character fields: see [data-model.md](../design/data-model.md) "Character progression".

## Edge Cases

TBD. Owner-stated only: levels are taken in order, at most three levels per skill.

## Open Questions

Not decided by the owner; do not invent answers. Details in [open-questions.md](../notes/open-questions.md) item 1f:

- How many skill levels each character level gives (chosen: one)
- Resolved by the owner (2026-12-28): stats are static after generation, so no stat growth exists and a stat never drops below a skill requirement
- Starting level and skills: owner (2026-12-28) level 1 with one random allowed skill; level 2 recruits with an extra skill from some districts is future work
- Level cap (none chosen)
- What counts as a mission attempt
- Pickpocketing versus Thievery (skill list conflict)
- How a mission succeeds or fails
- Whether a staged skill click can be undone before Save

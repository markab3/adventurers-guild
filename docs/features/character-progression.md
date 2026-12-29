# Character Progression

**Status:** Draft

## Summary

How characters gain levels and skills, and the level-up screen. Owner statements of 2026-12-28 are recorded verbatim; every interpretation is marked "chosen, owner may change". No mission resolution exists, so nothing earns levels in play yet. Spec only, nothing built.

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

## Data

Character fields: see [data-model.md](../design/data-model.md) "Character progression".

## Edge Cases

TBD. Owner-stated only: levels are taken in order, at most three levels per skill.

## Open Questions

Not decided by the owner; do not invent answers. Details in [open-questions.md](../notes/open-questions.md) item 1f:

- How many skill levels each character level gives (chosen: one)
- How stats grow, and whether a stat must stay at or above a skill's requirement
- Starting level and starting skills (chosen: level 1; skills of new characters not decided)
- Level cap (none chosen)
- What counts as a mission attempt
- Pickpocketing versus Thievery (skill list conflict)
- How a mission succeeds or fails
- Whether a staged skill click can be undone before Save

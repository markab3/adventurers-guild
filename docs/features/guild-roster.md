# Guild Roster

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- The guild has a roster of characters of the typical fantasy thieves guild variety: Pickpockets, Burglars, Strong-arms etc.
- Screens (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen that just lists out all your characters; a screen listing available hires (this changes every month - base is 3 randomized candidates with possibly more from areas under your control)".
- Level-up button and screen (owner, 2026-12-28), verbatim: "When a character earns a level, put a button with a green upward arrow on their profile row in the guild screen that lists characters. Clicking that button opens a screen that shows the information from the listing at the top and then lists all skills below. Skills have up to three levels. Show a circle for each level next to each skill and fill in with dark blue if the character already has that skill at that level. Click on a skill name to level it up. Have save and cancel buttons pinned to the bottom of the screen." Full statements in [character-progression.md](character-progression.md).

## Requirements Satisfied

REQ-009 to REQ-011 (via [character-progression.md](character-progression.md)); REQ-015 to REQ-018 (via [guild-finances.md](guild-finances.md))

## Behaviour

- Every character in the roster and every hire candidate has a random name and portrait given at creation (owner, 2026-12-28, see [characters.md](characters.md)). The starting MOCK roster and the monthly hire candidates both use the Core `CharacterGenerator`. Candidate portraits (and names) avoid those of the current roster and of each other while unused ones remain (chosen, owner may change). Hiring keeps the candidate's name and portrait.
- Level-up button (owner-stated; built 2026-12-28, headless tested only). When a character earns a level, their row in the Guild screen shows a button with a green upward arrow. Tapping it opens the level-up screen for that character. Chosen, owner may change: the button stays while the character has pending level-ups. Each row also shows the character's level and missions attempted and succeeded (chosen: one line under the role and status), and in debug builds a DEBUG control to record an attempt or a success. See [character-progression.md](character-progression.md) "Built UI".
- Guild gold, hiring cost and month-end wages (owner, 2026-12-29), verbatim: "If it is not already implemented I want to implement the actual data behind your guild. I want to have the gold that you have in your coffers be an actual value and when you hire someone it should decrease from the available gold. At the end of the month it should deduct the amount that your characters demand. If you don't have enough gold to pay everyone, pick a character at random and drop them from the list until you can afford to pay everyone you have" Full behaviour and the chosen interpretations: [guild-finances.md](guild-finances.md), [monthly-cycle.md](monthly-cycle.md).
- Hiring costs the candidate's fee (MOCK value shown on the Hires screen), deducted once from the guild's gold when the hire succeeds; a hire the guild cannot afford is refused with the exact shortfall and nothing changes (built in Core 2026-12-29; interpretation chosen, owner may change). The Hire button is disabled with "Not enough gold (need N)" above it and the Hires header shows the guild's gold (built 2026-12-29, [guild-finances.md](guild-finances.md) "UI"). The hired character joins the roster with the candidate's name, portrait, stats, skills and wage.
- Characters can leave the roster at month end: when gold cannot pay everyone, random characters are dropped until the rest can be paid (owner, 2026-12-29). The roster can become empty. Dropped characters are gone for good.
- Everything else: TBD.

## Data

The roster is owned by the Core `GuildState` (characters with their wages and statuses; see [guild-finances.md](guild-finances.md) and [data-model.md](../design/data-model.md) "Guild state").

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Number of characters (cap, starting roster)
- How characters are recruited (recruitment opportunities come from slum sections; mechanism TBD)
- Character removal, death or other departure (dropping at month end for lack of pay is owner-stated; anything else is TBD)
- Real hire fee and wage values, starting gold (MOCK), see [guild-finances.md](guild-finances.md)

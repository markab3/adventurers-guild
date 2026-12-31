# Guild Roster

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- The guild has a roster of characters of the typical fantasy thieves guild variety: Pickpockets, Burglars, Strong-arms etc.
- Screens (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen that just lists out all your characters; a screen listing available hires (this changes every month - base is 3 randomized candidates with possibly more from areas under your control)".
- Level-up button and screen (owner, 2026-12-28), verbatim: "When a character earns a level, put a button with a green upward arrow on their profile row in the guild screen that lists characters. Clicking that button opens a screen that shows the information from the listing at the top and then lists all skills below. Skills have up to three levels. Show a circle for each level next to each skill and fill in with dark blue if the character already has that skill at that level. Click on a skill name to level it up. Have save and cancel buttons pinned to the bottom of the screen." Full statements in [character-progression.md](character-progression.md).

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Owner Statement: character location (2026-12-30, verbatim)

> "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission."

Readings (chosen, owner may change; [intel-levels.md](intel-levels.md) interpretations 12 and 13): every roster character has a location (a district id); starting characters and hires start in the Headquarters district; the location changes to the mission's district when a mission STARTS and stays after it ends until the next mission; wounded and imprisoned characters keep theirs. **Location built as Core logic 2026-12-30 and the Guild screen text built 2026-12-30 ([intel-levels.md](intel-levels.md) "Built: the UI"; headless tested, not tested on a device).** The Guild screen shows "In <district>" on each character row (the roster rows; chosen: one text under the status line, "In <district> · <mission>" while on a mission). Built.

## Requirements Satisfied

REQ-020 (via [new-game.md](new-game.md)); REQ-009 to REQ-011 (via [character-progression.md](character-progression.md)); REQ-015 to REQ-018 (via [guild-finances.md](guild-finances.md)) REQ-051, REQ-052 (location, via [intel-levels.md](intel-levels.md)).

## Behaviour

- Every character in the roster and every hire candidate has a random name and portrait given at creation (owner, 2026-12-28, see [characters.md](characters.md)). The starting MOCK roster and the monthly hire candidates both use the Core `CharacterGenerator`. Candidate portraits (and names) avoid those of the current roster and of each other while unused ones remain (chosen, owner may change). Hiring keeps the candidate's name and portrait.
- Level-up button (owner-stated; built 2026-12-28, headless tested only). When a character earns a level, their row in the Guild screen shows a button with a green upward arrow. Tapping it opens the level-up screen for that character. Chosen, owner may change: the button stays while the character has pending level-ups. Each row also shows the character's level and missions attempted and succeeded (chosen: one line under the role and status), and in debug builds a DEBUG control to record an attempt or a success. See [character-progression.md](character-progression.md) "Built UI".
- Guild gold, hiring cost and month-end wages (owner, 2026-12-29), verbatim: "If it is not already implemented I want to implement the actual data behind your guild. I want to have the gold that you have in your coffers be an actual value and when you hire someone it should decrease from the available gold. At the end of the month it should deduct the amount that your characters demand. If you don't have enough gold to pay everyone, pick a character at random and drop them from the list until you can afford to pay everyone you have" Full behaviour and the chosen interpretations: [guild-finances.md](guild-finances.md), [monthly-cycle.md](monthly-cycle.md).
- Hiring costs the candidate's fee (MOCK value shown on the Hires screen), deducted once from the guild's gold when the hire succeeds; a hire the guild cannot afford is refused with the exact shortfall and nothing changes (built in Core 2026-12-29; interpretation chosen, owner may change). The Hire button is disabled with "Not enough gold (need N)" above it and the Hires header shows the guild's gold (built 2026-12-29, [guild-finances.md](guild-finances.md) "UI"). The hired character joins the roster with the candidate's name, portrait, stats, skills and wage.
- Characters can leave the roster at month end: when gold cannot pay everyone, random characters are dropped until the rest can be paid (owner, 2026-12-29). The roster can become empty. Dropped characters are gone for good.
- Starting roster (owner, 2026-12-29, statement above; built in Core, REQ-020): every guild, the player's and each rival's, starts with four characters at level 1 with random stats and one random legal level 1 skill each ("random skills" is read as each character having a random skill, chosen), with a random name and a portrait that is not repeated across all 16 starting characters. The running game still shows the MOCK six-character roster on the Guild screen until the New Game wiring card connects the generated characters ([new-game.md](new-game.md)).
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
- Real hire fee values and starting gold (MOCK); wages are the owner formula since 2026-12-30 (20 + 5 per level past 1), see [guild-finances.md](guild-finances.md)

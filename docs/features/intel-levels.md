# Intel Levels, Notices and Character Location

**Status:** Specified 2026-12-30 (DOCS ONLY, nothing of it is built; card "Record intel levels 1 to 5 and character locations"). Every reading below is chosen, owner may change, and is labelled as such; only the quoted sentences are owner statements.

## Summary

The owner defined five intel levels per district and said that characters are always in a district. This file records both verbatim, then the readings chosen to make them buildable, then the rules that follow (what each level shows, when notices are raised, where characters are). Where an earlier chosen rule said otherwise it is marked superseded in its own file.

## Owner Statement: intel levels 1 to 5 (2026-12-30, verbatim)

> "Intel level 1: Who has control of a district
> 2: get notifications when a rival operation happens there but not what or who
> 3: notifications when a rival operation happens and what it is but not who
> 4: notifications of rival missions what and who
> 5: all rival missions plus rival holdings and characters in the district"

## Owner Statement: character location (2026-12-30, verbatim)

> "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission."

## Owner Statement: notices at completion (2026-12-30, later, verbatim)

> "I would rather the notice come at completion. You always get a message if it fails too (who and what)"

## Earlier owner statements that still apply

- Gathering intel raises the level: a successful Gather Intel gives +1 (the +1 was chosen earlier and approved by the owner, [new-game.md](new-game.md)).
- Intel does not decay (owner, 2026-12-29: "It doesn't necessarily need to decay though"). Enemy guilds can lower intel with certain missions (owner; which missions and how much is not defined and NOT built; `WorldState.LowerIntel` exists, nothing calls it).
- Call in Hit: "Eliminate an enemy agent." Root Out Enemy Holding: "Attempt to remove an enemy's holding from a district." ([missions.md](missions.md)).

## Interpretations (chosen, owner may change; NONE is an owner statement)

1. **Scale.** Intel runs 0 to 5, the owner's five levels. The earlier MOCK cap of 6 pips becomes 5 (the intel pips in the action pane draw five). The player's intel in every district starts at 0. A level includes everything the lower levels give.
2. **Level 1.** Shows the controlling guild of the district: the existing rule (owner and last-known snapshot, [city-map.md](city-map.md), [new-game.md](new-game.md)).
3. **"Rival operation".** A mission run by another guild (a rival guild; the future constabulary too, which is open) in that district. The guild's own missions never notify it.
4. **When a notice is raised: at COMPLETION.** When a rival mission completes (its timer ends and it resolves), every other guild whose intel in that district is 2 or more AT THAT MOMENT receives one notice. Nothing is raised when a mission starts (the first reading, "at the start", is superseded by the owner's later statement above). A notice does not say whether the operation succeeded.
5. **Notice text by level (wording chosen).**

| Intel in the district | Notice | Says |
|---|---|---|
| 0 or 1 | none (except failure, below) | |
| 2 | "A rival operation took place in <district>." | where only |
| 3 | "A rival ran <mission> in <district>." | where and what |
| 4 | "<guild> ran <mission> in <district>." | where, what and who |
| 5 | Same text as level 4, plus the pane (below) | where, what, who, and the district's contents |

6. **FAILURE always notifies.** When a rival mission FAILS (any failure outcome, Clean Getaway included), every other guild receives "The <guild> failed <mission> in <district>." naming WHO (the guild), WHAT (the mission) and the district, whatever its intel in that district, even 0. The message does not name the outcome (killed, captured and so on) and says nothing about the characters involved. A guild that would also receive a level 2 to 5 notice for the same completion gets ONE entry: the failure message (it carries who and what). The failure message is the owner's "who and what"; that it applies at intel 0 and that it hides the outcome is chosen.
7. **Level 5 pane.** In the district's action pane the player at intel 5 sees the rival holdings (kind, owner), the rival characters present (name, guild, portrait, role) and all rival missions currently running in that district. Running missions are visible information at level 5 (chosen), they do not raise a notice when they start. How the pane lays this out is open ([open-questions.md](../notes/open-questions.md) item 1q).
8. **Visibility of holdings and characters: ONLY at intel 5.** This SUPERSEDES the earlier chosen rule that intel 1 reveals holdings for targeting ([missions.md](missions.md), [open-questions.md](../notes/open-questions.md) item 1p). Level 1 shows only who controls the district.
9. **Targeting.** Root Out Enemy Holding needs intel 5 in the district to list valid targets (otherwise the mission is locked "Need intel 5 here"). Call in Hit targets ONE enemy CHARACTER located in the district and needs intel 5 to list them (locked "Need intel 5 here" otherwise). This SUPERSEDES the earlier chosen Call in Hit rule (kill a random character of a guild present in the district). A character killed by Call in Hit leaves their guild; a guild left with no characters is eliminated (as built, [victory-and-rivals.md](victory-and-rivals.md)).
10. **Rivals use the same levels** for their own knowledge: a rival learns of the player's (and the other rivals') operations and failures only at the same levels and by the same rules, and sees holdings and characters only in districts where its own intel is 5. Rival notices feed its planner as information, not as UI. What the planner does with them is open.
11. **Events log.** Notices are queued in an Events log for the receiving guild and the player's are shown as a short toast. The player's own mission results are NOT in it (they have result cards). Rival operation notices, rival failure messages and the player's own loss notices (a rival destroyed your holding or killed your character, from the earlier decision in [missions.md](missions.md)) are. Toast duration, log screen and spam handling are open.
12. **Character location.** Every character (the player's and the rivals') has a location, a district id. A new character starts in its guild's Headquarters district (hires too). A character moves to the mission's district when the mission is STARTED (chosen: immediately, no travel time) and stays there after the mission ends until its next mission. A character on a mission is in that district for as long as it runs. Wounded and imprisoned characters keep their location (chosen). Killed characters and the characters of an eliminated guild are removed.
13. **Where location is shown.** The player's Guild screen shows "In <district>" on each character row (and the roster rows, [guild-roster.md](guild-roster.md)). A rival's characters are visible only at intel 5 in that district (item 7).
14. **Gather Intel and caps.** +1 per success up to the cap 5; a rival's successful Gather Intel does the same for it.

## Requirements Satisfied

REQ-050, REQ-051, REQ-052 (see [requirements.md](../spec/requirements.md))

## Data

`GuildMember.LocationDistrictId`, the intel scale 0 to 5 and the Events log: [data-model.md](../design/data-model.md) "Intel levels, character location and the events log".

## Edge Cases

- A district where the receiving guild has intel 1 or less: no level 2 to 5 notice; a failure message still arrives.
- A guild that is eliminated before the completion receives nothing.
- Intel lowered below a level between two completions changes only later notices (the level counts at the moment of completion).

## Open Questions

Not decided by the owner; do not invent answers. Full list in [open-questions.md](../notes/open-questions.md) item 1q: whether notices should come at the start as well, toast and log behaviour, travel time, whether wounded or imprisoned characters move, what rival notices mean for the planner, the cap of 5 and the MOCK pips, whether the constabulary's operations notify, how intel lowering works, how the level 5 pane is shown, notification spam handling.

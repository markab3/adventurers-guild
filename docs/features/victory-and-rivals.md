# Victory and Rivals

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements (verbatim)

> Yes there are other guilds. You are competing with them to take control of the whole city. Destroy all other guilds, have control over all districts, or have enough control over the city government to win.

> Computer plays them.

> If you can't pay your characters they might leave at the end of the month. (see [monthly-cycle.md](monthly-cycle.md))

> Put government control off for now.

Lose condition as stated by the owner: you lose when you have no characters OR no holdings (buildings). Either one alone loses.

Owner statement (2026-12-29), the no-characters half, verbatim:

> "Add the lose condition for the situation where you run out of characters. If you hit that point it should show a popover thing that says, "You no longer have any more characters and your guild is dissolved." Have an OK button and when you press it it goes back to the main menu"

## Rival Guilds

- Other guilds exist and compete with the player's guild for control of the whole city.
- The other guilds are played by the computer.
- Start (owner, 2026-12-29, statement below; built): the player plus the three existing MOCK rival guilds (Crimson Hand, Silver Serpents, Iron Syndicate; "The number of enemy guilds is fine"). Every guild starts the same way: four level 1 characters, one territory (a random district, never shared) and one holding, its headquarters in that territory. Rival gold is not modelled yet (specified 2026-12-30, [rival-ai.md](rival-ai.md)). See [new-game.md](new-game.md).
- The player only sees who holds a district once they have intel there (chosen: level 1); see [city-map.md](city-map.md).
- The number of enemy guilds is a New Game setting (owner, 2026-12-29, later, [new-game.md](new-game.md); chosen range 1 to 5, default 3, with two more MOCK rivals, Ashen Lanterns and Gilded Knives). Enemy guilds can lower your intel in a district by performing "those particular missions" (owner): which missions and how much is TBD; Core `WorldState.LowerIntel` exists, nothing calls it.
- Rivals act (built 2026-12-30, card "Computer player"): once per game day each rival starts missions with its available characters and tries to raise control in the districts with the best income (Income strategy; the owner's rival goals of 2026-12-30, below and in [rival-ai.md](rival-ai.md)). Their territories can change and so can the player's, apart from headquarters districts, which they never target. Whether rivals have holdings other than a headquarters: TBD. Since the card "Rival debug view" (2026-12-30) the map shows a changed district only through the intel rules, the player never sees a rival goal or mission, and the DEBUG panel (debug builds) lists each rival with goal, gold, characters, districts and missions ([rival-ai.md](rival-ai.md)).
- The owner's missions refer to enemy holdings, agents and missions in districts (Root Out Enemy Holding, Call in Hit, Patrol, Tail Agent; see [missions.md](missions.md)). The owner did not describe how rivals hold districts beyond that.

## Rival goals (owner statement 2026-12-30, verbatim)

> "Rivals should have a randomly assigned goal - Territory - seeking to win by maximizing number of controlled districts
> Domination - eliminate other guilds
> Income - maximum income
> Influence - gain influence with city government
>
> Goal is not revealed to the player
>
> Rivals should seek to make sure all characters are busy at all times, prioritizing missions that further their goal. Just implement income for now - computer player attempts to control territories for the maximum income"

Built 2026-12-30 (card "Computer player", Income strategy only; the other goals use it as a placeholder, see [rival-ai.md](rival-ai.md)). The interpretations (goal storage, never shown, only Income implemented with the other goals using it as a placeholder, rivals always busy, same mission rules, rival gold and income, zero-sum control, elimination) are all **chosen, owner may change** and are listed in [rival-ai.md](rival-ai.md). The Influence goal has no behaviour: government control is deferred ("Put government control off for now") and there is no city government mechanic. The win condition text below is unchanged; the win condition is not built.

## Constabulary (2026-12-30)

The owner described a constabulary that "works like a rival guild but without territory" (verbatim in [constabulary.md](constabulary.md)). Docs only, nothing built. The win condition text below is unchanged: whether the constabulary counts as one of "all other guilds", and whether it can be destroyed, is an open question ([open-questions.md](../notes/open-questions.md) item 1o).

## Win Conditions (active)

Any one of:

1. Destroy all other guilds.
2. Have control over all districts.

What "destroy" means for a guild, and what "control over" a district means numerically (the territory threshold is TBD, see [city-map.md](city-map.md)): TBD.

## Lose Conditions

- You have no characters, or
- You have no holdings (buildings).

Either one alone loses. Any grace period or warning, and exactly what counts as a holding (HQ, storehouses, other buildings; see [guild-assets.md](guild-assets.md)): TBD.

### No characters: BUILT (2026-12-29, REQ-019; headless tested, **not tested on a device**)

Built exactly as the owner statement above, with these choices (chosen, owner may change):

- **When.** `GuildState.IsDissolved` becomes true when the roster has zero characters after the game has started: it is checked after every roster change that removes someone (month-end drops now; any future removal). It never reverts. `GuildState.Dissolved` is raised exactly once. A roster that is created empty is not a loss until a change empties it (the MOCK roster is never empty). Wounded, imprisoned and busy characters still count as characters.
- **Game over state.** When the guild dissolves: the game clock is forced to Paused and `TimeState` is locked, so the Pause, Play and 2x buttons change nothing; running missions are discarded with no result and no reward (`MissionRunner` clears them and refuses to start or advance anything); `MonthEnd` does no further processing; `GuildState.TryHire` refuses with `HireOutcome.GameOver`. The map and tabs are covered by the popover's scrim, so touches do not reach them.
- **The popover.** A modal stone panel centred over everything, behind a dark scrim that stops every touch, with the owner's sentence exactly (`You no longer have any more characters and your guild is dissolved.`) and one **OK** button (56 px high, at least 44). It appears **after** any month-end or mission result card has been dismissed: the month-end card that dropped the last character is shown first (it says `The guild has no characters left.`), then the popover when it is dismissed. With no card showing (the DEBUG control) it appears at once.
- **OK** goes to the main menu: the only menu is the Underhanded Empire title screen (New Game and Continue Game as before). Continue Game stays a no-op. **New Game then starts a fresh game**: gold, roster, the clock back to 1 January 1312, running missions, the hire list and results all reset.
- **Android back button** does nothing while the popover shows (`SceneTree.QuitOnGoBack` is switched off and restored when the scene leaves). Not tested on a device.
- **DEBUG (debug builds only, marked for removal):** two buttons at the end of the Hires list, `Keep one` and `Empty roster`, remove characters through the guild's own `RemoveCharacter` so the path can be tried on a phone; the DEBUG set-gold control reaches the same state through a month end (gold 0).
- **Not built:** the no-holdings half. Holdings are not modelled (the Holdings tab is MOCK), so that condition stays TBD. Update 2026-12-30 (chosen, owner may change): a Storehouse and a Safehouse, once the Establish missions create them, are holdings of the guild ([guild-assets.md](guild-assets.md)) and count for this condition; the condition itself stays unbuilt. A Killed character is removed from the roster permanently ([mission-resolution.md](mission-resolution.md)), so it can empty the roster and trigger the no-characters loss above.
- Code: `GuildState.cs`, `MissionRunner.cs`, `MonthEnd.cs`, `TimeState.cs` (Core, xUnit `DissolveTests.cs`); `Main.cs`, `DissolvedPopover.cs`, `ResultToasts.cs` (game). Test record: [victory-and-rivals.md](../integration-tests/victory-and-rivals.md).

## Deferred

The owner first listed a third win condition, "have enough control over the city government to win", then said: "Put government control off for now."

It is DEFERRED and is not an active win condition. Nothing about government control is designed here. Blackmail, Bribe Guards and Assassinate Official are NOT linked to government control; the owner did not say so.

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Requirements Satisfied

REQ-004, REQ-006, REQ-019 (no-characters lose condition), REQ-020, REQ-022 (start and intel, via [new-game.md](new-game.md)), REQ-041 to REQ-044 (rival goals and the computer player, [rival-ai.md](rival-ai.md))

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers (see also [open-questions.md](../notes/open-questions.md)):

- Number and names of rival guilds
- How the computer plays them: only the Income strategy is specified ([rival-ai.md](rival-ai.md)); the Territory, Domination and Influence strategies are TBD
- What it means to "destroy" a guild
- Grace period or warning before a lose condition triggers
- The no-holdings lose condition (holdings are not modelled yet)
- Whether a loss shows a score or summary screen (today: only the popover, then the title)
- Whether save data is kept or wiped when the guild is dissolved (there is no save yet; Continue Game is a no-op)
- Whether the constabulary is one of the "other guilds" to destroy ([constabulary.md](constabulary.md))
- Whether the popover should wait for the month-end card (chosen: yes) or appear over it

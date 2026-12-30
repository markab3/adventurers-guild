# Rival AI

**Status:** Partly built. Written 2026-12-30. Built (card "Rival world rules", 2026-12-30): the rival goal field, rival gold and district income, the control contest and guild-generic missions. NOT built: the computer player itself (the Income strategy, the daily decision pass, determinism of rival play) and the debug panel line; those are the next cards.

## Summary

The owner gave rivals one randomly assigned goal each and said to implement only the Income goal for now. This file records the owner statement verbatim, then the interpretations chosen to make it buildable. **Everything under "Interpretations" is chosen, owner may change; none of it is an owner statement.** All numbers (control gains, district incomes) are MOCK.

## Owner Statement (2026-12-30, verbatim)

> "Rivals should have a randomly assigned goal - Territory - seeking to win by maximizing number of controlled districts
> Domination - eliminate other guilds
> Income - maximum income
> Influence - gain influence with city government
>
> Goal is not revealed to the player
>
> Rivals should seek to make sure all characters are busy at all times, prioritizing missions that further their goal. Just implement income for now - computer player attempts to control territories for the maximum income"

Earlier owner statements that still apply ([victory-and-rivals.md](victory-and-rivals.md), [new-game.md](new-game.md)): the computer plays the other guilds; every guild starts the same way (four characters, one territory); the player needs intel in a district to know who holds it and sees only the last known information, which can diverge from reality; "Put government control off for now."

## Stated by the owner (facts only)

- Each rival has a randomly assigned goal, one of: Territory (win by maximizing the number of controlled districts), Domination (eliminate other guilds), Income (maximum income), Influence (gain influence with city government).
- The goal is not revealed to the player.
- Rivals seek to keep all their characters busy at all times, prioritizing missions that further their goal.
- For now only Income is implemented: the computer player tries to control territories for the maximum income.
- The government control win condition is deferred, so the Influence goal has no behaviour. There is no city government mechanic.

## Interpretations (chosen, owner may change)

1. **Goals.** Four goal kinds: Territory, Domination, Income, Influence. Each rival guild gets one at New Game from the seeded stream (uniform random, repeats allowed). The goal is stored on the rival guild state and saved with the world.
2. **Never shown.** The goal is not shown on the map, in the action pane, on any card or message, or in the New Game settings. It is visible only in the DEBUG panel (debug builds, marked for removal) and in test output.
3. **Only Income is implemented.** Until the other goals are designed, a rival whose goal is Territory, Domination or Influence uses the Income strategy (a placeholder, stated in code, replaced later). Influence has no behaviour of its own.
4. **Always busy.** Every game day each rival guild looks at its characters that are Available (not Busy, Wounded or Imprisoned) and tries to start a mission with them, so its characters are busy all the time whenever anything legal can be started. Preference order: missions that raise control in the district chosen for income (below); otherwise any legal mission that still gets the character busy (Gather Intel, Patrol and similar) so none stays idle.
5. **Same rules as the player.** Rival missions obey the rules the player's do: skill requirements and coverage, team size (`teamMin` plus up to 3 extras), district availability by type or id, `minControl` and similar locks, durations in game days, success chance, failure outcomes, status effects (wounded, captured, killed) and Establish costs ([missions.md](missions.md), [mission-resolution.md](mission-resolution.md)). Rivals have no infamy (infamy is the player's: owner, "your organization", [infamy.md](infamy.md)).
6. **Rival knowledge.** Rivals know the whole map; they need no intel.
7. **Rival gold.** Each rival has gold, starting at the same starting gold as the player (the New Game setting), earning district income at month end exactly as the player does ([guild-finances.md](guild-finances.md)). It would spend 50 on Establish missions only if it ever started them; it does not. Rival wages, hiring and recruits are NOT modelled; rival characters are never dropped for pay.
8. **District income and holding.** The monthly gold income of a district comes from the MOCK table in [section-types-and-yields.md](section-types-and-yields.md). A guild **holds** a district when its control there is at or above the territory threshold (existing, MOCK 50) and is the highest control in that district ([city-map.md](city-map.md)). Income is paid at month end to every guild that holds the district, the player included.
9. **Income strategy.** For each district the rival does not hold, score = (monthly income) divided by (control still needed to hold it: threshold minus current control, at least 1). The rival picks the best reachable district as its current target, assigns control-raising missions there that its available characters can cover and that the district allows, and re-evaluates when the target is held. A district may not be targeted by more of the rival's missions at once than it has available characters. Ties are broken by the seeded Random. The Headquarters district of any guild is never targeted unless it already is the rival's own.
10. **Control from missions.** A mission that raises control adds control for the mission's guild in the mission's district on SUCCESS, by a MOCK amount in the mission data ([missions.md](missions.md)). The gain is taken from the other guilds' control in that district, highest first, floor 0, so total control per district never exceeds 100 (zero-sum). The existing control loss from Fight Broke Out reduces the mission guild's control. The existing `minControl` gating applies to everybody.
11. **Determinism.** Every rival decision uses the injected seeded Random, so a world with the same seed and the same player actions plays out identically (to be tested).
12. **Visibility.** Because rivals really change control, the player's snapshot of a district (intel based, existing) diverges from reality. The snapshot rules do not change. Rival actions are never reported to the player: the owner has not asked for notifications, and Tail Agent and Patrol detection are not built.
13. **Elimination.** A rival with zero characters is eliminated: it stops acting and its territory stays with whatever control it has. The win condition (destroy all other guilds, control all districts) is NOT built.

## Not built, not designed

The Territory, Domination and Influence strategies; rival wages and hiring; rival infamy; notifications; the win condition. See [open-questions.md](../notes/open-questions.md) item 1p.

## Requirements Satisfied

REQ-041, REQ-042, REQ-043, REQ-044 (see [requirements.md](../spec/requirements.md))

## Data

Rival guild state (goal, gold) and the income table: [data-model.md](../design/data-model.md).

## Edge Cases

- No legal mission for an available character: it stays idle that day and is tried again the next game day.
- No reachable district to target: the rival falls back to the "any legal mission" preference.

## Open Questions

[open-questions.md](../notes/open-questions.md) item 1p. Related: [victory-and-rivals.md](victory-and-rivals.md), [constabulary.md](constabulary.md).

## Built so far (card "Rival world rules", 2026-12-30)

World rules in `src/AdventurersGuild.Core`, tested in `tests/AdventurersGuild.Core.Tests/RivalWorldTests.cs`. No rival acts yet.

- **Goal.** `RivalGoal` and `GuildRecord.Goal` (null for the player). Drawn by `NewGameGenerator` AFTER everything else from the seeded stream (one `Next(4)` per rival in guild order), so the characters, territories and hires of a seed are unchanged by it. Tests: deterministic per seed, all four appear, roughly uniform, and no player-facing model has a goal member (a reflection scan of the Core view-side records and a source scan of the map, action pane, card and list scripts, plus a check that any script mentioning the goal sits in a DEBUG-ONLY (REMOVE) block). The goal is stored in the world; there is no save file yet, so "saved with the world" means it lives in `GuildRecord`.
- **Gold.** Every guild has a `GuildState`; a rival's starts at the New Game starting gold. `GuildRecord.Gold`. Rival wages and hiring are not modelled.
- **Control.** `WorldState.ChangeControl(guildId, districtId, delta)` and `HolderOf(districtId)`: see [city-map.md](city-map.md) and [data-model.md](../design/data-model.md). Chosen readings added while building: a tie for the highest control holds nobody; equal controls are taken from in guild list order; if the other guilds hold less than the gain, the rest comes from unclaimed control (so a first gain in an empty district works) and the total still never passes 100.
- **Guild-generic missions.** `MissionRunner` takes an optional guild id (default: the player); one runner per guild. See [mission-resolution.md](mission-resolution.md). `GuildRecord.IsEliminated` is true for a rival with no characters (the player's empty roster stays the GameOver state).
- **Income.** `DistrictIncomeTable` (`Data/district_income.json`) paid at month end to every holder, the player included; rivals' income is never reported. See [guild-finances.md](guild-finances.md).
- **Not changed (flag for the next cards):** `WorldState.OwnerOf` and the map's owner display still follow the START territory list, not `HolderOf`; once rivals gain and lose control they can differ. The map and the district snapshot rules are untouched by this card.

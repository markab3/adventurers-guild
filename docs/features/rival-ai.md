# Rival AI

**Status:** Built, Income strategy only. Written 2026-12-30. Built (card "Rival world rules", 2026-12-30): the rival goal field, rival gold and district income, the control contest and guild-generic missions. Built (card "Computer player", 2026-12-30): the computer player itself, `RivalPlanner` in Core, with the Income strategy for every goal ([Built: the computer player](#built-the-computer-player-card-computer-player-2026-12-30) below). NOT built: the Territory, Domination and Influence strategies, the debug panel goal line and the win condition.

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

World rules in `src/AdventurersGuild.Core`, tested in `tests/AdventurersGuild.Core.Tests/RivalWorldTests.cs`. (The next card made the rivals act, see below.)

- **Goal.** `RivalGoal` and `GuildRecord.Goal` (null for the player). Drawn by `NewGameGenerator` AFTER everything else from the seeded stream (one `Next(4)` per rival in guild order), so the characters, territories and hires of a seed are unchanged by it. Tests: deterministic per seed, all four appear, roughly uniform, and no player-facing model has a goal member (a reflection scan of the Core view-side records and a source scan of the map, action pane, card and list scripts, plus a check that any script mentioning the goal sits in a DEBUG-ONLY (REMOVE) block). The goal is stored in the world; there is no save file yet, so "saved with the world" means it lives in `GuildRecord`.
- **Gold.** Every guild has a `GuildState`; a rival's starts at the New Game starting gold. `GuildRecord.Gold`. Rival wages and hiring are not modelled.
- **Control.** `WorldState.ChangeControl(guildId, districtId, delta)` and `HolderOf(districtId)`: see [city-map.md](city-map.md) and [data-model.md](../design/data-model.md). Chosen readings added while building: a tie for the highest control holds nobody; equal controls are taken from in guild list order; if the other guilds hold less than the gain, the rest comes from unclaimed control (so a first gain in an empty district works) and the total still never passes 100.
- **Guild-generic missions.** `MissionRunner` takes an optional guild id (default: the player); one runner per guild. See [mission-resolution.md](mission-resolution.md). `GuildRecord.IsEliminated` is true for a rival with no characters (the player's empty roster stays the GameOver state).
- **Income.** `DistrictIncomeTable` (`Data/district_income.json`) paid at month end to every holder, the player included; rivals' income is never reported. See [guild-finances.md](guild-finances.md).
- **Not changed (flag for the next cards):** `WorldState.OwnerOf` and the map's owner display still follow the START territory list, not `HolderOf`; once rivals gain and lose control they can differ. The map and the district snapshot rules are untouched by this card.

## Built: the computer player (card "Computer player", 2026-12-30)

`RivalPlanner` in `src/AdventurersGuild.Core/RivalPlanner.cs`, tested in `tests/AdventurersGuild.Core.Tests/RivalPlannerTests.cs`, simulated by `tools/RivalSim`. Plain C#, no Godot. Everything here is **chosen, owner may change** except what the owner statement above says; all numbers are MOCK.

### Hook and cost

- `RivalPlanner.Attach(clock)` subscribes to `GameClock.DayAdvanced`; the game wires it in `MissionPlay.Begin` (one runner per rival, one `Random` seeded from the world seed). No UI was added and rival activity is never reported to the player.
- The clock raises `DayAdvanced` once per game day, in order. One `GameClock.Tick` accepts at most `MaxTickRealSeconds` (1 s) of real time, and at 2x that is 2 game days, so **one tick runs at most 2 days of rival planning** (a long pause or a background frame is cut to 1 s; tested).
- Cost: a day on which no rival character is Available (the usual case, missions last 10 to 30 days) is one pass over the rosters plus the runners' own advance, about 450 bytes allocated for two rivals. Over 365 days with five rivals the average is about 8 KB allocated and 0.08 ms per day (measured by the tests, which fail above 100 KB and 5 ms).

### Algorithm per game day

1. Every rival runner is brought up to the day first (recoveries, finished missions resolve through the same `MissionRunner` and resolution as the player's; every failure outcome applies; a killed character leaves the rival; a rival with no characters is `IsEliminated`). Then each non-eliminated rival plans, in world guild order. All draws come from the one injected seeded `Random`, in a fixed order, so the same seed and the same player actions play out identically (tested over 365 days).
2. Available characters (not Busy, Wounded or Imprisoned) are collected. None: nothing more happens that day.
3. **Targets.** Every district with income above 0 that the rival does not hold and that is not another guild's headquarters (a guild's own headquarters is held, so it is never in the list) is scored: monthly income divided by the control still needed to hold it (threshold minus the rival's own control, at least 1). The list is sorted by that score, best first, ties broken by the seeded `Random`. Districts where another rival already runs a control mission come after all others (see "Found with the simulation" below).
4. **Control missions first.** Walking the targets from the best, the rival starts control-raising missions there (missions with `controlGain`: Bribe Guards, Patrol, Blackmail, Assassinate Official; biggest gain first, then smaller teams) while the gain already under way there (its own running missions) plus the gain planned today is below the control still needed. A mission is used only when the district allows it by type or id, its own control reaches `minControl`, it is not permanently locked (Blackmail is today: `lockedReason`), it is paid for, and a team can cover it. The team is the characters who cover the requirements (greedy: most uncovered requirements first, earlier roster first), padded to `teamMin` with other available characters. Never more than `teamMin` plus 3.
5. **Filler.** Any character still idle gets any other legal mission: gold reward first (so Heist, Burglary, Pickpocket before the rest), in the target district when allowed and else a uniformly random allowed district. With the shipped data Patrol needs no skill and is allowed everywhere, so step 4 already keeps everyone busy and filler rarely runs.
6. **Extras.** Only a character who can start nothing at all is added, as an extra, to a mission planned the same day that has room (one extra per mission in turn). Extras raise the success chance only (+10, +5, +5, [mission-resolution.md](mission-resolution.md)).
7. **Start.** Every planned mission is started through `MissionRunner.Start` (the same validation, cost and locks as the player's). A refusal is counted (`RefusedTotal`, asserted 0 in tests), never retried within the day.

Rivals know the whole map (the intel lock is treated as met), have no infamy, pay missions from their own gold and never use the player's characters or gold. They never start Establish missions in this version, so the 50 gold cost is only ever checked, never spent.

### Strategy by goal

`RivalPlanner.StrategyFor(goal)` returns `Income` for **every** goal, including none. This is a **placeholder** until the Territory, Domination and Influence strategies are designed; Influence stays without behaviour. The planner reads no goal anywhere else (a test scans its source), and a rival plays the same game whatever goal it has (a test hashes the world for all four goals). The goal is still hidden from the player.

### Interpretations added by this card (chosen, owner may change)

14. A rival sees the other rivals' running control missions and ranks a district where one is running after all others. Reason: see below.
15. Never more control missions at a district than useful: running plus planned gain stops at the control still needed (counting the rival's own missions only). The card's phrase "at most the number of available characters" is met because each mission takes at least one character.
16. Rivals do not start Establish missions and do not use locked missions (`lockedReason`); filler is ranked by gold reward.
17. Districts with no income (Park, Slums, Museum) are never targets.
18. "Reachable" (the card's word) means any district: Patrol needs no skill and is allowed everywhere, so every district with income can be targeted.

### Found with the simulation (`tools/RivalSim`)

- With the plain rule, all rivals plan on day 1 with the same information and pick the same best district (Pearl). Control is zero-sum, so their patrols only take control from each other and none reaches the threshold: after 365 days no rival held anything beyond its start. Interpretation 14 fixes this without changing a rule or any MOCK number.
- With it, over 8 seeds and 3 rivals for 365 days, the rivals hold 4 to 6 districts between them at the end (each started with 1), nobody is eliminated, the player's districts (the player idle) are not taken (rivals never target a headquarters), and a rival's control rises in steps of 5 per successful Patrol. Growth is slow: about one extra district per rival per year. The MOCK control gains were tried at Patrol 10 and Bribe Guards 15 (5 to 9 districts held) and left at their values: tuning them is the owner's call. Territory is also lost again (fights, other rivals), so the held count moves up and down.
- Hand run results are in the PR description.

Run it: `dotnet run --project tools/RivalSim -- --seeds 1,2,3 --days 365 --enemies 3` (add `--quiet` for the one-line summaries only). The goal is printed there as test output; it is never shown in the game.

### Not built

The Territory, Domination and Influence strategies, rival wages, hiring, recruits and infamy, notifications, the win condition, the debug panel goal line, the map and action pane following `HolderOf` instead of the start territory (`OwnerOf`), and rivals running Establish missions. See [open-questions.md](../notes/open-questions.md) item 1p.

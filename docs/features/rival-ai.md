# Rival AI

**Update 2026-12-30 (card 3 of 4, "Aggressive rivals: wages, infamy, limited knowledge, Domination strategy"; BUILT in Core):** rivals pay wages and hire at month end, have infamy and their own intel and snapshots, do not know the whole map, default to Domination at New Game and play the Domination strategy; the Income strategy stays for goal Income. What was built, the interpretations it added (all chosen, owner may change), the MOCK values tuned and the simulation report are in [Built: aggressive rivals](#built-aggressive-rivals-card-3-of-4-2026-12-30) at the end. Where the text above it says "not built" about wages, infamy, hiring, snapshots, the Domination default or the Domination strategy, that text describes the code before this card.

**Update 2026-12-30 (intel levels card, Core logic built):** the planner exposes `IntelFor(guildId, districtId)` and `NoticesFor(guildId)`; it still plans no Root Out or Call in Hit (they need intel 5 and a target from the level 5 view, so it would find few). See [intel-levels.md](intel-levels.md) "Built: Core logic".

**Status:** Built 2026-12-30 (card 2 of 4, "Elimination, Root Out and Call in Hit effects, win and no-holdings loss"): standing and elimination of every guild, the win and the no-holdings loss, per-guild intel and Gather Intel for rivals, Root Out Enemy Holding and Call in Hit with targets ([victory-and-rivals.md](victory-and-rivals.md), [mission-resolution.md](mission-resolution.md)); the rival planner does not start the two missions yet, and the Domination default, rival wages, infamy, knowledge snapshots and hiring below are still NOT built. Update 2026-12-30 (later, card "Record Domination default, rival wages, infamy, knowledge and the win condition"; DOCS ONLY, nothing of it is built): three new owner statements change the rivals (default goal Domination, wages and infamy, not knowing the whole map) and add the win condition; they SUPERSEDE the chosen rules below that say otherwise, see "Owner Statement (2026-12-30, later)" and the interpretations 29 to 38. Until the code is changed the built text below describes the code as it is. Earlier status: Built, Income strategy only; the rival view (DEBUG panel, map and month-end card) is built too. Written 2026-12-30. Built (card "Rival world rules", 2026-12-30): the rival goal field, rival gold and district income, the control contest and guild-generic missions. Built (card "Computer player", 2026-12-30): the computer player itself, `RivalPlanner` in Core, with the Income strategy for every goal ([Built: the computer player](#built-the-computer-player-card-computer-player-2026-12-30) below). Built (card "Rival debug view, month-end income card and simulation check", 2026-12-30): the map follows the true holder, the DEBUG panel with the hidden goals, the month-end income card, the planner frame budget ([Built: the rival view](#built-the-rival-view-debug-panel-and-simulation-check-card-rival-debug-view-month-end-income-card-and-simulation-check-2026-12-30) below). NOT built: the Territory, Domination and Influence strategies and the win condition. Update 2026-12-30 (card "Record intel levels 1 to 5 and character locations"; DOCS ONLY): the owner's intel levels, notices and character locations change rival knowledge and targeting, see interpretations 39 to 45 below and [intel-levels.md](intel-levels.md).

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

## Owner Statement (2026-12-30, later, verbatim)

Recorded from the owner, 2026-12-30, verbatim:

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

Facts only (a summary of the quotes, not extra rules): rivals have wages and infamy; rivals should not know the whole map; there is a win condition for only one guild standing; rival guilds default to the Domination goal, and they should aggressively try to knock everyone else out.

**What this supersedes** (all of it was chosen by workers, never owner-stated; the owner's new statements replace it; code not yet changed):

| Earlier chosen rule (still in the text below as built) | Now |
|---|---|
| Each rival gets a random goal (interpretation 1; the owner's earlier "randomly assigned goal") | The default goal of every rival is Domination (owner, above). The random assignment stays available as a setting (interpretation 33) |
| Interpretation 3 and "Strategy by goal": every goal uses the Income strategy as a placeholder | Domination is now designed (interpretation 34) and is the default; Income stays for a rival whose goal is Income and as the fallback for earning; Territory and Influence still use Income as a placeholder |
| Interpretation 5 and the built text: "Rivals have no infamy" | Rivals have infamy (owner: "Rivals get wages and infamy"; interpretation 31) |
| Interpretation 6 and the built text: "Rivals know the whole map; they need no intel" | Rivals do NOT know the whole map (owner; interpretation 32) |
| Interpretation 7: "Rival wages, hiring and recruits are NOT modelled; rival characters are never dropped for pay" | Rivals pay wages (owner; interpretation 30). Rival hiring is chosen to keep them alive (interpretation 35) |
| Interpretation 13: a rival with zero characters is eliminated and its territory stays | A guild is eliminated when it has no characters or no holdings, its control is zeroed (interpretation 29) |
| "The win condition ... is NOT built" | The win condition is now specified: exactly one guild standing ([victory-and-rivals.md](victory-and-rivals.md)); still not built |

## Stated by the owner (facts only)

- Each rival has a randomly assigned goal, one of: Territory (win by maximizing the number of controlled districts), Domination (eliminate other guilds), Income (maximum income), Influence (gain influence with city government).
- The goal is not revealed to the player.
- Rivals seek to keep all their characters busy at all times, prioritizing missions that further their goal.
- For now only Income is implemented: the computer player tries to control territories for the maximum income.
- The government control win condition is deferred, so the Influence goal has no behaviour. There is no city government mechanic.

## Interpretations (chosen, owner may change)

1. **Goals.** Four goal kinds: Territory, Domination, Income, Influence. Each rival guild gets one at New Game from the seeded stream (uniform random, repeats allowed). **Superseded 2026-12-30 (docs only): the default goal of every rival is Domination, see interpretation 33.** The goal is stored on the rival guild state and saved with the world.
2. **Never shown.** The goal is not shown on the map, in the action pane, on any card or message, or in the New Game settings. It is visible only in the DEBUG panel (debug builds, marked for removal) and in test output.
3. **Only Income is implemented.** (**Superseded 2026-12-30 (docs only): Domination is now specified and is the default, interpretation 34.**) Until the other goals are designed, a rival whose goal is Territory, Domination or Influence uses the Income strategy (a placeholder, stated in code, replaced later). Influence has no behaviour of its own.
4. **Always busy.** Every game day each rival guild looks at its characters that are Available (not Busy, Wounded or Imprisoned) and tries to start a mission with them, so its characters are busy all the time whenever anything legal can be started. Preference order: missions that raise control in the district chosen for income (below); otherwise any legal mission that still gets the character busy (Gather Intel, Patrol and similar) so none stays idle.
5. **Same rules as the player.** Rival missions obey the rules the player's do: skill requirements and coverage, team size (`teamMin` plus up to 3 extras), district availability by type or id, `minControl` and similar locks, durations in game days, success chance, failure outcomes, status effects (wounded, captured, killed) and Establish costs ([missions.md](missions.md), [mission-resolution.md](mission-resolution.md)). Rivals have no infamy (infamy is the player's: owner, "your organization", [infamy.md](infamy.md)). **Superseded 2026-12-30 (docs only): rivals have infamy, interpretation 31.**
6. **Rival knowledge.** ~~Rivals know the whole map; they need no intel.~~ **Superseded 2026-12-30 (docs only): the owner said rivals "should not know the whole map"; see interpretation 32.**
7. **Rival gold.** Each rival has gold, starting at the same starting gold as the player (the New Game setting), earning district income at month end exactly as the player does ([guild-finances.md](guild-finances.md)). It would spend 50 on Establish missions only if it ever started them; it does not. Rival wages, hiring and recruits are NOT modelled; rival characters are never dropped for pay. **Superseded 2026-12-30 (docs only): rivals pay wages (interpretation 30) and hire (interpretation 35).**
8. **District income and holding.** The monthly gold income of a district comes from the MOCK table in [section-types-and-yields.md](section-types-and-yields.md). A guild **holds** a district when its control there is at or above the territory threshold (existing, MOCK 50) and is the highest control in that district ([city-map.md](city-map.md)). Income is paid at month end to every guild that holds the district, the player included.
9. **Income strategy.** For each district the rival does not hold, score = (monthly income) divided by (control still needed to hold it: threshold minus current control, at least 1). The rival picks the best reachable district as its current target, assigns control-raising missions there that its available characters can cover and that the district allows, and re-evaluates when the target is held. A district may not be targeted by more of the rival's missions at once than it has available characters. Ties are broken by the seeded Random. The Headquarters district of any guild is never targeted unless it already is the rival's own.
10. **Control from missions.** A mission that raises control adds control for the mission's guild in the mission's district on SUCCESS, by a MOCK amount in the mission data ([missions.md](missions.md)). The gain is taken from the other guilds' control in that district, highest first, floor 0, so total control per district never exceeds 100 (zero-sum). The existing control loss from Fight Broke Out reduces the mission guild's control. The existing `minControl` gating applies to everybody.
11. **Determinism.** Every rival decision uses the injected seeded Random, so a world with the same seed and the same player actions plays out identically (to be tested).
12. ~~**Visibility.** Because rivals really change control, the player's snapshot of a district (intel based, existing) diverges from reality. The snapshot rules do not change. Rival actions are never reported to the player: the owner has not asked for notifications, and Tail Agent and Patrol detection are not built.~~ **Partly superseded 2026-12-30 (docs only): the player now receives notices of rival operations and failures by intel level, see [intel-levels.md](intel-levels.md) and interpretation 41. The snapshot rules do not change.**
13. **Elimination.** A rival with zero characters is eliminated: it stops acting and its territory stays with whatever control it has. (Superseded and built 2026-12-30: elimination zeroes the control, see below.) The win condition (destroy all other guilds, control all districts) is NOT built. **Superseded 2026-12-30 (docs only): a guild is eliminated when it has no characters or no holdings and its control is zeroed, interpretation 29; the win condition is specified in [victory-and-rivals.md](victory-and-rivals.md), not built.**

## Interpretations added 2026-12-30, later (card "Record Domination default, rival wages, infamy, knowledge and the win condition"; chosen, owner may change; DOCS ONLY, none of it built)

Everything here follows the owner statement "Owner Statement (2026-12-30, later, verbatim)" above and is **chosen, owner may change**; none of it is an owner statement. All numbers stay MOCK. The matching rules for the player are in [victory-and-rivals.md](victory-and-rivals.md), [missions.md](missions.md), [guild-assets.md](guild-assets.md), [guild-finances.md](guild-finances.md) and [infamy.md](infamy.md); fields in [data-model.md](../design/data-model.md).

29. **Standing and elimination.** A guild is STANDING while it has at least one character AND at least one holding (the owner's lose rule for the player, "Lose when you have no characters OR no holdings (buildings)", now applied to every guild; the Headquarters counts as a holding, and so do Storehouses and Safehouses). A guild that stops being standing is ELIMINATED at once: it stops acting; its remaining characters are disbanded and its remaining holdings removed; its control in all districts is zeroed (the districts become neutral); it never returns. The constabulary is not a guild and does not count ([constabulary.md](constabulary.md)).
30. **Rival wages.** *(Update 2026-12-30: the wage values are now the owner formula 20 + 5 per level past 1, and every rival with a Headquarters earns the 80 gold Headquarters income at month end with its district income; [guild-finances.md](guild-finances.md) interpretations 13 and 14. The simulation figures in the report below were measured with the earlier MOCK wages 35 to 80 and were not re-measured.)* Each rival guild pays its characters' wages at month end exactly as the player does: the same wage values, the same rule (when gold is short, pick a random character and drop them until the rest can be paid), and the same order (district income and rewards before wages). See [guild-finances.md](guild-finances.md).
31. **Rival infamy.** Rivals have infamy exactly like the player: it starts at 0, adds 1 for every failed mission outcome except Clean Getaway, cap 10. It has no other effect yet; it is stored and shown in the DEBUG panel only (the future constabulary may use it). See [infamy.md](infamy.md).
32. **Rival knowledge.** A rival does NOT know the whole map. It has per-district INTEL exactly like the player (0 everywhere at the start; its own territory and holdings are always known to it; a successful Gather Intel by that rival raises its intel there by 1; the same cap) and a last-known snapshot per district (owner, control, date) refreshed each game day while its intel there is 1 or more. The planner may use ONLY this knowledge: districts with intel 0 and no snapshot are unknown to it, and it does not know where enemy Headquarters are until it has gathered intel there. This replaces the earlier chosen "rivals know the whole map" (interpretation 6). **Extended 2026-12-30 (docs only): the rival's intel uses the owner's levels 0 to 5 ([intel-levels.md](intel-levels.md)); holdings and characters of other guilds are known to it ONLY in districts where its intel is 5 (interpretation 39); the cap is 5.**
33. **Rival goals.** The default goal of EVERY rival guild is Domination (owner). The goal field stays (Territory, Domination, Income, Influence) and is still never shown to the player. New Game assigns Domination to all rivals. A data setting `rivalGoalAssignment` (`AllDomination`, the default, or `Random`) keeps the earlier random assignment available for the future. The Income strategy stays implemented (used by a rival whose goal is Income, and as the rival's fallback for earning); Territory and Influence still use the Income strategy as a placeholder.
34. **Domination strategy (aggressive).** Each game day each rival tries to keep all its available characters busy with, in this order: (1) Root Out Enemy Holding on a known holding of the weakest other guild it can reach (weakest = fewest holdings, then fewest characters; the player is included); (2) Call in Hit on a known guild present in a district where it has intel; (3) Gather Intel in the districts it knows least about, nearest first by distance from its Headquarters, to find holdings and guilds; (4) control-raising missions (Patrol, Bribe Guards) to hold territory; (5) any legal mission that keeps characters busy. It assembles teams to cover requirements and adds up to 3 extras when characters would otherwise be idle; missions it cannot cover (missing skills or team size) are skipped; it spends gold on nothing else. Deterministic with the seeded Random. Root Out Enemy Holding and Call in Hit: [missions.md](missions.md). **Updated 2026-12-30 (docs only): step (1) needs a holding known at intel 5; step (2) is Call in Hit on a known enemy CHARACTER located in a district where it has intel 5 (not a guild); step (3) Gather Intel now also raises intel toward 5, see interpretation 40.**
35. **Rival hiring (chosen, owner may change or switch off; one data flag `rivalsHire`).** The owner did not mention rival hiring; it is added because wages and losses would otherwise starve every rival. At month end a rival with gold hires from a candidate list generated like the player's (3 base candidates, +2 when the rival holds the Slums), choosing first the candidates whose skills cover the skills its Domination plan lacks (Combat: Melee Weapons and Combat: Ranged Weapons, Gather Information, Stealth), paying the hire fee, never exceeding what it can pay wages for next month; a rival with gold never has fewer than 1 hire attempt per month. See [guild-finances.md](guild-finances.md).
36. **Rival missions that fail** apply the usual outcomes to the rival's characters. Rivals have no Safehouses unless they build them; they do not in this card.
37. **Win and tie.** The game is won the instant exactly one guild is standing; if the last two guilds fall in the same instant the player loses (the player's elimination is processed first). See [victory-and-rivals.md](victory-and-rivals.md).
38. ~~**Root Out Enemy Holding and Call in Hit** work the same for rivals and the player, and need intel 1 or more in the district: [missions.md](missions.md).~~ **Superseded 2026-12-30 (docs only): both need intel 5 in the district, see interpretation 39 and [missions.md](missions.md).**

## Interpretations added 2026-12-30 (card "Record intel levels 1 to 5 and character locations"; chosen, owner may change; DOCS ONLY, none built)

They follow the owner statements verbatim in [intel-levels.md](intel-levels.md) ("Intel level 1: Who has control of a district ..." and "Characters have to be in a district ..." and "I would rather the notice come at completion ..."); none is an owner statement.

39. **Rival knowledge by intel level and location.** Rivals use exactly the same intel levels, 0 to 5, for their own knowledge as the player. A rival sees the other guilds' (the player's included) holdings and characters, and the missions running, ONLY in districts where its own intel is 5. Its own territory, holdings and characters are always known to it. The planner may target a holding (Root Out Enemy Holding) or a character located in the district (Call in Hit) only where its intel is 5 and the target is in its knowledge; with intel 4 or less it plans only Gather Intel and the control missions there. This supersedes the intel 1 rule of interpretation 38.
40. **Intel for rivals.** +1 per successful Gather Intel of its own, cap 5, no decay, as the player. Domination prefers Gather Intel in districts where it knows least until a target district reaches 5.
41. **Notifications feed the planner.** When a mission of another guild completes, each other guild with intel 2 or more in that district, and every other guild when the mission failed, gets the same notice the player would get ([intel-levels.md](intel-levels.md) interpretations 4 to 6). For a rival these are information for its planner, not UI. Chosen minimum: a notice naming a guild and a district marks that guild as active there; nothing else in the planner changes. What more a rival should do with notices is open.
42. **Rival characters have locations.** A rival's characters start in its Headquarters district, move to the mission district when a mission starts and stay there after it ends. A Call in Hit target is a character whose location is the district.
43. **Failure notices reach rivals too.** A rival learns of any other guild's failed mission anywhere (who, what, where), whatever its intel, by the same rule as the player.
44. **No notice at the start.** Starts of missions raise no notice; only completions do. The planner may see running missions in districts where its intel is 5.
45. **The player's own losses** (a rival destroyed a holding, a rival killed a character) are entered in the player's Events log; a rival's losses are visible to it as ordinary state.

## Not built, not designed

The Territory and Influence strategies and notifications. Specified 2026-12-30 but NOT built (docs only): the Domination default and strategy, rival wages, hiring and infamy, rival intel, elimination and the win condition (interpretations 29 to 38). See [open-questions.md](../notes/open-questions.md) item 1p. (Update 2026-12-30: notices of rival operations to the player and to rivals, and character locations, are specified, docs only: [intel-levels.md](intel-levels.md); what a rival does with notices beyond marking a guild active is not designed.)

## Requirements Satisfied

REQ-041, REQ-042, REQ-043, REQ-044, REQ-045, REQ-046, REQ-048, REQ-050 to REQ-052 (see [requirements.md](../spec/requirements.md))

## Data

Rival guild state (goal, gold, standing, intel, snapshots, infamy) and the income table: [data-model.md](../design/data-model.md).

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
- **Income.** `DistrictIncomeTable` (`Data/district_income.json`: only the Docks 30 since 2027-01-02) paid at month end to every holder, the player included; rivals' income is never reported. The planner ranks districts by their worth, `max(1, income)`, per control still needed (so the Docks first, then the nearest to being held), and mission gold is scaled by district type for every guild (`payout_scale.json`). See [guild-finances.md](guild-finances.md).
- **Not changed (fixed by the "Rival debug view" card, below):** `WorldState.OwnerOf` and the map's owner display still follow the START territory list, not `HolderOf`; once rivals gain and lose control they can differ. The map and the district snapshot rules are untouched by this card.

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

Rivals know the whole map (the intel lock is treated as met; superseded 2026-12-30, docs only: interpretation 32), have no infamy (superseded: interpretation 31), pay missions from their own gold and never use the player's characters or gold. They never start Establish missions in this version, so the 50 gold cost is only ever checked, never spent.

### Strategy by goal

`RivalPlanner.StrategyFor(goal)` returns `Income` for **every** goal, including none (as built; the Domination default and strategy of 2026-12-30 are specified, not built: interpretations 33 and 34). This is a **placeholder** until the Territory, Domination and Influence strategies are designed; Influence stays without behaviour. The planner reads no goal anywhere else (a test scans its source), and a rival plays the same game whatever goal it has (a test hashes the world for all four goals). The goal is still hidden from the player.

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

The Territory, Domination and Influence strategies, rival wages, hiring, recruits and infamy, notifications, the win condition and rivals running Establish missions (the debug panel goal line and the map following `HolderOf` were built by the next card, below). See [open-questions.md](../notes/open-questions.md) item 1p.

## Built: the rival view, DEBUG panel and simulation check (card "Rival debug view, month-end income card and simulation check", 2026-12-30)

Card 4 of 4. Everything here is **chosen, owner may change** except the owner statement above; all numbers are MOCK. Tests: `RivalViewTests.cs` (18 xUnit tests), `tests/integration/rivals_flow.gd` (RV-01 to RV-14), `tests/integration/rivals_performance.gd`, see [integration-tests/rival-ai.md](../integration-tests/rival-ai.md).

### What the player sees (and never sees)

19. **Goals and missions are never shown.** The map, action pane, cards, messages, lists and the New Game settings show no rival goal and no rival mission. A test scans every Label, Button, LineEdit, RichTextLabel text and every tooltip of the running game (about 1,800 texts: map with districts open, all four screens, month-end cards, after 200 days) for the four goal names and "goal"; the DEBUG panel is the only exception and a second scan proves it does show them (the scan is not blind). Two ordinary phrases that contain the word "territory" ("... plus more from territory you control", "Control 60 (territory)") are allow-listed by exact text.
20. **The map follows the true holder.** Until now the map and the snapshot followed the START territory (`WorldState.OwnerOf`); they now follow `WorldState.HolderOf` (control at or above the threshold and highest), so rival gains show up. `OwnerOf` stays the start territory list (used only to place guilds at New Game). The snapshot rules did not change (taken when intel reaches 1, refreshed each game day while intel is 1 or more, never shown without intel); the snapshot now records the true holder and its control.
21. **An old snapshot diverges from the true holder.** The running game refreshes snapshots at the start of each game day, before the rivals play, so with intel the picture is at most the day's own rival actions old. Where it is really old is where nobody refreshes it: tested with intel 1 everywhere on day 0 and no refresh while three rivals play 365 days (seeds 1 to 5): every seed has districts whose last known holder is "nobody" while a rival holds them now (1 to 3 districts per seed), and each is shown as the old information. In the running game, the DEBUG button "A rival takes the selected district" shows it at once: the map still draws the old holder until the next game day.
22. **The player's own territory loss (chosen).** A district the player holds is always known and current. When it stops being the player's: with no intel there the map shows it as **unknown** (hatched "no information", the panel says "Unknown: you need intel here to see who controls it") at once; with intel 1 or more it shows the new holder (or nobody) with the current control at once, not the old "yours" snapshot. The Headquarters star stays on the district (the holding is still there). The open district panel is shown again when what the player may see of it changed, and left alone otherwise (no scroll jump).
23. **Rival missions are not shown.** Not on the map, in the action pane or in any message; the DEBUG panel lists them. (Owner has not asked for notifications; Tail Agent and Patrol detection are not built.)

### DEBUG panel (debug builds only, marked `DEBUG-ONLY (REMOVE)`)

`game/scripts/map/RivalDebugPanel.cs`, inside the map's DEBUG panel (`MapScreen.cs` adds it only when `OS.IsDebugBuild()`; never in a release export). It is the only place a rival goal appears.

- **List.** One block per rival, rebuilt each game day while the panel is open: name, goal, gold, `characters (N)` with each character's status, `districts held (N)` by name, `missions (N)` with mission, district, team size and finish date.
- **Fast-forward.** A days box (default 30) and a button: the clock is set to its maximum speed (2x), ticked from `_Process` for at most 8 ms of wall time per frame so the app stays responsive, the rivals' planning is finished inside every step, and the speed from before comes back at the end (it stays paused when the game ended meanwhile). The date moves exactly N days. Month-end cards queue as usual.
- **Rivals on or off.** A toggle, default ON, back to ON at every New Game. Off means: the rivals start NO new missions; missions already running still finish and characters still recover, income is still paid to holders, so switching back on resumes a consistent world (chosen reading of "rivals off").
- **Two helper buttons** (also removed with the panel): "A rival takes the selected district" (the first rival still in play gets all the control there, zero-sum) and "You take the selected district" (to try the month-end card with many income lines and the map rules above on a phone without waiting a year of game time).

### Month-end card

The card's income lines come from the district income table (built by card 2; since 2027-01-02 only the Docks pays): a line "Headquarters: +80 gold" and, when held, "Docks: +30 gold", after the "Gold before, after" line. The lines now sit in a scroll box 4 lines high (MOCK, chosen; one line each at font 15 and 24 px, a long district name is cut with an ellipsis) so the card stays compact on a 360 px phone however many districts the player holds; the test with 12 extra districts shows 13 lines in a 96 px scroll box with content to scroll and a card whose minimum width is 104 px. Real line height on a device is **not verified** (the headless renderer reports 45 px per line).

### Cost of the planner and the frame budget

Measured headless on this host (Release build for `RivalSim`; the Godot scripts run the debug build with a dummy renderer: nothing is rasterised). **Not device numbers**; a phone may be several times slower.

- **Per simulated day, 5 rivals, 365 days** (`tools/RivalSim --enemies 5 --timing`, seeds 1 to 5): the whole clock tick (player runner, planner, month end) costs 107 to 280 microseconds per day on average; the planner alone 76 to 211 microseconds per day on average. Most days cost nothing because nobody is available; a day when several rivals plan costs more: **worst days 1.3 to 3.6 ms** (days over 1 ms: 3 to 14 per year), and the first days of the first game in a process cost 18 to 20 ms (JIT warm-up, only in seed 1, the first run).
- **In the real scene** (`rivals_performance.gd`, 5 rivals, map at maximum zoom 2.5, `Main._process` called 30 times per game day at 2x for a year): mean 19 microseconds per call, median 2, 99th percentile 350, 99.9th percentile 2.8 ms, worst 6.8 ms, 13 of 11,550 calls over 2 ms, 3 over 4 ms (this run includes the map's per-day display model update and the first-game JIT). Per simulated day with the clock step and the map model and no frame wait: about 470 microseconds. (With a frame awaited after each day the headless engine paces every frame at about 7 ms whatever the game does, so that figure says nothing about the game and is not used.)
- **Frame budget (chosen): 2 ms of rival planning per frame** (an eighth of a 60 Hz frame). The measured worst day of 3 to 5 ms is above it, so the planning IS spread over frames: `RivalPlanner.SpreadPlanning` (set by the game) makes `OnDayAdvanced` bring the rivals' runners up to the day at once (cheap) and only queue each rival's planning for that day; `Main._process` calls `RivalPlanner.Pump(2000 microseconds)` first, which runs queued plans (one rival's plan is never cut in half, so a frame can exceed the budget by one plan) and skips the clock tick while plans are still queued. **Results do not change:** the queue is worked in the same order with the same seeded `Random`; a day's planning always finishes before the next day's runners advance (a second day arriving first drains the queue); planning reads nothing the other handlers change in between (non-Establish missions cost nothing, so month-end gold does not matter). A test plays 364 days with 1 to 5 rivals both ways, harshest case one rival plan per frame, and compares the whole world (control, gold, rosters, running missions) by hash: identical. Decisions stay deterministic by day. In the real-scene run the slowest single run of queued plans was 3.1 ms (one rival's plan on a bad day; the budget cannot cut a plan in half).
- The clock waiting for the queue loses only that frame's real time (a tick at 2x moves about 0.03 game days per frame), never a game day.

### Gold economy before and after the income table was removed (2027-01-02, card "payout by district")

| Run (10 seeds, 365 days, 3 rivals) | Rivals: average final gold | Rivals: dropped for wages | Rivals eliminated (within 35 days) | Player: average final gold |
|---|---|---|---|---|
| Before, player bot, 160 gold, rivals 10,000 (MOCK) | 8,302.5 | 0 | 4 (0) | 178.5 |
| After, same | 8,353.7 | 0 | 2 (0) | 212.3 |
| Before, player idle, rivals 10,000 | 8,315.2 | 0 | 10 (0) | 10,182 |
| After, same | 8,414.6 | 0 | 9 (0) | 10,000 |
| Before, player bot, 10,000, rivals 10,000 | 8,179.5 | 0 | 3 (0) | 8,663.0 |
| After, same | 8,262.2 | 0 | 2 (0) | 8,976.2 |
| Before, player idle, **rivals 160** (the New Game gold, `--rival-settings`) | 126.5 | 40 | 3 (0) | 10,172 |
| After, same | 286.4 | 51 | 1 (0) | 10,000 |
| Before, player bot, **rivals 160** | 139.5 | 47 | 1 (0) | 8,660 (player starts 10,000) |
| After, same | 128.7 | 55 | 0 (0) | 8,564 (player starts 10,000) |

Read with care: the shipped rival start gold is 10,000 (MOCK `rivalStartingGold`), so the first six rows mostly show that start. The rows with 160 show the real economy: rivals still pay wages (characters are dropped when gold is short, as before, a few more after the change) and none goes bankrupt at once (no elimination within 35 days in any run). Player numbers of the bot rows come from the planner playing the player's guild, not a human. Scripted with `tools/RivalSim/gold_summary.py` (new) on the output of `dotnet run --project tools/RivalSim -c Release -- --seed-range 1-10 --days 365 --player bot|idle [--player-gold 160] [--rival-settings JSON]` (`--player-gold` is new). The base run used `origin/hermes` c330cdc; the 160-gold rival rows ran with the player at the tool's default 10,000. **No mission reward was changed**: wages were paid in every run, and the Headquarters' 80 alone pays the 40 of two level 1 characters (tested).

### What the rivals did in 365 days (`tools/RivalSim`, 5 seeds, 3 rivals, player idle, MOCK data)

`dotnet run --project tools/RivalSim -- --seeds 1,2,3,4,5 --days 365 --enemies 3`. Goal is test output only; all rivals play Income.

| Seed | Rival | Goal (debug only) | Districts held at day 30/90/180/365 | Gold | Missions started | Characters left | Killed | Outcomes (success / failure kinds) | Missions by kind |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Crimson Hand | Income | 1/1/1/3 | 1415 | 74 | 4 | 0 | CharacterWounded=1; CleanGetaway=4; CloseCall=12; FightBrokeOut=5; success=48 | patrol=74 |
| 1 | Silver Serpents | Domination | 1/2/1/1 | 1335 | 72 | 4 | 0 | CharacterWounded=2; CleanGetaway=14; CloseCall=9; FightBrokeOut=6; success=37 | patrol=72 |
| 1 | Iron Syndicate | Influence | 1/1/2/1 | 1435 | 59 | 4 | 0 | CharacterWounded=3; CleanGetaway=7; CloseCall=11; FightBrokeOut=5; success=30 | bribe_guards=12; patrol=47 |
| 2 | Crimson Hand | Territory | 1/1/2/1 | 1330 | 69 | 4 | 0 | CharacterWounded=4; CleanGetaway=10; CloseCall=15; FightBrokeOut=3; success=33 | patrol=69 |
| 2 | Silver Serpents | Territory | 1/1/1/3 | 1270 | 63 | 4 | 0 | CharacterCaptured=2; CharacterWounded=1; CleanGetaway=13; CloseCall=7; FightBrokeOut=6; success=30 | bribe_guards=6; patrol=57 |
| 2 | Iron Syndicate | Domination | 1/1/1/1 | 1300 | 68 | 4 | 0 | CharacterWounded=5; CleanGetaway=10; CloseCall=12; FightBrokeOut=5; success=32 | patrol=68 |
| 3 | Crimson Hand | Domination | 1/1/1/1 | 1275 | 69 | 4 | 0 | CharacterWounded=5; CleanGetaway=17; CloseCall=7; FightBrokeOut=4; success=33 | patrol=69 |
| 3 | Silver Serpents | Domination | 1/1/1/2 | 1275 | 70 | 4 | 0 | CharacterWounded=3; CleanGetaway=11; CloseCall=12; FightBrokeOut=1; success=39 | patrol=70 |
| 3 | Iron Syndicate | Income | 1/1/1/1 | 1375 | 69 | 4 | 0 | CharacterWounded=4; CleanGetaway=17; CloseCall=11; FightBrokeOut=6; success=28 | patrol=69 |
| 4 | Crimson Hand | Territory | 1/1/2/2 | 1370 | 74 | 4 | 0 | CharacterWounded=1; CleanGetaway=14; CloseCall=11; FightBrokeOut=6; success=38 | patrol=74 |
| 4 | Silver Serpents | Income | 1/1/2/1 | 1330 | 70 | 4 | 0 | CharacterWounded=3; CleanGetaway=16; CloseCall=7; FightBrokeOut=5; success=35 | patrol=70 |
| 4 | Iron Syndicate | Influence | 1/2/1/1 | 1360 | 72 | 4 | 0 | CharacterWounded=2; CleanGetaway=10; CloseCall=11; FightBrokeOut=3; success=42 | patrol=72 |
| 5 | Crimson Hand | Influence | 1/1/2/1 | 1490 | 70 | 4 | 0 | CharacterWounded=3; CleanGetaway=9; CloseCall=10; FightBrokeOut=7; success=37 | patrol=70 |
| 5 | Silver Serpents | Domination | 1/1/1/1 | 1345 | 69 | 4 | 0 | CharacterWounded=4; CleanGetaway=14; CloseCall=11; FightBrokeOut=4; success=32 | patrol=69 |
| 5 | Iron Syndicate | Income | 1/1/1/2 | 1345 | 72 | 4 | 0 | CharacterWounded=3; CleanGetaway=10; CloseCall=16; FightBrokeOut=4; success=36 | patrol=72 |

Per seed (365 days, 3 rivals, player idle):

- seed 1: after 365 days rivals hold 5 of 35 districts (player 1, started with 1), 205 rival missions, 0 of 3 rivals eliminated, refused starts 0
- seed 2: after 365 days rivals hold 5 of 35 districts (player 1, started with 1), 200 rival missions, 0 of 3 rivals eliminated, refused starts 0
- seed 3: after 365 days rivals hold 4 of 35 districts (player 1, started with 1), 208 rival missions, 0 of 3 rivals eliminated, refused starts 0
- seed 4: after 365 days rivals hold 4 of 35 districts (player 1, started with 1), 216 rival missions, 0 of 3 rivals eliminated, refused starts 0
- seed 5: after 365 days rivals hold 4 of 35 districts (player 1, started with 1), 211 rival missions, 0 of 3 rivals eliminated, refused starts 0

### Interpretations added by this card (chosen, owner may change; never owner statements)

19 to 23 above, and: 24. rivals on/off means no new missions (running ones finish); 25. fast-forward at 2x, 8 ms per frame, restores the previous speed; 26. the planner's frame budget is 2 ms; 27. the month-end income lines scroll after 4 lines; 28. the DEBUG helper buttons (rival takes / you take the selected district).

### Not built

The Territory, Domination and Influence strategies, rival wages, hiring, recruits and infamy, notifications, the win condition, Establish missions by rivals, saving running rival missions. Open questions: [open-questions.md](../notes/open-questions.md) item 1p.

## Built: aggressive rivals (card 3 of 4, 2026-12-30)

Card "Aggressive rivals: wages, infamy, limited knowledge, Domination strategy" (card 3 of 4). Core logic with xUnit tests, plain C# with no Godot dependency; the game only wires the rivals' month end and shows rival infamy in the DEBUG panel.

### Owner statements (verbatim, recorded again here)

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

Earlier owner statements that apply (each already recorded verbatim above or in [victory-and-rivals.md](victory-and-rivals.md), [missions.md](missions.md) and [intel-levels.md](intel-levels.md)): Domination = "eliminate other guilds"; "Lose when you have no characters OR no holdings (buildings)"; win conditions "Destroy all other guilds, have control over all districts" (the government-control one is deferred); Call in Hit "Eliminate an enemy agent"; Root Out Enemy Holding "Attempt to remove an enemy's holding from a district"; rivals "seek to make sure all characters are busy at all times, prioritizing missions that further their goal"; infamy "makes missions harder and directs authorities to you more often" and failures other than Clean Getaway add 1 (cap 10); the five intel levels and the characters' locations ([intel-levels.md](intel-levels.md)).

### What is built

- **Rival wages** (`RivalMonthEnd`, run by `MonthEnd` right after the player's month end, after the district income of every guild was credited, so the same order as the player's). Each standing rival pays its characters' wages by the player's rule: while its gold is below the roster's wages, a random character (its own seeded `Random`, so the player's drops never depend on the rivals) is dropped; then the wages are paid. A rival that drops everyone is eliminated through the elimination path ([victory-and-rivals.md](victory-and-rivals.md)). Never reported to the player.
- **Rival infamy.** `MissionRunner` adds 1 infamy to the running guild's `GuildState` for a failure that is not Clean Getaway, cap 10, for the player and every rival (`GuildRecord.Infamy`). It has no other effect. The DEBUG panel shows it ("infamy N" after the gold). Details: [infamy.md](infamy.md).
- **Rival hiring** (`RivalMonthEnd.Hire`; data flag `rivalsHire`, default on; chosen, owner may change or switch off). After wages a rival with gold generates its candidates like the player's (`HireGenerator`: 3 base candidates, +2 when it holds the Slums, `DistrictRewardTable`), orders them by how many of the skills its Domination plan lacks they cover (Combat: Melee Weapons, Combat: Ranged Weapons, Gather Information, Stealth: "lacks" means nobody on its roster has the skill at level 1), then by fee, and hires while the roster is below `maxRoster`, at most `maxHiresPerMonth`, paying the fee and ending with at least `hireReserveMonths` months of wages (the new character's included) in gold. A rival with gold always tries. Hires start in the rival's Headquarters district.
- **Rival knowledge.** Every guild has intel per district and its own snapshots (built by the intel levels card, `WorldState.IntelOf(guildId, district)`, `SnapshotOf(guildId, district)`, `IntelViewOf`); a successful Gather Intel raises only the acting guild's intel by 1 (cap 5) and takes its snapshot; the daily refresh keeps a guild's snapshot of every district where its intel is 1 or more current. The player's visibility code is the same function (`VisibleDistrictInfo(world, guildId, district)`); the player's behaviour and tests are unchanged. A rival's own territory and holdings are always known to it.
- **The planner reads only the acting guild's knowledge.** `RivalPlanner` no longer reads who holds a district, where the other headquarters are or what the other guilds run. It knows a district when its intel there is 1 or more or when the district is its own (held, or a holding of it); it sees the other guilds' holdings, characters and running missions only in districts where its intel is 5; its leads are the last-known controlling guilds of districts it has intel on (level 1), the districts where it saw holdings or characters, and the districts named by notices it received (level 4 and 5 operation notices and every failure message, [intel-levels.md](intel-levels.md)). Anything but Gather Intel starts only on a known district; a target (a holding for Root Out Enemy Holding, a character for Call in Hit) only where its intel is 5 and the target is in its view.
- **Goals.** `NewGameGenerator` gives every rival Domination (owner: "Actually default rival guilds to Domination"); the data setting `rivalGoalAssignment` (`AllDomination`, the default, or `Random`, the earlier uniform draw, drawn last as before) is in `Data/rival_settings.json` and `NewGameContent.Rivals`. The goal is still never shown to the player.
- **The Domination strategy** (`RivalStrategy.Domination`, goal Domination), each game day for each rival with available characters, in this order (interpretation 34 with the amendment of interpretation 39): (0) when poor, Earn first (below); (1) Root Out Enemy Holding on a holding it sees of the weakest guild it knows, nearest to its Headquarters first; (2) Call in Hit on a character it sees of the weakest guild; (3) Gather Intel: leads first, then the lowest intel, then nearest to its Headquarters, never its own districts, never beyond what is already on its way to 5; (4) control missions on the districts it holds, up to 20 control above the threshold, lowest first; Earn (any mission that pays gold, biggest reward first, on a known district); control missions on known districts it does not hold, best income per control needed first; (5) any other legal mission on a known district; extras only for characters who would otherwise be idle. A mission it cannot cover (a missing skill or team size) is skipped; nothing is bought; the same seeded `Random` as before, a fixed order, so the same world plays out identically.
- **The Income strategy** stays for goal Income (and Territory and Influence as the placeholder): known districts ranked by income per control still needed, control missions, then Gather Intel, then any legal mission, all on districts it knows. Without intel it knows only its own district and explores, instead of knowing the map as before.
- **Settings** in `Data/rival_settings.json` (embedded; `RivalSettings`): `rivalGoalAssignment`, `rivalsHire`, `maxHiresPerMonth` 2, `maxRoster` 8, `hireReserveMonths` 3, `rivalStartingGold` 10000 (MOCK; absent means the same gold as the player).
- **Simulation helper.** Core `RivalSimulation.Run` plays a whole headless game (a New Game, the clock day by day, the planner, both month ends, the daily snapshots, the win and lose conditions) and returns per guild the goal, days alive, holdings destroyed, characters killed, missions started by kind, the intel reached, hires, wage drops and a world hash. `tools/RivalSim` prints it (and the distribution of how the games ended over many seeds). Options: `--seeds` or `--seed-range`, `--days`, `--enemies`, `--player idle|bot`, `--rival-settings JSON`, `--random-goals`, `--quiet`, `--timing`. The idle player has 10,000 gold so wages cannot dissolve its guild: only the rivals can end the game. `--player bot` lets the same planner play the player's guild (Domination, with the rival hiring rule): it stands in for a human, to measure whether the game can be won, and is not a measure of a human.

### Interpretations added by this card (chosen, owner may change; never owner statements)

46. **Weakest guild** is judged on what the rival sees: the holdings and characters of each guild in the districts where its intel is 5, fewest holdings first, then fewest characters, then guild order. A guild it has seen nothing of cannot be attacked.
47. **Control to hold territory** stops 20 control above the territory threshold (`RivalPlanner.HoldMargin`, MOCK) so defending a district does not absorb every idle character.
48. **Domination earns when poor** (interpretation 33: the Income strategy as the fallback for earning). A Domination rival whose gold is below 2 months of its wages (`PoorMonths`, MOCK) first sends characters on missions that pay gold, then goes on with the other steps. Gold missions are also taken before it contests more districts.
49. **Hiring reserve.** The owner-agnostic floor is "wages for next month"; the data setting `hireReserveMonths` (MOCK, 3) keeps more: a rival ends the month with that many months of the new wages in gold. A rival with gold tries every month. `maxHiresPerMonth` (MOCK, 2) and `maxRoster` (MOCK, 8) bound the hires.
50. **Switched off means frozen.** The DEBUG toggle that switches the rivals off also stops their wages and hiring (their district income is still paid), so a rival that is doing nothing does not starve out of the game and hand the player a win.
51. **Headquarters.** A control mission never goes to a district where the rival sees another guild's Headquarters (intel 5 there). Below intel 5 it does not know where the headquarters are ("it does not know where enemy Headquarters are until it has gathered intel there") and may contest the district unknowingly.
52. **Mission locks use the rival's own intel.** `minIntel` (Tail Agent needs intel 2) is checked against the rival's own intel in the district, like `minControl`.
53. **Game over mid-day.** When a mission result ends the game (the player's elimination or the last rival's), no rival starts anything more that day.
54. **Rival experience and level-ups (2027-01-01, owner statements in [character-progression.md](character-progression.md); BUILT; chosen, owner may change).** Rivals' missions run through the same `MissionRunner`, so their characters gain experience by the same rule (shares rounded up, extras dilute) and levels, which raise their wages. A rival cannot choose skills on a screen: at each month end, after wages and hiring, `RivalMonthEnd` spends each pending level-up on a random legal skill level (`SkillRules.CanTake`) drawn from a Random seeded by the world seed, the rival's index, year and month, and pays 20 gold (`Data/progression.json`) per level from its own gold. A rival that cannot pay keeps the level-up pending and retries at the next month end. There is no reserve for the next month's wages (not owner-stated; see [open-questions.md](../notes/open-questions.md) item 1f). Not re-tuned: the tuning below predates this and the 2-character start.

### MOCK data tuned (listed as the card asks; nothing else was changed)

The simulation showed the rivals clearly inert before tuning: with the player's starting gold (1,240) and the shipped MOCK wages (35 to 80 per character), four characters cost about 230 gold a month while the districts a rival held and the gold missions it could find paid about 30 to 100, so over 20 seeds with 3 rivals every rival but one was eliminated for lack of characters (59 of 60, none reached intel 5, the player "won" 19 of 20 games by day 181 to 273 by doing nothing). Changes:

| MOCK value | Before | After | Why |
|---|---|---|---|
| Rival starting gold (`rivalStartingGold`, new) | the player's (1,240) | 10,000 (the New Game maximum) | rivals starved by day 180 to 270 |
| Gather Intel duration (`mock_missions.json`, `gather_intel`) | 15 days | 10 days | rivals reached intel 5 a median of 300+ days in (one explorer, five successes per district); this also speeds up the player's Gather Intel (same data) |
| Rival hiring counts | not modelled | at most 2 a month, roster at most 8, 3 months of wages kept | wages and losses starve every rival otherwise |

Nothing else changed: no chance, no wage, no mission reward, no team size. The player's own economy is untouched except that Gather Intel is 5 days shorter.

### Simulation report (`tools/RivalSim`, release build, 20 seeds, 730 days, map `tor_caelis`, MOCK data as shipped)

`dotnet run --project tools/RivalSim -c Release -- --seed-range 1-20 --enemies N --quiet [--player bot]`. "Rival won" is a game the player lost in which the last standing guild was a rival; "day 730" is a game nobody had won on the last day.

| Rivals | Player | Player won | Player eliminated (days min / median / max, cause) | Day 730 reached | Rivals eliminated | Root Out / Call in Hit started | Holdings destroyed / characters killed by rivals |
|---|---|---|---|---|---|---|---|
| 1 | idle | 0 | 7 (241 / 311 / 620; 2 no characters, 5 no holdings) | 13 | 0 of 20 | 11 / 27 | 5 / 13 |
| 3 | idle | 0 | 5 (352 / 511 / 711; 1 no characters, 4 no holdings) | 15 | 22 of 60 | 37 / 157 | 18 / 72 |
| 5 | idle | 1 (day 730) | 1 (671, no holdings) | 18 | 43 of 100 | 58 / 111 | 23 / 48 |
| 1 | bot | 3 (131, 501, 730) | 2 (361, 581, no holdings) | 15 | 3 of 20 | 6 / 34 | 2 / 13 |
| 3 | bot | 2 (699, 730) | 5 (451 / 669 / 730; 3 no characters, 2 no holdings) | 13 | 19 of 60 | 21 / 31 | 4 / 11 |
| 5 | bot | 0 | 8 (481 / 699 / 730; 4 no characters, 4 no holdings) | 12 | 34 of 100 | 15 / 65 | 8 / 22 |

- **Do the rivals attack?** Yes. Domination rivals explore (1,200 to 7,100 Gather Intel missions in 20 games, by 1 to 5 rivals), reach intel 5 in a district (idle player: 19 of 20 single rivals, 46 of 60 and 52 of 100; the first time on day 221 to 331 at the median, 261 to 571 against the bot), then start Root Out Enemy Holding and Call in Hit. They destroy holdings and kill characters, eliminate one another (22 of 60 with 3 rivals) and eliminate the idle player in 5 of 20 games with 3 rivals (median day 511); with 5 rivals the field kills itself first.
- **Is it winnable?** Not by the idle player (0 wins in 40 games with 1 and 3 rivals; 1 in 20 with 5, when the rivals eliminated one another by day 730). The bot, which plays the same simple plan as a rival, won 5 of 60 games and lost 15: the game can be won, rarely and late (days 131 to 730), by a simple strategy; a human playing better than the Domination planner (earning, defending, choosing targets) should do better. This is a proxy, not a measurement of a human.
- **Beatable or overwhelming?** Neither. Against an idle player, 3 rivals take the player out within 730 days in 25% of the games, with the median at day 511, and about a third of the rivals fall in the same time (to wages, to one another, to failed missions). The rivals' economy is still thin: their characters mostly Patrol and Gather Intel (a mean of 600 to 675 days alive in a 730-day game, rivals dropping 0 (1 rival) to 289 (5 rivals) characters for wages over 20 games); a rival that finds a Noble district and has a Stealth character earns from Burglary.
- **Infamy** reaches 10 for every rival within the first year (every failed mission that is not a Clean Getaway counts); it has no effect yet.
- **0 refused starts, no exception** in 200 seeds of 730 days (a test); the whole simulated day (planner, month ends, snapshots, win check) costs about 240 to 1,040 microseconds in a release run on this host with 3 or 5 rivals (`--timing`; the first game of a process includes JIT warm-up); `rivals_performance.gd` still passes, the per-frame budget of 2 ms was not re-measured on a device.

### Not built

The toast, Events log screen and level 5 pane of the intel levels card (UI; the target picker was built in card 4 of 4, below); a player UI for rival hiring (rival hiring has no UI); notices as planner information beyond naming a guild and a district (the planner does not use mission names or "who failed what" otherwise); rivals running Establish missions; rivals lowering intel; the constabulary; the Territory and Influence strategies (Income stands in); saving rival state (no save system exists); the win by control of all districts. See [open-questions.md](../notes/open-questions.md) item 1p.

## Built: player-facing win and lose, target picker and rival DEBUG controls (card 4 of 4, 2026-12-30)

UI only; no rival rule changed. Owner statement (2026-12-30), recorded verbatim again:

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

What the player sees of the rivals (all chosen, owner may change; details in [victory-and-rivals.md](victory-and-rivals.md)): a victory popover when every rival has fallen and a no-holdings popover; the player's own Root Out Enemy Holding and Call in Hit result cards describe their effect; when a rival destroys the player's holding or kills a player's character through its missions the player gets a stone loss card (the owner has not asked for notifications); what rivals do to each other is never reported and no goal is shown anywhere outside the DEBUG panel (headless test VT-14). The DEBUG panel (debug builds only, marked for removal) shows per rival: goal, gold, infamy, characters, holdings, intel count (districts with intel 1 or more), districts held, missions, and has buttons to eliminate the chosen rival, force a win, force the no-holdings loss and fast-forward N days.

## Built: infamy and intel terms for rivals (card "Infamy makes stealthy missions harder, intel makes them easier", 2027-01-02; chosen, owner may change; MOCK)

Owner, 2027-01-02, verbatim: "Infamy makes stealthy missions harder. Intel makes them easier." Rivals run missions through the same `MissionRunner` as the player, so a rival gets both terms on stealthy missions, from ITS OWN infamy (0 to 10) and ITS OWN intel in the mission's district ([mission-resolution.md](mission-resolution.md) "Infamy and intel on stealthy missions"). The planner is unchanged: it does not read the success chance (it picks missions, teams and extras by its own rules), and the terms apply only when a mission resolves. Rivals end the year at infamy 10 almost always (they fail often and nothing lowers rival infamy yet), so their stealthy missions (Burglary, Pickpocket, Gather Intel, Purchase Contraband) run at -20 unless they have intel there.

Simulation check, `dotnet run --project tools/RivalSim -c Release -- --seed-range 1-10 --days 365 --enemies 3` (player idle, 10 seeds x 365 days, 3 rivals; same code before and after, MOCK data unchanged, nothing retuned):

| Measure | Before | After |
|---|---|---|
| Rival missions started (10 games) | 3,668 | 3,698 |
| Refused starts | 0 | 0 |
| Games: PlayerLost / RivalWon / Unfinished | 1 / 1 / 8 | 2 / 0 / 8 |
| Rivals eliminated of 30 | 9 | 5 |
| Rivals that reached intel 5 somewhere | 18 | 17 |
| Gather Intel missions started | 1,085 | 1,194 |
| Rivals at infamy 10 at the end | 30 of 30 | 28 of 30 (one at 6, one at 9) |
| Mean final rival gold | 8,565 | 8,431 |
| Hired / dropped for wages | 135 / 0 | 133 / 0 |

Rivals do not stall: every rival keeps starting missions, no start is refused, gold and hiring are about the same, and intel 5 is reached as often. The harder stealthy missions change the random stream, so which rivals fall differs between runs (9 to 5 eliminations is within that noise, and each seed is a different game); no MOCK value was tuned.

## District missions and lowering infamy (2027-01-02, card 4 of 7 "Unique district missions and Bribe Officials"; BUILT; chosen, owner may change; MOCK)

Rivals play the 14 district missions ([missions.md](missions.md)) through the same runner, costs, locks and effects as the player.

- **Infamy hook (new step in the day's plan, before any strategy).** A rival whose infamy is **at least `lowerInfamyAt` (MOCK 3, `rival_settings.json`)** and whose gold covers the mission's cost (40 or 20; after the cost perks) starts **Bribe Officials** (Citadel, Old Guard) or **Launder the Evidence** (Washer District) in a district it **holds** (`WorldState.HolderOf`) and knows (intel 1 or its own territory), with a team that covers the requirements. One such mission at a time per guild. The two missions are never filler, so a rival with low infamy does not run them. Rivals' infamy is their own (owner 2026-12-30: "Rivals get wages and infamy and should not know the whole map.").
- **Other district missions** are ordinary legal missions: filler in a district the rival knows (gold missions first, Earn when poor). Jailbreak is planned only while the rival has an imprisoned character; the unlock check for `requiresHold` and for a prisoner is in `RivalPlanner.Unlocked`. Steal Archive Records gets a random district (below intel 5 when any) drawn from the planner's own `Random` when the mission starts.
- **Simulation** (10 seeds x 365 days, 3 rivals, player idle, `tools/RivalSim --seed-range 1-10 --days 365 --enemies 3 --quiet`, after the card, nothing retuned): 3,584 rival missions (3,704 before), 0 refused starts, rivals eliminated 6 of 30, reached intel 5 17 of 30; the new missions started: Raid a Shipment 42, Broker a Stolen-Goods Auction 40, Learn the Confessional 35, Launder the Evidence 25, Rob the Collection Plate 11, Bribe Officials 9, Steal the Armoury Keys 2.
- **Still not run by rivals:** item and contact missions (later cards).

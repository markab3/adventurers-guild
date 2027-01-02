# Victory and Rivals

**Status:** Draft. Update 2026-12-30 (card 4 of 4, "Victory and holdings-loss popovers, target picker, rival debug"; BUILT in the UI, headless tested, not tested on a device): the victory and no-holdings popovers, the target picker for Root Out Enemy Holding and Call in Hit, result cards that describe the effect, loss cards for what a rival destroys or kills, and the rival DEBUG controls; see "Built: the victory and no-holdings popovers, loss cards, target picker and rival DEBUG controls". Earlier: Update 2026-12-30 (card 3 of 4, "Aggressive rivals: wages, infamy, limited knowledge, Domination strategy"; BUILT in Core): rivals now act on the win condition. The owner statements "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out" are recorded verbatim again in [rival-ai.md](rival-ai.md) "Built: aggressive rivals": every rival defaults to Domination and plays the Domination strategy (Root Out Enemy Holding on a holding of the weakest guild it knows, Call in Hit on its characters, exploring to find them), so rivals now destroy holdings, kill characters and eliminate one another and the player in a long game; the simulation report there says how long that takes and whether the game can be won (chosen readings, owner may change). Earlier text: Update 2026-12-30 (later, card "Record Domination default, rival wages, infamy, knowledge and the win condition"): the win condition (one guild standing), the no-holdings loss and the elimination of rivals are specified; DOCS ONLY, none of it is built.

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

**Rivals use district perks (2027-01-02, docs only, not built; chosen, owner may change).** The owner accepted the district reward proposal ([district-rewards.md](district-rewards.md)). A rival that holds a district gets its perks, and the type payout multipliers apply to rival missions, through the same code as for the player (holding: control at or above the threshold and the highest there; perks stop when control is lost). Rivals have infamy and intel, so the stealthy-mission modifier applies to them too. The rival planner does not run item or contact missions, district missions or Bribe Officials in this work; they become available to rivals later (open, [open-questions.md](../notes/open-questions.md) item 1r). Rival income is now the Headquarters 80 and the Docks 30 when held, plus mission payouts; the MOCK district income table rivals used is removed ([rival-ai.md](rival-ai.md) Income strategy values districts by this, to be re-based by a later card).

- Other guilds exist and compete with the player's guild for control of the whole city.
- The other guilds are played by the computer.
- Start (owner, 2026-12-29, statement below; built): the player plus the three existing MOCK rival guilds (Crimson Hand, Silver Serpents, Iron Syndicate; "The number of enemy guilds is fine"). Every guild starts the same way: four level 1 characters, one territory (a random district, never shared) and one holding, its headquarters in that territory. Rival gold is not modelled yet (specified 2026-12-30, [rival-ai.md](rival-ai.md)). See [new-game.md](new-game.md).
- The player only sees who holds a district once they have intel there (chosen: level 1); see [city-map.md](city-map.md). **Updated 2026-12-30 (docs only): level 1 is the owner's "Who has control of a district"; the levels up to 5, the notices of rival operations and failures, and the visibility of rival holdings and characters at intel 5 are in [intel-levels.md](intel-levels.md).**
- The number of enemy guilds is a New Game setting (owner, 2026-12-29, later, [new-game.md](new-game.md); chosen range 1 to 5, default 3, with two more MOCK rivals, Ashen Lanterns and Gilded Knives). Enemy guilds can lower your intel in a district by performing "those particular missions" (owner): which missions and how much is TBD; Core `WorldState.LowerIntel` exists, nothing calls it.
- Rivals (specified 2026-12-30, later, docs only: they have wages and infamy, do not know the whole map, default to the Domination goal and try to eliminate every other guild; see [rival-ai.md](rival-ai.md)). Rivals act (built 2026-12-30, card "Computer player"): once per game day each rival starts missions with its available characters and tries to raise control in the districts with the best income (Income strategy; the owner's rival goals of 2026-12-30, below and in [rival-ai.md](rival-ai.md)). Their territories can change and so can the player's, apart from headquarters districts, which they never target. Whether rivals have holdings other than a headquarters: TBD. Since the card "Rival debug view" (2026-12-30) the map shows a changed district only through the intel rules, the player never sees a rival goal or mission, and the DEBUG panel (debug builds) lists each rival with goal, gold, characters, districts and missions ([rival-ai.md](rival-ai.md)).
- The owner's missions refer to enemy holdings, agents and missions in districts (Root Out Enemy Holding, Call in Hit, Patrol, Tail Agent; see [missions.md](missions.md)). The owner did not describe how rivals hold districts beyond that. **Updated 2026-12-30 (docs only): enemy holdings and characters (agents) are visible and targetable only at intel 5 in the district; characters have a district; Call in Hit targets one character located there ([intel-levels.md](intel-levels.md)).**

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

## Owner Statement (2026-12-30, later, verbatim): the win condition, Domination, rival wages and knowledge

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

Earlier owner statements that apply: Domination = "eliminate other guilds" ([rival-ai.md](rival-ai.md)); "Lose when you have no characters OR no holdings (buildings)"; the no-characters popover (built, text above); the win conditions "Destroy all other guilds, have control over all districts" (the government-control one is deferred, below). The interpretations below are **chosen, owner may change; none is an owner statement**; docs only, not built.

## Constabulary (2026-12-30)

The owner described a constabulary that "works like a rival guild but without territory" (verbatim in [constabulary.md](constabulary.md)). Docs only, nothing built. The win condition text below is unchanged: whether the constabulary counts as one of "all other guilds", and whether it can be destroyed, is an open question ([open-questions.md](../notes/open-questions.md) item 1o).

## Win Conditions (active)

Any one of:

1. Destroy all other guilds.
2. Have control over all districts.

What "control over" a district means numerically (the territory threshold is TBD, see [city-map.md](city-map.md)): TBD.

### Win: only one guild standing (owner statement 2026-12-30, interpretations chosen, owner may change; BUILT as Core logic 2026-12-30, card 2 of 4, see "Built: standing, elimination and the end of the game" below)

The owner (2026-12-30, verbatim): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". The control-over-all-districts condition is NOT built here (still open). Interpretations:

1. **Standing.** A guild is STANDING while it has at least one character AND at least one holding (the Headquarters, Storehouses and Safehouses all count). It is ELIMINATED at once when it stops being standing: it stops acting; its remaining characters are disbanded and its remaining holdings removed; its control in all districts is zeroed (the districts become neutral); it never returns. The constabulary is not a guild and does not count. This is the owner's lose rule applied to every guild ([rival-ai.md](rival-ai.md) interpretation 29). "Destroy a guild" is read as eliminate it.
2. **WIN.** The instant exactly one guild is standing. If it is the player: a victory popover with the chosen text "Every rival guild has fallen. Tor-Caelis is yours." (the owner gave no text) and one OK button; OK returns to the title screen; the game over state is as for the dissolved popover (clock paused, everything behind the popover inert).
3. **A rival is the last guild standing.** The player was eliminated first, so the player's own loss popover has already shown.
4. **Tie.** If the last two guilds fall in the same instant the player loses (the player's elimination is processed first).
5. **How a guild falls.** Characters are lost to month-end wages, failed missions (Character Killed), and Call in Hit; holdings are lost to Root Out Enemy Holding ([missions.md](missions.md), [guild-assets.md](guild-assets.md)). (Update 2026-12-30: Call in Hit removes ONE targeted character, [missions.md](missions.md).)

## Lose Conditions

- You have no characters, or
- You have no holdings (buildings).

Either one alone loses. Any grace period or warning: TBD. What counts as a holding: chosen (2026-12-30), the Headquarters, Storehouses and Safehouses ([guild-assets.md](guild-assets.md)).

### No holdings (owner statement above; text and timing chosen, owner may change; BUILT as Core logic 2026-12-30 and with its own popover in card 4 of 4, below)

The owner stated the rule, not the text. Chosen: when the player's last holding is destroyed (Root Out Enemy Holding, [missions.md](missions.md)) the player is eliminated at once and a popover shows "You no longer have any holdings and your guild is dissolved." (parallel to the owner's no-characters wording) with one OK button; OK returns to the title screen. The game over state is the one of the no-characters popover above. If both conditions happen together the no-characters popover and text stand in for both (chosen: one popover only).

### No characters: BUILT (2026-12-29, REQ-019; headless tested, **not tested on a device**)

Built exactly as the owner statement above, with these choices (chosen, owner may change):

- **When.** `GuildState.IsDissolved` becomes true when the roster has zero characters after the game has started: it is checked after every roster change that removes someone (month-end drops now; any future removal). It never reverts. `GuildState.Dissolved` is raised exactly once. A roster that is created empty is not a loss until a change empties it (the MOCK roster is never empty). Wounded, imprisoned and busy characters still count as characters.
- **Game over state.** When the guild dissolves: the game clock is forced to Paused and `TimeState` is locked, so the Pause, Play and 2x buttons change nothing; running missions are discarded with no result and no reward (`MissionRunner` clears them and refuses to start or advance anything); `MonthEnd` does no further processing; `GuildState.TryHire` refuses with `HireOutcome.GameOver`. The map and tabs are covered by the popover's scrim, so touches do not reach them.
- **The popover.** A modal stone panel centred over everything, behind a dark scrim that stops every touch, with the owner's sentence exactly (`You no longer have any more characters and your guild is dissolved.`) and one **OK** button (56 px high, at least 44). It appears **after** any month-end or mission result card has been dismissed: the month-end card that dropped the last character is shown first (it says `The guild has no characters left.`), then the popover when it is dismissed. With no card showing (the DEBUG control) it appears at once.
- **OK** goes to the main menu: the only menu is the Underhanded Empire title screen (New Game and Continue Game as before). Continue Game stays a no-op. **New Game then starts a fresh game**: gold, roster, the clock back to 1 January 1312, running missions, the hire list and results all reset.
- **Android back button** does nothing while the popover shows (`SceneTree.QuitOnGoBack` is switched off and restored when the scene leaves). Not tested on a device.
- **DEBUG (debug builds only, marked for removal):** two buttons at the end of the Hires list, `Keep one` and `Empty roster`, remove characters through the guild's own `RemoveCharacter` so the path can be tried on a phone; the DEBUG set-gold control reaches the same state through a month end (gold 0).
- **No-holdings half:** not built in this first card; built 2026-12-30 (see "Built: standing, elimination and the end of the game" below). Update 2026-12-30 (chosen, owner may change): a Storehouse and a Safehouse, once the Establish missions create them, are holdings of the guild ([guild-assets.md](guild-assets.md)) and count for this condition. A Killed character is removed from the roster permanently ([mission-resolution.md](mission-resolution.md)), so it can empty the roster and trigger the no-characters loss above.
- Code: `GuildState.cs`, `MissionRunner.cs`, `MonthEnd.cs`, `TimeState.cs` (Core, xUnit `DissolveTests.cs`); `Main.cs`, `DissolvedPopover.cs`, `ResultToasts.cs` (game). Test record: [victory-and-rivals.md](../integration-tests/victory-and-rivals.md).

### Built: standing, elimination and the end of the game (card 2 of 4, 2026-12-30; Core logic with xUnit; headless tested; **not tested on a device**)

The owner statements of 2026-12-30 are verbatim above and in [rival-ai.md](rival-ai.md); earlier statements that apply: Domination "eliminate other guilds", "Lose when you have no characters OR no holdings (buildings)", the no-characters popover text, win conditions "Destroy all other guilds, have control over all districts", Call in Hit "Eliminate an enemy agent", Root Out Enemy Holding "Attempt to remove an enemy's holding from a district". Everything below is an **interpretation, chosen, owner may change** unless it repeats those words:

- **Standing.** `GuildRecord.IsStanding` is true until the guild is eliminated; the world eliminates a guild at once when a CHARACTER REMOVAL leaves it with no characters, or a HOLDING DESTROYED leaves it with no holdings (`WorldState.CheckStanding` after `GuildState.CharacterRemoved` and `WorldState.DestroyHolding`). The check looks only at what just changed, so a guild that was built with no holdings (a test world) is not eliminated by losing a character, as a guild built with an empty roster is not dissolved at the start.
- **Elimination** (`WorldState.Eliminate`, idempotent, one `GuildEliminated` event, `GuildRecord.Elimination` holds the cause `NoCharacters` or `NoHoldings`): the guild's characters are disbanded (`GuildState.Disband`: roster emptied, `IsDissolved`, so no hiring, no month end, its runner drops its missions with no result and no reward, `Dissolved` raised once), its holdings are removed, its territory list is emptied and its control is zeroed in every district (the districts become neutral; control never goes negative). It never returns. `GuildRecord.IsEliminated` stays rival-only (existing tests); `Elimination` and `IsStanding` hold for every guild, the player included.
- **The player's no-characters dissolution goes through the same path**: the roster's last removal sets `IsDissolved` and raises `Dissolved` exactly as before (popover and tests unchanged), then the world eliminates the guild with cause `NoCharacters` (holdings removed, control zeroed). The new no-holdings loss reaches the same `Dissolved` event through `Disband`, with cause `NoHoldings`; the UI reads `Player.Elimination` to choose the text.
- **Simultaneous eliminations.** `WorldState.BeginSettle()` opens a scope; eliminations requested inside it are processed together when the outermost scope ends, **the player's first**, then in guild order, and `StandingSettled` is raised once. A mission's result is one scope (`MissionRunner.Resolve`), so a result that removes several guilds (or the actor and the target) is judged at one instant; the result lists `EliminatedGuildIds` and its summary adds "The X guild is eliminated."
- **`GameState`** (Core, one per game, `MissionPlay.Begin` creates it) judges after each settled run: the player eliminated is `Lost` (cause in `LossCause`, whatever else stands); exactly one guild standing and it is the player is `Won`. So **tie rule**: if the last two guilds fall in the same instant with the player among them, the player is processed first and the game is lost; with the player standing while every other guild falls at once it is a win; a rival left alone can only follow the player's loss. The outcome is judged only after an elimination (a world that starts with one guild is not won at the start). `Ended` is raised once; the constabulary is not modelled and does not count; the control-all-districts win is NOT built.
- **Game over** (`WorldState.IsOver`, set by `GameState`): no mission resolves or starts (`MissionRunner`), the month end does nothing (`MonthEnd`), the rivals plan nothing (`RivalPlanner`); in the UI the clock is paused and locked and a popover shows. A New Game builds a fresh world and a fresh `GameState`.
- **UI (placeholder here; built in card 4 of 4, below).** `Main` reused the existing popover for the three causes. Superseded by the proper popovers and their headless tests (section "Built: the victory and no-holdings popovers...").
- **Root Out Enemy Holding and Call in Hit** are the ways to destroy a holding and kill an enemy character: [missions.md](missions.md), [mission-resolution.md](mission-resolution.md) "Targets and elimination effects". Month-end drops and failed missions kill characters as before.
- Code: `GameState.cs`, `WorldState.cs`, `GuildState.cs`, `MissionRunner.cs`, `MissionTargets.cs`, `MissionAvailability.cs` (Core); `Main.cs`, `MissionPlay.cs`, `DissolvedPopover.cs` (game). Tests: `EliminationTests.cs` (target lists, intel gate, destroyed Headquarters, killed last character, simultaneous eliminations, a rival eliminating the player, every ordering of win and loss, idempotence, no negative control, a year of generated play), `DissolveTests.cs` unchanged.

### Built: the victory and no-holdings popovers, loss cards, target picker and rival DEBUG controls (card 4 of 4, 2026-12-30; headless tested; **not tested on a device**)

Owner statement (2026-12-30), recorded verbatim again:

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

Earlier owner statements that apply: Domination "eliminate other guilds"; "Lose when you have no characters OR no holdings (buildings)"; the no-characters popover text; win conditions "Destroy all other guilds, have control over all districts" (government control deferred); Call in Hit "Eliminate an enemy agent"; Root Out Enemy Holding "Attempt to remove an enemy's holding from a district"; the intel statement and the location statement (verbatim in [intel-levels.md](intel-levels.md)). Everything below is an **interpretation, chosen, owner may change; none is an owner statement**:

- **Victory popover.** When exactly the player's guild stands, `Main` shows the same stone panel as the dissolved popover (node `VictoryPopover`, dark scrim that stops every touch, last child of Main) with the chosen text "Every rival guild has fallen. Tor-Caelis is yours." and one **OK** button (56 px high). OK returns to the title screen; the game over state is the one of the dissolved popover (clock paused and locked, everything behind it inert, Android back does nothing). New Game then starts a fresh game (date, roster, gold, rivals, clock).
- **No-holdings popover.** Node `NoHoldingsPopover`, text "You no longer have any holdings and your guild is dissolved." (chosen, parallel to the owner's wording), one OK to the title. The no-characters popover (`DissolvedPopover`, the owner's sentence) is unchanged. Only one popover ever shows (the player is eliminated once, with one cause).
- **After the cards.** Both new popovers wait, like the dissolved one, until every month-end card, mission result card and loss card showing or queued at that moment has been dismissed (`ResultToasts.IsClear`); with none showing they appear at once.
- **Result cards describe the effect (the player's own missions only).** Root Out Enemy Holding: "Safehouse of the Crimson Hand destroyed" (kind of the destroyed holding, a Headquarters too); Call in Hit: "A Silver Serpents agent was eliminated"; and "The Iron Syndicate has fallen" when the mission ended a guild. If the target was already gone: "The target was already gone". A failed mission shows only the usual failure lines. Rival missions have no result card, so **a rival-against-rival event is never reported** (nothing in the cards, the status bar or any list; only the DEBUG panel shows it).
- **The player's own losses are shown.** When a rival's mission destroys one of the player's holdings or kills one of the player's characters the Core Events log gets the entry (`EventKind.HoldingLost` / `CharacterLost`, with a `CardText`) and `ResultToasts` shows a stone card with a Dismiss button: "Your Safehouse in Docks was destroyed" (kind and district name, no "the") or "Mara was killed by Crimson Hand" (the character's name and the guild's name). **The owner has not asked for these notifications; chosen, owner may change or remove.** The card is the same event as the Events log entry written by the logic card ([intel-levels.md](intel-levels.md)); the Events screen itself is not built here.
- **Target picker.** In the mission dialog, Root Out Enemy Holding lists one row per enemy holding in the district (guild colour swatch, guild name, holding kind); Call in Hit lists one row per enemy CHARACTER located in the district (portrait, name and guild with its colour), as the later intel statement superseded "choose a guild". The list is the intel-5 target list of the merged logic (`MissionTargets.Valid`): the offer is locked "Need intel 5 here" below intel 5 and "No target here" at intel 5 with nothing to hit (both listed locked in the action pane, so the dialog is never opened empty). With exactly one target it is preselected; with several none is, and Start says "Choose a target". The chance line, requirement checklist and optional checklist are unchanged. The rows sit at the top of the scrolling part of the dialog. `MissionPlay.Start` takes the chosen target; the earlier placeholder (auto-pick the only target, "Several targets (picker not built yet)") is removed.
- **Map.** The map already reads the world, so a rival's action on the player's own territory or holdings shows at once on the next refresh (`MissionPlay.Changed`): the player's own district is always known to the player; a destroyed Safehouse or Storehouse mark disappears, a destroyed Headquarters loses its star (and the game is lost). Districts the player does not hold show only what its intel allows (last-known snapshots with the age, or unknown), unchanged ([city-map.md](city-map.md)). Tested in `victory_and_targets.gd` VT-12.
- **DEBUG panel (debug builds only, marked `DEBUG-ONLY (REMOVE)`, `RivalDebugPanel`).** Per rival: goal, gold, infamy, characters, holdings (kind and district), intel count (districts with intel 1 or more), districts held, missions; buttons to **eliminate the chosen rival**, **force a win** (every rival falls in the same instant), **force the no-holdings loss**, **fast-forward N days**; the earlier controls remain (rivals on/off, a rival or you take the selected district, intel, rolls, seeds, safehouse/storehouse, flat map). The panel is the only place that shows a rival goal; a headless test scans the rest of the UI for it. The same panel has test hooks without buttons (`DebugSetPlayerIntel`, `DebugGrantSkill`, `DebugAddRivalHolding`, `DebugRivalAttacks`) that the integration script uses.
- **Code.** `DissolvedPopover.cs` (names), `Main.cs`, `ResultToasts.cs` (effect lines, loss card), `MissionDialog.cs` (picker), `MissionPlay.cs` (target, loss notice), `RivalDebugPanel.cs`; Core: `EventEntry.CardText`, `MissionRunner` sets it. Tests: `RivalNoticeTests.cs` (card text), headless `tests/integration/victory_and_targets.gd` (VT-01 to VT-14), record in [victory-and-rivals.md](../integration-tests/victory-and-rivals.md).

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

REQ-004, REQ-006, REQ-019 (no-characters lose condition), REQ-047, REQ-048, REQ-049 (win condition, Domination default, a guild out; the win condition and elimination are built as Core logic, the Domination default and strategy are not), REQ-020, REQ-022 (start and intel, via [new-game.md](new-game.md)), REQ-041 to REQ-044 (rival goals and the computer player, [rival-ai.md](rival-ai.md))

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers (see also [open-questions.md](../notes/open-questions.md)):

- Number and names of rival guilds
- How the computer plays them: only the Income strategy is specified ([rival-ai.md](rival-ai.md)); the Territory, Domination and Influence strategies are TBD
- What it means to "destroy" a guild (chosen 2026-12-30: eliminated, no characters or no holdings, see above)
- Grace period or warning before a lose condition triggers
- The no-holdings lose condition text and timing: chosen 2026-12-30, built as Core logic with a placeholder popover (the proper victory and no-holdings popovers are the UI card)
- The victory popover text (owner gave none), ties, what happens to an eliminated guild's territory, how the player is told that a rival fell, whether enemies can see holdings, balance: [open-questions.md](../notes/open-questions.md) items 1b and 1p
- Whether a loss shows a score or summary screen (today: only the popover, then the title)
- Whether save data is kept or wiped when the guild is dissolved (there is no save yet; Continue Game is a no-op)
- Whether the constabulary is one of the "other guilds" to destroy ([constabulary.md](constabulary.md)); chosen 2026-12-30: no, it is not a guild and does not count for standing
- Whether the popover should wait for the month-end card (chosen: yes) or appear over it

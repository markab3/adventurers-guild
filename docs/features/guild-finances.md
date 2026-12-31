# Guild Finances

**Status:** Core logic built with xUnit (2026-12-29); the UI is built (2026-12-29): live status bar gold and wages, Hire disabled with the reason, gold on the Hires header, the month-end result card, the real total on the Guild header. Headless tested, **not tested on a device**.

## Summary

The guild's gold is a real value, hiring spends it, and at each month end the characters' wages are paid from it. When the gold cannot cover everyone, random characters are dropped until it can. One Core object, `GuildState`, owns the gold and the roster.

## Owner Statements

Verbatim (owner, 2026-12-29):

> "If it is not already implemented I want to implement the actual data behind your guild. I want to have the gold that you have in your coffers be an actual value and when you hire someone it should decrease from the available gold. At the end of the month it should deduct the amount that your characters demand. If you don't have enough gold to pay everyone, pick a character at random and drop them from the list until you can afford to pay everyone you have"

Earlier owner statements that still apply (2026-12-25): "Characters must be paid at the end of each month." and "If you can't pay your characters they might leave at the end of the month." (the 2026-12-29 statement defines the rule: random characters are dropped until the rest can be paid). Lose condition (owner, [victory-and-rivals.md](victory-and-rivals.md), REQ-004): no characters OR no holdings. The no-characters half is **built** (2026-12-29, REQ-019): paying can empty the roster, and then the guild is dissolved (see Edge Cases and [victory-and-rivals.md](victory-and-rivals.md)); the no-holdings half is not built.

## Requirements Satisfied

REQ-015, REQ-016, REQ-017, REQ-018 (and REQ-007, which the new statement defines). See [requirements.md](../spec/requirements.md).

## Interpretations (chosen, owner may change)

1. **End of the month** is the game calendar month boundary: the game date moves from the last day of a month to the first day of the next (31 January to 1 February, 28 February to 1 March, 31 December 1312 to 1 January 1313), using the existing calendar ([game-clock.md](game-clock.md), `GameDate`, no leap years). It fires once per month, in order if several days pass at once, and not at game start. The month paid for is the month that just ended.
2. **Hire cost** is the candidate's hire fee shown on the Hires screen (MOCK value). A hire is refused when gold is below the fee; the result carries the exact shortfall. The Hire button is disabled with the reason "Not enough gold (need N)" (see UI below; N is the candidate's fee).
3. **Wage** is each character's monthly wage (MOCK values). The month-end amount is the sum over **everyone on the roster**, including busy, wounded and imprisoned characters.
4. **Payment.** `total` = sum of wages. While gold < total and the roster is not empty: pick one character uniformly at random with the injected seeded `Random` (`Next(rosterCount)` over the roster in order), remove them from the roster, recompute `total`. Then deduct the remaining total from gold. Gold never goes below zero. Dropped characters are gone for good (no rehire list; a similar person may appear as a hire by chance).
5. **A dropped character on an active mission** is removed from it. If no participant remains the mission ends with no outcome and no reward (`MissionRunner.MissionCancelled`); otherwise it continues with the remaining participants (its success chance is computed from the remaining team size). Imprisoned and wounded characters stay on the roster and are paid.
6. **Mission rewards** add to gold (as before); mission failures cost no gold (no owner statement).
7. **Starting gold** stays the MOCK 1,240 (the owner has not stated one). Wages and fees are MOCK values.
8. **Order on the same day:** missions finishing on the first day of a month resolve (and pay their reward) before that month's wages are paid, because the runner is attached to the clock before the month end handler (chosen).

9. **District rewards at month end (2026-12-29, chosen details; the Docks gold moved to the income table 2026-12-30, see 10):** before the wages are computed, the Docks' 30 gold (owner: "If you hold the docks you get 30 gold a month") is added to the gold when the player controls the Docks (control at or above the territory threshold). So the Docks gold can help pay the wages. `MonthEndResult` carries `Rewards`, `RewardGold` and `ExtraRecruits`; `GoldBefore` is the gold before the rewards. The Slums' extra recruits do not touch gold. See [monthly-cycle.md](monthly-cycle.md) and [section-types-and-yields.md](section-types-and-yields.md).

10. **Rival gold and district income (built 2026-12-30, chosen, owner may change; [rival-ai.md](rival-ai.md)).** Each rival guild has gold, starting at the same starting gold as the player (New Game setting). At month end every guild that holds a district (control at or above the threshold and the highest there) is paid that district's MOCK monthly income ([section-types-and-yields.md](section-types-and-yields.md)); the player earns these too (before wages, like the Docks gold). A rival would spend 50 on an Establish mission only if it ever started one (it does not). **Rival wages, hiring and recruits are not modelled**: no rival character is dropped for pay and no rival hires. Rival gold has no other use yet. **Superseded 2026-12-30 (docs only): see interpretations 11 and 12 below.**

11. **Rival wages (2026-12-30, later; BUILT in Core 2026-12-30, card 3 of 4 `RivalMonthEnd`, run by `MonthEnd` right after the player's pay, from its own seeded `Random`; chosen, owner may change).** Owner statement (verbatim, [rival-ai.md](rival-ai.md), [victory-and-rivals.md](victory-and-rivals.md)): "Rivals get wages and infamy and should not know the whole map." Each rival guild pays its characters' wages at month end exactly as the player: the same wage values, the same rule (when gold is short, pick a random character and drop them until the rest can be paid, using the seeded `Random`) and the same order (district income and rewards before wages). A guild left with no characters is eliminated ([victory-and-rivals.md](victory-and-rivals.md)); a rival's month end is never reported to the player.
12. **Rival hiring (2026-12-30, later; BUILT in Core 2026-12-30, card 3 of 4; chosen, owner may change or switch off; one data flag `rivalsHire`, with the MOCK limits `maxHiresPerMonth` 2, `maxRoster` 8, `hireReserveMonths` 3 and `rivalStartingGold` 10000 in `Data/rival_settings.json`; the reserve keeps 3 months of the new wages in gold, which is more than the "next month" floor below; the DEBUG rivals-off switch also stops rival wages and hiring).** The owner did not mention rival hiring; it is chosen because wages and losses would otherwise starve every rival. At month end, after wages, a rival with gold hires from a candidate list generated like the player's (3 base candidates, +2 more when the rival holds the Slums), choosing first the candidates whose skills cover the skills its Domination plan lacks (Combat: Melee Weapons and Combat: Ranged Weapons, Gather Information, Stealth), paying the hire fee, never exceeding what it can pay wages for next month; a rival with gold never has fewer than 1 hire attempt per month. Details: [rival-ai.md](rival-ai.md) interpretation 35.

## Behaviour (built, Core)

Code: `src/AdventurersGuild.Core/GuildState.cs`, `MonthEnd.cs`; `MissionRunner` takes the `GuildState` and credits rewards to it (it no longer holds gold). No Godot dependency.

- `GuildState(startingGold, roster)`: `Gold` (int, never negative), `Roster` (`GuildMember`: id, name, role, portrait, ability scores, monthly wage, and the `MissionAgent` that holds status and progression), `TotalMonthlyWages`, `TryHire(candidate, id)`, `AddGold(amount)` (rewards; a negative amount throws), `Pay(amount)` (throws when it would go below zero), `RemoveCharacter(id)`, `Changed` event.
- `TryHire` returns `HireResult(Outcome, Shortfall, Member)`: `Hired` deducts the fee exactly once and adds the character with the candidate's name, role, portrait, scores, skills and wage; `NotEnoughGold` changes nothing and reports `fee - gold`.
- `MonthEnd(guild, rng, start, runner)`: `Attach(clock)` subscribes to `GameClock.DayAdvanced`; `OnDayAdvanced(date)` compares each new day with the previous one and runs `PayMonth(month, year)` for every month boundary crossed; the `MonthPaid` event gives the UI a `MonthEndResult`.
- `MonthEndResult`: month and year paid for, `TotalDue` (before dropping), `Dropped` (in the order dropped), `TotalPaid`, `GoldBefore`, `GoldAfter`, `RosterEmpty`.
- The game wires it in `MissionPlay.Begin` with MOCK seed `MockData.MonthEndSeed`; the status bar gold and wages come from `MockData.Guild` (`GuildState`). Hiring on the Hires screen deducts the fee; a hire the guild cannot afford does nothing (the button is disabled, see UI).

## UI (built 2026-12-29; chosen, owner may change; headless tested, not on a device)

Code: `Main.cs` (status bar), `HiresScreen.cs`, `GuildScreen.cs`, `ResultToasts.cs`. Everything reads `MockData.Guild` (the `GuildState`); screens refresh when `GuildState.Changed` fires (hire, reward, month end, debug set-gold).

- **Status bar:** `GOLD 1,240` is the live gold; it changes on hire, mission reward and month end. The bracket next to it, `(-380)`, is the **total monthly wages due** from the roster (the next month end's bill), not a loss. The compact form is kept so it fits 360 and 390 px phones. With an **empty roster it shows `(-0)`** (chosen: the bracket is kept so the bar does not change shape).
- **Hires screen:** the header (right side, where "Refreshes next month" was) shows `Your gold: N`; the "Refreshes next month" note moved to the footnote. Hire calls `TryHire`. On success the candidate leaves the list, joins the roster (Guild screen) and the gold drops by the fee. When gold is below the fee the Hire button is **disabled** (greyed) and a warning line directly **above it** reads `Not enough gold (need N)`, N being the candidate's fee (chosen reading of "need N"; the card text also gave "Not enough gold, need N", the docs' form with the bracket was kept). Gold equal to the fee allows the hire. The list refreshes at once when gold changes.
- **Guild screen header:** `N agents, X gold per month` with X = `GuildState.TotalMonthlyWages`; it follows hires and month-end drops.
- **Month-end result card:** on the first day of a new month a stone card (same style, stack position and Dismiss button as a mission result card, also on any tab) shows `Wages paid for <Month> <Year>: <amount>` (the month that ended, the amount actually paid after any drops, thousands separator), then for each dropped character, in the order dropped, their **portrait** and `<Name> left the guild: wages could not be paid`, then `Gold before: A, after: B` (A before any district reward), then one line per reward that applies: `<District>: +<amount> gold` for EVERY district the player holds that pays income (the MOCK income table: `Docks: +30 gold`, `Market: +25 gold`, ...) and `Slums: 2 extra recruits available`; these lines sit in a scroll box four lines high so the card stays compact on a 360 px phone (card "Rival debug view", chosen, owner may change); when the roster is empty after paying it adds `The guild has no characters left.` (this card is shown first; the game-over popover follows it, see [victory-and-rivals.md](victory-and-rivals.md)). The title is gold when nobody was dropped and warning-coloured otherwise.
- **Queueing:** the card never shows while a mission result card is showing. It waits in a queue and appears when the last mission card is dismissed; one month-end card shows at a time, further ones wait behind it.
- **The game keeps running** while the card shows (the owner did not ask for a pause; chosen, owner may change). Nothing pauses the clock.
- **DEBUG control (temporary, REMOVE):** debug builds (`OS.IsDebugBuild`) show a "DEBUG: set guild gold" number box with a "Set gold" button at the end of the Hires list. It sets the gold to the typed value (0 or more) through `GuildState.AddGold`/`Pay`, so the greyed Hire and the month-end drops can be tried on a phone. Marked `DEBUG-ONLY` in `HiresScreen.cs`; never shown in a release export.
- Tests: `tests/integration/gold_ui.gd` (GU-01..GU-11), `docs/integration-tests/guild-finances.md`.

## Data

See [data-model.md](../design/data-model.md) "Guild state".

## Edge Cases

- Gold exactly equal to the total: nobody is dropped and gold becomes 0.
- Gold 0 or too low for anyone: every character is dropped, the roster becomes empty, gold stays at its value (never negative). `MonthEndResult.RosterEmpty` is true. The guild is then dissolved: `GuildState.IsDissolved`, the game-over state, the popover and the way back to the title are in [victory-and-rivals.md](victory-and-rivals.md). Hiring is refused (`HireOutcome.GameOver`) from then on, and there are no further month ends. Note: with the MOCK numbers and no income the starting gold covers only a few months of wages, so a long game ends this way.
- An empty roster owes nothing.
- Wounded and imprisoned characters recover on their date as before; a dropped one is no longer tracked.
- Two month ends in one jump of the date pay twice, in order; the second sees the gold left by the first.

## Open Questions

Not decided by the owner; do not invent answers (mirrored in [open-questions.md](../notes/open-questions.md) item 1h):

- Starting gold; the real wage and fee values
- Whether the player gets a warning before month end, and whether dropping can be avoided
- What happens at zero characters beyond the built popover and return to the title (summary or score screen, save data: see [victory-and-rivals.md](victory-and-rivals.md))
- Whether wages apply to imprisoned and wounded characters (chosen: yes)
- What a dropped character on a mission does to the mission (chosen: it continues, or ends with no outcome when empty)
- Month length in game days (calendar months were chosen)
- Rival wages (owner-stated 2026-12-30, interpretation 11) and rival hiring (chosen, interpretation 12), and what rival gold is for ([open-questions.md](../notes/open-questions.md) item 1p)
- Whether the player should earn the MOCK district incomes
- Whether failed missions or other events cost gold

**Month end, as built (2026-12-30).** `MonthEnd` credits, before wages, the Slums recruits (reward table) and the district income (`Data/district_income.json`) of every district the PLAYER holds (`WorldState.HolderOf`); the income lines are in `MonthEndResult.Rewards` (one per district, label = district name, so the Docks line still reads "Docks: +30 gold"), `RewardGold` is the total, so a player holding only the Docks gets the identical result as before (tested), now from the income table once, not twice. The card lists the player's income by district only; each rival's income is added to its own gold and is never reported. A rival that is eliminated still collects income from districts it holds (chosen; gold has no other use yet).
